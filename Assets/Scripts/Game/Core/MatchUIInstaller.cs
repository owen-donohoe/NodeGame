using UnityEngine;
using static UnityEngine.Object;
using NodeWar.Settings;
using NodeWar.Simulation;
using NodeWar.Config;
using NodeWar.Input;
using NodeWar.UI;
using NodeWar.Network;

namespace NodeWar.Core
{
    internal sealed class MatchUIInstaller
    {
        private NodePanelManager nodePanelManager;
        internal GameOverPanel gameOverPanel;
        private HUDManager hudManager;
        internal GameplayHUDController uiToolkitHud;
        internal NodeWar.View.IndicatorDirector indicatorDirector;
        internal NodeWar.View.ScreenShakeDirector screenShake;
        private readonly GameBalance balance;
        private readonly NodeWar.View.OpponentRouteSettings opponentRouteSettings;
        private readonly NodeWar.View.IndicatorSettings indicatorSettings;
        private readonly NodeWar.View.ScreenShakeSettings screenShakeSettings;
        private readonly NodeWar.View.BreachCueSettings breachCues;
        private readonly GameObject uiManagerPrefab;
        private readonly bool useUIToolkitHUD;
        private readonly GameObject uiToolkitHudRoot;
        private readonly MatchTransitionController transitionController;
        private readonly SimulationState state;
        private readonly CameraController cameraController;
        private readonly InputBuffer inputBuffer;
        private readonly GameObject host;
        private readonly IGameSettingsStore settingsStore;
        private readonly MatchWorldInstaller world;
        private readonly System.Action ReturnToLobby;
        private readonly System.Action OnSurrenderConfirmed;

        internal MatchUIInstaller(GameBalance balance,
            NodeWar.View.OpponentRouteSettings opponentRouteSettings,
            NodeWar.View.IndicatorSettings indicatorSettings,
            NodeWar.View.ScreenShakeSettings screenShakeSettings,
            NodeWar.View.BreachCueSettings breachCues,
            GameObject uiManagerPrefab,
            bool useUIToolkitHUD,
            GameObject uiToolkitHudRoot,
            MatchTransitionController transitionController,
            SimulationState state,
            CameraController cameraController,
            InputBuffer inputBuffer,
            GameObject host,
            IGameSettingsStore settingsStore,
            MatchWorldInstaller world,
            System.Action ReturnToLobby,
            System.Action OnSurrenderConfirmed)
        {
            this.balance = balance ?? throw new System.ArgumentNullException(nameof(balance));
            this.opponentRouteSettings = opponentRouteSettings;
            this.indicatorSettings = indicatorSettings;
            this.screenShakeSettings = screenShakeSettings;
            this.breachCues = breachCues;
            this.uiManagerPrefab = uiManagerPrefab != null ? uiManagerPrefab : throw new System.ArgumentNullException(nameof(uiManagerPrefab));
            this.useUIToolkitHUD = useUIToolkitHUD;
            this.uiToolkitHudRoot = uiToolkitHudRoot;
            this.transitionController = transitionController;
            this.state = state ?? throw new System.ArgumentNullException(nameof(state));
            this.cameraController = cameraController;
            this.inputBuffer = inputBuffer ?? throw new System.ArgumentNullException(nameof(inputBuffer));
            this.host = host ?? throw new System.ArgumentNullException(nameof(host));
            this.settingsStore = settingsStore;
            this.world = world ?? throw new System.ArgumentNullException(nameof(world));
            this.ReturnToLobby = ReturnToLobby ?? throw new System.ArgumentNullException(nameof(ReturnToLobby));
            this.OnSurrenderConfirmed = OnSurrenderConfirmed ?? throw new System.ArgumentNullException(nameof(OnSurrenderConfirmed));
        }

        internal void InitializeUI(LockstepCore lockstep, NodeWar.Backend.DisconnectHold disconnectHold)
        {
            host.AddComponent<MatchPresentationData>();
            GameObject uiGO = Instantiate(uiManagerPrefab);
            uiGO.name = "UIManager";

            hudManager = uiGO.GetComponent<HUDManager>();
            if (hudManager != null)
                hudManager.Initialize(state, world.debugPlayerSwitch, balance.Data.breachThreshold);

            nodePanelManager = uiGO.GetComponentInChildren<NodePanelManager>();
            world.outlineDriver.BindPanel(nodePanelManager);
            if (nodePanelManager != null)
                nodePanelManager.Initialize(state, inputBuffer, world.selectionSystem, world.debugPlayerSwitch,
                                            world.tickProvider, balance.Data);

            // After the node panel, not before: the new HUD subscribes to it,
            // and suppressing a manager that has not been initialised would hand
            // the sheet an event source with no simulation behind it.
            ApplyHUDStackChoice(uiGO, lockstep, disconnectHold);

            gameOverPanel = uiGO.GetComponentInChildren<GameOverPanel>(true);
            if (gameOverPanel != null)
                gameOverPanel.OnReturnToLobby += ReturnToLobby;
            else
                Debug.LogWarning("[GameManager] GameOverPanel not found in UIManager prefab.");

            WireGestureRouting();
        }

        private void ApplyHUDStackChoice(GameObject uiGO, LockstepCore lockstep, NodeWar.Backend.DisconnectHold disconnectHold)
        {
            if (hudManager != null) hudManager.enabled = true;
            if (uiToolkitHudRoot != null) uiToolkitHudRoot.SetActive(false);
            Canvas legacyCanvas = null;
            Canvas[] canvases = uiGO.GetComponentsInChildren<Canvas>(true);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i].gameObject.name != "HUD_Canvas") continue;
                legacyCanvas = canvases[i];
                legacyCanvas.gameObject.SetActive(true);
                break;
            }

            if (!useUIToolkitHUD)
            {
                return;
            }

            if (uiToolkitHudRoot == null)
            {
                Debug.LogWarning("[GameManager] useUIToolkitHUD is on but no uiToolkitHudRoot " +
                                 "is assigned. Keeping the uGUI HUD. Run " +
                                 "Tools > Node War > Set Up UI Toolkit HUD.");
                return;
            }

            if (legacyCanvas == null)
            {
                Debug.LogError("[GameManager] Could not find HUD_Canvas in the UI prefab, so the " +
                               "uGUI HUD cannot be hidden. Leaving the UI Toolkit HUD off rather " +
                               "than drawing both.");
                return;
            }

            uiToolkitHud = uiToolkitHudRoot.GetComponent<GameplayHUDController>();

            if (uiToolkitHud == null)
            {
                Debug.LogWarning("[GameManager] uiToolkitHudRoot has no GameplayHUDController.");
                return;
            }

            uiToolkitHudRoot.SetActive(true);

            // The settings card's routes toggle writes the same
            // OpponentRouteSettings instance the path renderer reads every
            // frame. Bound here rather than where the renderer is created,
            // because InitializeInputSystems runs before InitializeUI and
            // uiToolkitHud is still null at that point.
            uiToolkitHud.BindRouteSettings(opponentRouteSettings);
            uiToolkitHud.BindBreachCues(breachCues);

            uiToolkitHud.Initialize(state, world.debugPlayerSwitch, balance.Data.breachThreshold,
                                    inputBuffer, world.tickProvider, balance.Data, nodePanelManager,
                                    world.selectionSystem, settingsStore);

            uiToolkitHud.ReturnToLobby += ReturnToLobby;

            uiToolkitHud.BindCamera(cameraController);

            indicatorDirector = new NodeWar.View.IndicatorDirector(state, world.tickProvider, indicatorSettings,
                opponentRouteSettings,
                () => world.debugPlayerSwitch.GetCurrentPlayerID());
            indicatorDirector.SetVillagerPositioners(world.villagerPositioners);
            indicatorDirector.SetVillagerTransforms(world.villagerTransforms);
            uiToolkitHud.BindIndicators(indicatorDirector);

            screenShake = new NodeWar.View.ScreenShakeDirector(state, world.tickProvider, screenShakeSettings,
                () => world.debugPlayerSwitch.GetCurrentPlayerID(),
                (strength, seconds) => { if (cameraController != null) cameraController.Shake(strength, seconds); });

            MatchConnection emoteMatch = MatchConnection.Instance;
            if (disconnectHold != null)
            {
                uiToolkitHud.HoldActionClicked += () => disconnectHold.Act(Time.realtimeSinceStartup);
                uiToolkitHud.SurrenderConfirmed += OnSurrenderConfirmed;
                uiToolkitHud.EnableSurrender(disconnectHold.IsRanked);
            }

            if (emoteMatch != null && emoteMatch.isNetworked)
                uiToolkitHud.BindEmotes(lockstep, () => emoteMatch.localPlayerID);
            else
                uiToolkitHud.BindEmotes(new LocalEmoteChannel(),
                    () => world.debugPlayerSwitch.GetCurrentPlayerID());

            if (transitionController != null)
                transitionController.SetCountdownPresenter(uiToolkitHud);

            // Only hand the node panel over if the new sheet actually exists.
            // Without a layout assigned the uGUI panel keeps the job, which is
            // better than a tap that opens nothing at all.
            if (nodePanelManager != null)
                nodePanelManager.SetSuppressed(uiToolkitHud.HasNodeSheet);

            legacyCanvas.gameObject.SetActive(false);
            if (hudManager != null) hudManager.enabled = false;
        }

        private void WireGestureRouting()
        {
            world.tapRouter.Initialize(world.gestureSource, world.selectionSystem, world.commandSystem, nodePanelManager);
            world.tapRouter.SetCameraController(cameraController);

            world.selectionSystem.SetGestureRouted(true);

            world.commandSystem.SetGestureSource(world.gestureSource);
            world.commandSystem.SetGestureRouted(true);

            if (nodePanelManager != null)
            {
                nodePanelManager.SetGestureRouted(true);
                nodePanelManager.SetGestureSource(world.gestureSource);
                nodePanelManager.SetCameraController(cameraController);
                nodePanelManager.SetNodeViews(world.nodeViews);
            }
        }
    }
}
