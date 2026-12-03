using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using NodeWar.Settings;

namespace NodeWar.Input
{
    public class PointerGestureSource : MonoBehaviour
    {
        [Header("Thresholds")]
        [SerializeField] private GestureThresholds thresholds = new GestureThresholds();

        [Header("Raycasting")]
        [Tooltip("Layers searched for a villager under the press. Villager wins over node.")]
        [SerializeField] private string villagerLayerName = "Villagers";
        [Tooltip("Layers searched for a node when no villager was hit.")]
        [SerializeField] private string nodeLayerName = "Nodes";
        [SerializeField] private float raycastDistance = 100f;

        [Header("Debug")]
        [SerializeField] private bool verboseLogging = false;
        public event Action<GestureTarget> OnPointerDown;
        public event Action OnGestureCancelled;
        public event Action<GestureTarget> OnTap;
        public event Action<GestureTarget> OnSecondaryClick;
        public event Action OnDoubleTapGround;
        public event Action<GestureTarget> OnDoubleTapVillager;
        public event Action<GestureTarget> OnDoubleTapNode;
        public event Action<GestureTarget> OnTripleTapNode;
        public event Action<Vector2> OnOrderDragBegin;
        public event Action<Vector2> OnOrderDragUpdate;
        public event Action OnOrderDragEnd;
        public event Action<int> OnOrderDrop;
        public event Action<GestureTarget> OnHold;
        public event Action OnTwoFingerTap;

        public event Action<Vector2> OnPanBegin;
        public event Action<Vector2> OnPanUpdate;
        public event Action OnPanEnd;

        public event Action<Vector2> OnLassoBegin;
        public event Action<Vector2> OnLassoPoint;
        public event Action<IReadOnlyList<Vector2>> OnLassoComplete;
        public event Action OnZoomBegin;
        // Absolute scale keeps a pinch reversible without accumulating rounding drift.
        public event Action<float> OnZoomUpdate;

        public event Action OnZoomEnd;

        private GestureClassifier classifier;
        private GestureTarget downTarget;
        private readonly List<Vector2> strokePoints = new List<Vector2>();
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private readonly List<PointerSample> samples = new List<PointerSample>();
        private readonly List<VillagerPickCandidate> pickCandidates = new List<VillagerPickCandidate>();
        private Camera cam;
        private IWorldPicking worldPicking;
        private Transform[] villagerTransforms;
        private int villagerMask;
        private int nodeMask;
        private bool initialized;
        private GestureTarget frameTarget;
        private bool hasFrameTarget;
        private int orderStartNode = -1;
        private Func<int, bool> selectedFilter;
        private int primaryPointerId = -1;

        public GestureState State => classifier != null ? classifier.State : GestureState.Idle;
        public GestureThresholds Thresholds => thresholds;
        public IReadOnlyList<Vector2> CurrentStroke => strokePoints;
        public float CurrentPaintRadiusPx { get; private set; }
        private float paintPixelsPerMm;
        public bool PanSuppressed => classifier != null && classifier.PanSuppressed;
        private System.Func<int, bool> villagerFilter;
        public void SetVillagerFilter(System.Func<int, bool> filter)
        {
            villagerFilter = filter;
        }
        public void SetSelectedFilter(System.Func<int, bool> filter)
        {
            selectedFilter = filter;
        }
        public int NodeAt(Vector2 screenPos)
        {
            GestureTarget target = ResolveTarget(screenPos, nodesOnly: true);
            return target.kind == GestureTargetKind.Node ? target.id : -1;
        }

        public void Initialize(Camera camera, IWorldPicking picking, IGameSettingsStore settingsStore = null)
        {
            cam = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            worldPicking = picking ?? throw new ArgumentNullException(nameof(picking));
            villagerMask = LayerMask.GetMask(villagerLayerName);
            nodeMask = LayerMask.GetMask(nodeLayerName);
            if (classifier == null)
            {
                classifier = new GestureClassifier(NodeWar.Settings.InputBindings.CreateDefault(),
                    thresholds.tapSlopMm, thresholds.longPressTime, thresholds.lassoDecimationMm,
                    thresholds.maxLassoPoints, thresholds.pinchDeadZoneMm, 1f / ScreenMetrics.PixelsPerMm,
                    GestureThresholds.HoldStillnessMm);
                classifier.Published += Publish;
                classifier.ApplySettings(settingsStore != null ? settingsStore.Settings : GameSettingsData.CreateDefault());
            }
            initialized = true;
        }

        public void SetVillagerTransforms(Transform[] transforms)
        {
            villagerTransforms = transforms ?? throw new ArgumentNullException(nameof(transforms));
        }

        private void OnDisable()
        {
            classifier?.Cancel();
        }

        private void Update()
        {
            if (!initialized) return;
            classifier.UpdateThresholds(thresholds.tapSlopMm, thresholds.longPressTime,
                thresholds.lassoDecimationMm, thresholds.maxLassoPoints, thresholds.pinchDeadZoneMm,
                1f / ScreenMetrics.PixelsPerMm, GestureThresholds.HoldStillnessMm);
            classifier.DoubleTapTime = thresholds.doubleTapTime;
            classifier.NodeTapGap = thresholds.nodeTapGap;
            classifier.DoubleTapRadiusMm = thresholds.doubleTapRadiusMm;
            classifier.TwoFingerTapTime = thresholds.twoFingerTapTime;
            classifier.OneHandZoomMmPerDoubling = thresholds.oneHandZoomMmPerDoubling;
            samples.Clear();
            float now = Time.unscaledTime;
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                Vector2 pos = mouse.position.ReadValue();
                samples.Add(new PointerSample(now, ToMm(pos), -1, PointerButton.Secondary,
                    PointerPhase.Began, IsMouseOverUI(pos)));
            }

            Pointer pointer = Pointer.current;
            if (pointer != null)
            {
                PointerPhase phase = pointer.press.wasPressedThisFrame ? PointerPhase.Began
                    : pointer.press.isPressed ? PointerPhase.Held
                    : pointer.press.wasReleasedThisFrame ? PointerPhase.Ended : PointerPhase.None;
                Touchscreen touch = Touchscreen.current;
                int id = pointer is Touchscreen screen ? screen.primaryTouch.touchId.ReadValue() : -1;
                if (phase == PointerPhase.Began) primaryPointerId = id;
                if (phase == PointerPhase.Ended || phase == PointerPhase.None) id = primaryPointerId;
                bool overUI = phase == PointerPhase.Began && IsPointerOverUI();
                GestureTargetClass targetClass = GestureTargetClass.None;
                int targetId = -1;
                hasFrameTarget = false;
                if (phase == PointerPhase.Began && !overUI)
                {
                    // Resolved here so the classifier can tell ground from villager for
                    // double-tap; PointerDown reuses it rather than raycasting again.
                    frameTarget = ResolveTarget(pointer.position.ReadValue());
                    hasFrameTarget = true;
                    targetClass = frameTarget.kind == GestureTargetKind.Villager
                        ? (selectedFilter != null && selectedFilter(frameTarget.id)
                            ? GestureTargetClass.SelectedVillager : GestureTargetClass.Villager)
                        : frameTarget.kind == GestureTargetKind.Node ? GestureTargetClass.Node : GestureTargetClass.None;
                    targetId = frameTarget.id;
                }
                samples.Add(new PointerSample(now, ToMm(pointer.position.ReadValue()), id,
                    PointerButton.Primary, phase, overUI, targetClass, targetId));
                if (touch != null)
                {
                    int activeTouches = 0;
                    foreach (var finger in touch.touches)
                        if (finger.press.isPressed) activeTouches++;
                    bool checkTouchUI = activeTouches >= 2 && State != GestureState.Pinching && State != GestureState.TwoFinger;
                    foreach (var finger in touch.touches)
                        if (finger.press.isPressed)
                            samples.Add(new PointerSample(now, ToMm(finger.position.ReadValue()),
                                finger.touchId.ReadValue(), PointerButton.Touch, PointerPhase.Held,
                                checkTouchUI && IsMouseOverUI(finger.position.ReadValue())));
                }
            }
            classifier.ProcessFrame(samples);
            classifier.AdvanceTime(now);
            hasFrameTarget = false;
            if (classifier.CurrentStroke.Count == 0) strokePoints.Clear();
        }

        public void ApplySettings(NodeWar.Settings.GameSettingsData settings)
        {
            classifier?.ApplySettings(settings);
        }

        public bool IsEnabled(NodeWar.Settings.InputSlot slot) => classifier == null
            ? NodeWar.Settings.InputBindings.DefaultFor(slot).enabled : classifier.IsEnabled(slot);

        public NodeWar.Settings.InputAction ActionFor(NodeWar.Settings.InputSlot slot) => classifier == null
            ? (NodeWar.Settings.InputAction)NodeWar.Settings.InputBindings.DefaultFor(slot).action : classifier.ActionFor(slot);

        private static GesturePoint ToMm(Vector2 position)
        {
            float scale = ScreenMetrics.PixelsPerMm;
            return new GesturePoint(position.x / scale, position.y / scale);
        }

        private static Vector2 ToPixels(GesturePoint position)
        {
            float scale = ScreenMetrics.PixelsPerMm;
            return new Vector2(position.X * scale, position.Y * scale);
        }

        private Vector2 ToPaintPixels(GesturePoint point) =>
            new Vector2(point.X * paintPixelsPerMm, point.Y * paintPixelsPerMm);

        private void Publish(GestureEvent gesture)
        {
            Vector2 pos = ToPixels(gesture.Position);
            switch (gesture.Kind)
            {
                case GestureEventKind.PointerDown:
                    strokePoints.Clear();
                    downTarget = hasFrameTarget ? frameTarget : ResolveTarget(pos);
                    OnPointerDown?.Invoke(downTarget);
                    break;
                case GestureEventKind.Cancelled:
                    if (classifier.CurrentStroke.Count == 0) strokePoints.Clear();
                    OnGestureCancelled?.Invoke();
                    break;
                case GestureEventKind.Tap:
                    OnTap?.Invoke(gesture.TargetClass == GestureTargetClass.Node
                        ? new GestureTarget(GestureTargetKind.Node, gesture.TargetId) : downTarget);
                    break;
                case GestureEventKind.DoubleTapNode:
                    OnDoubleTapNode?.Invoke(new GestureTarget(GestureTargetKind.Node, gesture.TargetId));
                    break;
                case GestureEventKind.TripleTapNode:
                    OnTripleTapNode?.Invoke(new GestureTarget(GestureTargetKind.Node, gesture.TargetId));
                    break;
                case GestureEventKind.OrderBegin:
                    orderStartNode = NodeAt(pos);
                    OnOrderDragBegin?.Invoke(pos);
                    break;
                case GestureEventKind.OrderUpdate: OnOrderDragUpdate?.Invoke(pos); break;
                case GestureEventKind.OrderEnd: FinishOrderDrag(pos); break;
                case GestureEventKind.OrderCancel: OnOrderDragEnd?.Invoke(); break;
                case GestureEventKind.HoldInfo: OnHold?.Invoke(downTarget); break;
                case GestureEventKind.TwoFingerTap: OnTwoFingerTap?.Invoke(); break;
                case GestureEventKind.DoubleTapGround: OnDoubleTapGround?.Invoke(); break;
                case GestureEventKind.DoubleTapVillager: OnDoubleTapVillager?.Invoke(downTarget); break;
                case GestureEventKind.SecondaryClick:
                    OnSecondaryClick?.Invoke(ResolveTarget(pos, nodesOnly: true));
                    break;
                case GestureEventKind.PanBegin: OnPanBegin?.Invoke(pos); break;
                case GestureEventKind.PanUpdate: OnPanUpdate?.Invoke(pos); break;
                case GestureEventKind.PanEnd: OnPanEnd?.Invoke(); break;
                case GestureEventKind.LassoBegin:
                    paintPixelsPerMm = ScreenMetrics.PixelsPerMm;
                    CurrentPaintRadiusPx = thresholds.paintRadiusMm * paintPixelsPerMm;
                    pos = ToPaintPixels(gesture.Position);
                    strokePoints.Clear();
                    strokePoints.Add(pos);
                    OnLassoBegin?.Invoke(pos);
                    break;
                case GestureEventKind.LassoPoint:
                    pos = ToPaintPixels(gesture.Position);
                    strokePoints.Add(pos);
                    OnLassoPoint?.Invoke(pos);
                    break;
                case GestureEventKind.LassoComplete:
                    strokePoints.Clear();
                    foreach (GesturePoint point in gesture.Points) strokePoints.Add(ToPaintPixels(point));
                    OnLassoComplete?.Invoke(strokePoints);
                    break;
                case GestureEventKind.ZoomBegin: strokePoints.Clear(); OnZoomBegin?.Invoke(); break;
                case GestureEventKind.ZoomUpdate: OnZoomUpdate?.Invoke(gesture.Scale); break;
                case GestureEventKind.ZoomEnd: OnZoomEnd?.Invoke(); break;
            }
            if (verboseLogging) Log(gesture.Kind.ToString());
        }
        // Release on another node orders; on the node it started from it was a tap that
        // rolled; on ground or UI it cancels and the selection stays.
        private void FinishOrderDrag(Vector2 pos)
        {
            int node = IsMouseOverUI(pos) ? -1 : NodeAt(pos);
            if (node >= 0 && node == orderStartNode) OnTap?.Invoke(downTarget);
            else if (node >= 0) OnOrderDrop?.Invoke(node);
            OnOrderDragEnd?.Invoke();
        }
        private GestureTarget ResolveTarget(Vector2 screenPos, bool nodesOnly = false)
        {
            Ray ray = cam.ScreenPointToRay(screenPos);
            RaycastHit hit;

            if (!nodesOnly)
            {
                pickCandidates.Clear();
                foreach (RaycastHit villagerHit in Physics.RaycastAll(ray, raycastDistance, villagerMask))
                {
                    int id = worldPicking.VillagerId(villagerHit.collider);
                    if (id < 0) continue;
                    Vector3 centre = cam.WorldToScreenPoint(villagerTransforms[id].position);
                    pickCandidates.Add(new VillagerPickCandidate(id, new GesturePoint(centre.x, centre.y),
                        villagerFilter == null || villagerFilter(id), centre.z > 0f));
                }
                // Raycast order is undefined; screen-centre distance wins, with ID breaking ties.
                int nearest = SelectionRules.NearestVillager(pickCandidates, new GesturePoint(screenPos.x, screenPos.y));
                if (nearest >= 0) return new GestureTarget(GestureTargetKind.Villager, nearest);
            }

            if (Physics.Raycast(ray, out hit, raycastDistance, nodeMask))
            {
                int id = worldPicking.NodeId(hit.collider);
                if (id >= 0) return new GestureTarget(GestureTargetKind.Node, id);
            }

            return GestureTarget.None();
        }

        private bool IsMouseOverUI(Vector2 screenPos)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            // Query this click's position, not the input module's cached hover
            // from a potentially earlier Update. PanelRaycaster covers the
            // UI Toolkit HUD and sheet; GraphicRaycaster covers legacy uGUI.
            var pointerData = new PointerEventData(eventSystem)
            {
                position = screenPos,
                pointerId = -1,
                button = PointerEventData.InputButton.Right
            };
            uiHits.Clear();
            eventSystem.RaycastAll(pointerData, uiHits);
            for (int i = 0; i < uiHits.Count; i++)
            {
                if (uiHits[i].module is UnityEngine.UI.GraphicRaycaster ||
                    uiHits[i].module is UnityEngine.UIElements.PanelRaycaster)
                    return true;
            }
            return false;
        }
        private bool IsPointerOverUI()
        {
            if (EventSystem.current == null) return false;

            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
                return EventSystem.current.IsPointerOverGameObject(touch.primaryTouch.touchId.ReadValue());

            return EventSystem.current.IsPointerOverGameObject();
        }

        private void Log(string message)
        {
            if (verboseLogging) Debug.Log("[GESTURE] " + message);
        }
    }
}
