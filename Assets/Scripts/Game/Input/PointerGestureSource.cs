using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using NodeWar.Settings;

namespace NodeWar.Input
{
    /// <summary>
    /// The single pointer reader for gameplay selection and move orders.
    /// CameraController separately handles desktop middle-drag and scroll.
    ///
    /// Previously SelectionSystem, CommandSystem and NodePanelManager each
    /// raycast the same press independently and guessed at what the others would
    /// do with it -- NodePanelManager already carried a defensive villager
    /// raycast purely to avoid stealing clicks from SelectionSystem. That race is
    /// what this replaces: a press is resolved once, here, and the result is
    /// published. Consumers act on intent and never read a device.
    ///
    /// Mouse and touch share one path. Touchscreen derives from Pointer, so the
    /// same press/position controls serve both and Editor testing exercises the
    /// same code the phone runs.
    /// </summary>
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

        // ===== EVENTS =====

        /// <summary>
        /// Fired the instant a press begins, before the gesture has resolved.
        /// This is what drives the touch-down flash: feedback must start before
        /// we know whether this becomes a tap, a pan or a lasso.
        /// </summary>
        public event Action<GestureTarget> OnPointerDown;

        /// <summary>A pending selection was abandoned -- the press became a pan or was cancelled.</summary>
        public event Action OnGestureCancelled;

        /// <summary>Short press and release within the slop. The only thing that changes selection by touch.</summary>
        public event Action<GestureTarget> OnTap;

        /// <summary>Desktop right-click destination, resolved against nodes only after the UI guard.</summary>
        public event Action<GestureTarget> OnSecondaryClick;

        /// <summary>Two taps on empty ground. The second tap's own OnTap is replaced by this.</summary>
        public event Action OnDoubleTapGround;

        /// <summary>Two taps on the same villager.</summary>
        public event Action<GestureTarget> OnDoubleTapVillager;
        public event Action<GestureTarget> OnDoubleTapNode;
        public event Action<GestureTarget> OnTripleTapNode;

        /// <summary>
        /// An order drag from an already-selected villager began, is moving, or ended.
        /// End is raised last, after Drop or a tap, and also on cancel, so a preview
        /// can always be closed by it.
        /// </summary>
        public event Action<Vector2> OnOrderDragBegin;
        public event Action<Vector2> OnOrderDragUpdate;
        public event Action OnOrderDragEnd;

        /// <summary>The order drag was released on a node other than the one it started on.</summary>
        public event Action<int> OnOrderDrop;

        /// <summary>A still hold on a node or villager, with no drag.</summary>
        public event Action<GestureTarget> OnHold;

        /// <summary>A quick two-finger touch that neither travelled nor spread.</summary>
        public event Action OnTwoFingerTap;

        public event Action<Vector2> OnPanBegin;
        public event Action<Vector2> OnPanUpdate;
        public event Action OnPanEnd;

        public event Action<Vector2> OnLassoBegin;
        public event Action<Vector2> OnLassoPoint;
        public event Action<IReadOnlyList<Vector2>> OnLassoComplete;

        /// <summary>
        /// A pinch began. Consumers capture whatever they are about to scale here.
        ///
        /// The pair below publish a scale measured from that captured start,
        /// never a per-frame delta. An accumulating delta drifts: every frame's
        /// rounding is kept, and a pinch that returns the fingers to exactly
        /// where they started would not return the camera with them.
        /// </summary>
        public event Action OnZoomBegin;

        /// <summary>
        /// Scale relative to the pinch start. Above 1 means zoom in (fingers
        /// spreading), below 1 means out.
        /// </summary>
        public event Action<float> OnZoomUpdate;

        public event Action OnZoomEnd;

        // ===== STATE =====

        private GestureClassifier classifier;
        private GestureTarget downTarget;
        private readonly List<Vector2> strokePoints = new List<Vector2>();
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private readonly List<PointerSample> samples = new List<PointerSample>();
        private readonly List<VillagerPickCandidate> pickCandidates = new List<VillagerPickCandidate>();
        private Camera cam;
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
        /// <summary>Frozen at paint begin and retained through every completion subscriber.</summary>
        public float CurrentPaintRadiusPx { get; private set; }
        private float paintPixelsPerMm;
        public bool PanSuppressed => classifier != null && classifier.PanSuppressed;
        private System.Func<int, bool> villagerFilter;

        /// <summary>
        /// Decides whether a villager is a tap target at all. Supplied rather
        /// than implemented here so the input layer does not need to know what
        /// makes a villager selectable -- SelectionSystem owns that rule and
        /// this only asks it.
        /// </summary>
        public void SetVillagerFilter(System.Func<int, bool> filter)
        {
            villagerFilter = filter;
        }

        /// <summary>Whether a villager is already selected; only those can start an order drag.</summary>
        public void SetSelectedFilter(System.Func<int, bool> filter)
        {
            selectedFilter = filter;
        }

        /// <summary>The node under a screen point, or -1. Nodes only, like right-click.</summary>
        public int NodeAt(Vector2 screenPos)
        {
            GestureTarget target = ResolveTarget(screenPos, nodesOnly: true);
            return target.kind == GestureTargetKind.Node ? target.id : -1;
        }

        public void Initialize(Camera camera)
        {
            cam = camera != null ? camera : Camera.main;
            villagerMask = LayerMask.GetMask(villagerLayerName);
            nodeMask = LayerMask.GetMask(nodeLayerName);
            if (classifier == null)
            {
                classifier = new GestureClassifier(NodeWar.Settings.InputBindings.CreateDefault(),
                    thresholds.tapSlopMm, thresholds.longPressTime, thresholds.lassoDecimationMm,
                    thresholds.maxLassoPoints, thresholds.pinchDeadZoneMm, 1f / ScreenMetrics.PixelsPerMm,
                    GestureThresholds.HoldStillnessMm);
                classifier.Published += Publish;
                if (NodeWar.Lobby.PlayerProfile.Instance != null)
                    classifier.ApplySettings(NodeWar.Lobby.PlayerProfile.Instance.Settings);
            }
            initialized = true;
        }

        private void Awake()
        {
            if (!initialized) Initialize(Camera.main);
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

        // ===== RESOLUTION =====

        /// <summary>
        /// Resolves the world target at press time. Primary presses prefer a
        /// selectable villager; right-click destinations search only nodes.
        /// </summary>
        private GestureTarget ResolveTarget(Vector2 screenPos, bool nodesOnly = false)
        {
            if (cam == null) return GestureTarget.None();

            Ray ray = cam.ScreenPointToRay(screenPos);
            RaycastHit hit;

            if (!nodesOnly)
            {
                pickCandidates.Clear();
                foreach (RaycastHit villagerHit in Physics.RaycastAll(ray, raycastDistance, villagerMask))
                {
                    var villager = villagerHit.collider.GetComponentInParent<NodeWar.View.VillagerView>();
                    if (villager == null) continue;
                    int id = villager.GetVillagerID();
                    Vector3 centre = cam.WorldToScreenPoint(villager.transform.position);
                    pickCandidates.Add(new VillagerPickCandidate(id, new GesturePoint(centre.x, centre.y),
                        villagerFilter == null || villagerFilter(id), centre.z > 0f));
                }
                // Raycast order is undefined; screen-centre distance wins, with ID breaking ties.
                int nearest = SelectionRules.NearestVillager(pickCandidates, new GesturePoint(screenPos.x, screenPos.y));
                if (nearest >= 0) return new GestureTarget(GestureTargetKind.Villager, nearest);
            }

            if (Physics.Raycast(ray, out hit, raycastDistance, nodeMask))
            {
                var node = hit.collider.GetComponentInParent<NodeWar.View.NodeView>();
                if (node != null)
                    return new GestureTarget(GestureTargetKind.Node, node.GetNodeID());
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

        /// <summary>
        /// EventSystem's pointer-over test needs the touch id on a touchscreen;
        /// the no-argument overload silently reports the mouse and would let
        /// every touch fall through UI on device.
        /// </summary>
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
