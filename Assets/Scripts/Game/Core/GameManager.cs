using UnityEngine;
using NodeWar.Simulation;
using NodeWar.Config;

namespace NodeWar.Core
{
    public class GameManager : MonoBehaviour
    {
        [Header("Balance")]
        [SerializeField] private GameBalance balance;
        [SerializeField] private BoardConfig boardConfig;

        [Header("Node Prefabs")]
        [SerializeField] private GameObject nodePrefabDefault;
        [SerializeField] private GameObject nodePrefabCore;
        [SerializeField] private GameObject nodePrefabFarm;
        [SerializeField] private GameObject nodePrefabMine;
        [SerializeField] private GameObject nodePrefabVillage;
        [SerializeField] private GameObject nodePrefabBarracks;
        [SerializeField] private GameObject nodePrefabForge;
        [SerializeField] private GameObject nodePrefabCamp;
        [SerializeField] private GameObject nodePrefabShrine;
        [SerializeField] private GameObject nodePrefabArsenal;
        [SerializeField] private GameObject nodePrefabSanctuary;
        [SerializeField] private GameObject nodePrefabWatchtower;
        [SerializeField] private GameObject nodePrefabRampart;
        [SerializeField] private GameObject nodePrefabMarket;

        [Tooltip("One place per district for its art. A district's DistrictVisual.boardPrefab, when " +
                 "set, is the node prefab used for it; otherwise the nodePrefab* slot above, then the " +
                 "default. Its boardOffset / boardEuler / boardScale tune the art on the board. Empty " +
                 "entries change nothing.")]
        [SerializeField] private NodeWar.View.DistrictVisualTable districtVisuals;

        [Header("Villager Prefab")]
        [SerializeField] private GameObject villagerPrefab;

        [Header("Movement Routes")]
        [Tooltip("Shape of a drawn movement route. One instance, handed to both " +
                 "MovementPathRenderer and every VillagerView, so the curve the " +
                 "sprite walks and the curve drawn on the board cannot disagree.")]
        [SerializeField] private NodeWar.View.PathCurveSettings pathCurveSettings =
            new NodeWar.View.PathCurveSettings();

        [Tooltip("How much of an opponent route the player is allowed to see. " +
                 "The reveal is a real truncation, not a fade, so the cut is a " +
                 "rule rather than a look.")]
        [SerializeField] private NodeWar.View.OpponentRouteSettings opponentRouteSettings =
            new NodeWar.View.OpponentRouteSettings();

        [Header("Indicators")]
        [Tooltip("The in-match indicators: which kinds show, how loudly, when, " +
                 "and how they sit at the screen edge. Drawn by the UI Toolkit " +
                 "HUD only.")]
        [SerializeField] private NodeWar.View.IndicatorSettings indicatorSettings =
            new NodeWar.View.IndicatorSettings();

        [Tooltip("How hard the camera shakes on a breach, a capture and game over.")]
        [SerializeField] private NodeWar.View.ScreenShakeSettings screenShakeSettings =
            new NodeWar.View.ScreenShakeSettings();

        [Header("UI")]
        [SerializeField] private GameObject uiManagerPrefab;

        [Header("UI Toolkit HUD (migration)")]
        [Tooltip("Swap the uGUI HUD band for the UI Toolkit one. The node panels, " +
                 "draft UI and game-over panel are unaffected either way.")]
        [SerializeField] private bool useUIToolkitHUD;

        [Tooltip("Scene object carrying the UIDocument and GameplayHUDController. " +
                 "Created by Tools > Node War > Set Up UI Toolkit HUD.")]
        [SerializeField] private GameObject uiToolkitHudRoot;

        [Header("Transitions")]
        [SerializeField] private MatchTransitionController transitionController;

        [Header("Draft")]
        [SerializeField] private GameObject draftUIPrefab;

        [Tooltip("Swap the uGUI draft screen for the UI Toolkit one. Independent " +
                 "of the HUD toggle: the two phases never overlap, so there is no " +
                 "reason a half-finished migration has to move them together.")]
        [SerializeField] private bool useUIToolkitDraft;

        [Tooltip("Scene object carrying the UIDocument and DraftScreenController. " +
                 "Created by Tools > Node War > Set Up UI Toolkit Draft.")]
        [SerializeField] private GameObject uiToolkitDraftRoot;

        [SerializeField] private GameObject placementPreviewPrefab;
        [SerializeField] private GameObject gridCellMarkerPrefab;

        [Header("Runtime")]
        public SimulationState state;

        private MatchSession session;

        private void Awake()
        {
            session = new MatchSession(this, new MatchSession.References
            {
                balance = balance,
                boardConfig = boardConfig,
                nodePrefabDefault = nodePrefabDefault,
                nodePrefabCore = nodePrefabCore,
                nodePrefabFarm = nodePrefabFarm,
                nodePrefabMine = nodePrefabMine,
                nodePrefabVillage = nodePrefabVillage,
                nodePrefabBarracks = nodePrefabBarracks,
                nodePrefabForge = nodePrefabForge,
                nodePrefabCamp = nodePrefabCamp,
                nodePrefabShrine = nodePrefabShrine,
                nodePrefabArsenal = nodePrefabArsenal,
                nodePrefabSanctuary = nodePrefabSanctuary,
                nodePrefabWatchtower = nodePrefabWatchtower,
                nodePrefabRampart = nodePrefabRampart,
                nodePrefabMarket = nodePrefabMarket,
                districtVisuals = districtVisuals,
                villagerPrefab = villagerPrefab,
                pathCurveSettings = pathCurveSettings,
                opponentRouteSettings = opponentRouteSettings,
                indicatorSettings = indicatorSettings,
                screenShakeSettings = screenShakeSettings,
                uiManagerPrefab = uiManagerPrefab,
                useUIToolkitHUD = useUIToolkitHUD,
                uiToolkitHudRoot = uiToolkitHudRoot,
                transitionController = transitionController,
                draftUIPrefab = draftUIPrefab,
                useUIToolkitDraft = useUIToolkitDraft,
                uiToolkitDraftRoot = uiToolkitDraftRoot,
                placementPreviewPrefab = placementPreviewPrefab,
                gridCellMarkerPrefab = gridCellMarkerPrefab
            });
            state = session.State;
            session.Awake();
        }

        private void Update() => session.Update();
        private void LateUpdate() => session.LateUpdate();
        private void OnApplicationPause(bool paused) => session.OnApplicationPause(paused);
        private void OnDestroy() => session.OnDestroy();
    }
}
