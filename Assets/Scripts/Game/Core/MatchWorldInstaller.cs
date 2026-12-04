using UnityEngine;
using static UnityEngine.Object;
using NodeWar.Settings;
using NodeWar.Simulation;
using NodeWar.Config;
using NodeWar.Input;
using NodeWar.Debugging;
using NodeWar.UI;
using NodeWar.Network;
using NodeWar.View.Outline;
using NodeWar.Contracts;

namespace NodeWar.Core
{
    internal sealed class MatchWorldInstaller
    {
        private Transform nodeParent;
        private Transform villagerParent;
        private NodeWar.View.WorldPicking worldPicking;
        internal SelectionSystem selectionSystem;
        internal CommandSystem commandSystem;
        internal DebugPlayerSwitch debugPlayerSwitch;
        internal NodeWar.View.VillagerPositioner[] villagerPositioners;
        internal Transform[] villagerTransforms;
        internal OutlineGroup[] villagerOutlines;
        private OutlineGroup[] nodeOutlines;
        internal NodeWar.View.OutlineDriver outlineDriver;
        internal NodeWar.View.NodePresentation[] nodePresentations;
        internal NodeWar.View.NodeView[] nodeViews;
        internal NodeWar.View.MovementPathRenderer pathRenderer;
        internal NodeWar.View.PendingOrderView pendingOrderView;
        internal NodeWar.Input.PointerGestureSource gestureSource;
        internal NodeWar.Input.TapRouter tapRouter;
        internal NodeWar.Input.HitFlashRouter hitFlashRouter;
        internal ITickProvider tickProvider;
        private readonly GameBalance balance;
        private readonly BoardConfig boardConfig;
        private readonly GameObject nodePrefabDefault;
        private readonly GameObject nodePrefabCore;
        private readonly GameObject nodePrefabFarm;
        private readonly GameObject nodePrefabMine;
        private readonly GameObject nodePrefabVillage;
        private readonly GameObject nodePrefabBarracks;
        private readonly GameObject nodePrefabForge;
        private readonly GameObject nodePrefabCamp;
        private readonly GameObject nodePrefabShrine;
        private readonly GameObject nodePrefabArsenal;
        private readonly GameObject nodePrefabSanctuary;
        private readonly GameObject nodePrefabWatchtower;
        private readonly GameObject nodePrefabRampart;
        private readonly GameObject nodePrefabMarket;
        private readonly NodeWar.View.DistrictVisualTable districtVisuals;
        private readonly GameObject villagerPrefab;
        private readonly NodeWar.View.PathCurveSettings pathCurveSettings;
        private readonly NodeWar.View.OpponentRouteSettings opponentRouteSettings;
        private readonly NodeWar.View.BreachCueSettings breachCues;
        private readonly SimulationState state;
        private readonly CameraController cameraController;
        private readonly InputBuffer inputBuffer;
        private readonly System.Func<int, int, Transform, GameObject> createPierNode;
        private readonly GameObject host;
        private readonly IGameSettingsStore settingsStore;

        internal MatchWorldInstaller(GameBalance balance,
            BoardConfig boardConfig,
            GameObject nodePrefabDefault,
            GameObject nodePrefabCore,
            GameObject nodePrefabFarm,
            GameObject nodePrefabMine,
            GameObject nodePrefabVillage,
            GameObject nodePrefabBarracks,
            GameObject nodePrefabForge,
            GameObject nodePrefabCamp,
            GameObject nodePrefabShrine,
            GameObject nodePrefabArsenal,
            GameObject nodePrefabSanctuary,
            GameObject nodePrefabWatchtower,
            GameObject nodePrefabRampart,
            GameObject nodePrefabMarket,
            NodeWar.View.DistrictVisualTable districtVisuals,
            GameObject villagerPrefab,
            NodeWar.View.PathCurveSettings pathCurveSettings,
            NodeWar.View.OpponentRouteSettings opponentRouteSettings,
            NodeWar.View.BreachCueSettings breachCues,
            SimulationState state,
            CameraController cameraController,
            InputBuffer inputBuffer,
            System.Func<int, int, Transform, GameObject> createPierNode,
            GameObject host,
            IGameSettingsStore settingsStore)
        {
            this.balance = balance ?? throw new System.ArgumentNullException(nameof(balance));
            this.boardConfig = boardConfig ?? throw new System.ArgumentNullException(nameof(boardConfig));
            this.nodePrefabDefault = nodePrefabDefault;
            this.nodePrefabCore = nodePrefabCore;
            this.nodePrefabFarm = nodePrefabFarm;
            this.nodePrefabMine = nodePrefabMine;
            this.nodePrefabVillage = nodePrefabVillage;
            this.nodePrefabBarracks = nodePrefabBarracks;
            this.nodePrefabForge = nodePrefabForge;
            this.nodePrefabCamp = nodePrefabCamp;
            this.nodePrefabShrine = nodePrefabShrine;
            this.nodePrefabArsenal = nodePrefabArsenal;
            this.nodePrefabSanctuary = nodePrefabSanctuary;
            this.nodePrefabWatchtower = nodePrefabWatchtower;
            this.nodePrefabRampart = nodePrefabRampart;
            this.nodePrefabMarket = nodePrefabMarket;
            this.districtVisuals = districtVisuals;
            this.villagerPrefab = villagerPrefab != null ? villagerPrefab : throw new System.ArgumentNullException(nameof(villagerPrefab));
            this.pathCurveSettings = pathCurveSettings;
            this.opponentRouteSettings = opponentRouteSettings;
            this.breachCues = breachCues;
            this.state = state ?? throw new System.ArgumentNullException(nameof(state));
            this.cameraController = cameraController;
            this.inputBuffer = inputBuffer ?? throw new System.ArgumentNullException(nameof(inputBuffer));
            this.createPierNode = createPierNode ?? throw new System.ArgumentNullException(nameof(createPierNode));
            this.host = host ?? throw new System.ArgumentNullException(nameof(host));
            this.settingsStore = settingsStore;
        }

        internal void InitializeInputSystems()
        {
            villagerPositioners = new NodeWar.View.VillagerPositioner[state.nodes.Length];
            worldPicking = new NodeWar.View.WorldPicking(villagerPositioners);
            selectionSystem = host.AddComponent<SelectionSystem>();
            selectionSystem.Initialize(state, 0);

            commandSystem = host.AddComponent<CommandSystem>();
            commandSystem.Initialize(state, inputBuffer, selectionSystem, 0);

            debugPlayerSwitch = host.AddComponent<DebugPlayerSwitch>();
            debugPlayerSwitch.Initialize(selectionSystem, commandSystem);

            outlineDriver = host.AddComponent<NodeWar.View.OutlineDriver>();
            outlineDriver.Initialize(state, selectionSystem, Camera.main, balance.Data.claimThreshold);
            debugPlayerSwitch.OnPlayerSwitched += outlineDriver.OnPlayerSideChanged;

            gestureSource = host.AddComponent<NodeWar.Input.PointerGestureSource>();
            gestureSource.Initialize(Camera.main, worldPicking, settingsStore);

            tapRouter = host.AddComponent<NodeWar.Input.TapRouter>();

            hitFlashRouter = host.AddComponent<NodeWar.Input.HitFlashRouter>();
            hitFlashRouter.Initialize(gestureSource);

            // Lasso completion goes straight to the selection owner. Only
            // *taps* need arbitration -- a lasso has one meaning, so routing it
            // through TapRouter would add indirection without removing any.
            selectionSystem.SetGestureSource(gestureSource);

            gestureSource.SetVillagerFilter(selectionSystem.IsSelectable);
            gestureSource.SetSelectedFilter(selectionSystem.IsSelected);

            if (cameraController != null)
                cameraController.SetGestureSource(gestureSource);

            CreateSelectionLasso();
            CreateMovementPathRenderer();
        }

        private void CreateMovementPathRenderer()
        {
            GameObject routesGO = new GameObject("MovementRoutes");
            pathRenderer = routesGO.AddComponent<NodeWar.View.MovementPathRenderer>();

            // Read straight from the cross-scene MatchConnection rather than
            // waiting on OnPlayerSideChanged: DebugPlayerSwitch.LockToPlayer
            // fires that event before GameManager subscribes to it, so a
            // networked player 1 would otherwise be left watching player 0
            // routes. The event still corrects the Tab-key debug switch.
            MatchConnection match = MatchConnection.Instance;
            int localPID = (match != null && match.isNetworked) ? match.localPlayerID : 0;
            pathRenderer.Initialize(state, localPID, pathCurveSettings,
                                    opponentRouteSettings, tickProvider, Camera.main, settingsStore);
            pathRenderer.SetVillagerPositioners(villagerPositioners);

            // The provisional route between issuing a move and lockstep
            // applying it. A child of the routes object so it shares its
            // lifetime and the material it borrows.
            pendingOrderView = routesGO.AddComponent<NodeWar.View.PendingOrderView>();
            pendingOrderView.Initialize(state, localPID, pathCurveSettings, pathRenderer);
            pendingOrderView.SetVillagerPositioners(villagerPositioners);
            pendingOrderView.SetVillagerTransforms(villagerTransforms);
            commandSystem.MoveIssued += pendingOrderView.OnMoveIssued;
            commandSystem.OrderDragBegan += pendingOrderView.BeginHover;
            commandSystem.OrderDragHover += pendingOrderView.SetHoverNode;
            commandSystem.OrderDragEnded += pendingOrderView.EndHover;
        }

        private void CreateSelectionLasso()
        {
            GameObject lassoGO = new GameObject("SelectionLasso");
            lassoGO.AddComponent<LineRenderer>();
            SelectionLasso lasso = lassoGO.AddComponent<SelectionLasso>();
            lasso.Initialize(gestureSource, Camera.main);

            GameObject cueGO = new GameObject("LassoArmedCue");
            LassoArmedCue cue = cueGO.AddComponent<LassoArmedCue>();
            cue.Initialize(gestureSource, Camera.main, cameraController);
        }

        private NodeWar.View.DistrictVisual BoardVisualFor(DistrictType type)
        {
            return districtVisuals != null ? districtVisuals.For(type) : null;
        }

        private GameObject SpawnBoardNode(DistrictType type, Transform parent)
        {
            GameObject nodeGO = Instantiate(GetPrefabForDistrict(type), parent);
            NodeWar.View.BoardArtPlacer.Apply(nodeGO, BoardVisualFor(type));
            return nodeGO;
        }

        private GameObject GetPrefabForDistrict(DistrictType type)
        {
            GameObject prefab = null;
            switch (type)
            {
                case DistrictType.Core: prefab = nodePrefabCore; break;
                case DistrictType.Farm: prefab = nodePrefabFarm; break;
                case DistrictType.Mine: prefab = nodePrefabMine; break;
                case DistrictType.Village: prefab = nodePrefabVillage; break;
                case DistrictType.Barracks: prefab = nodePrefabBarracks; break;
                case DistrictType.Forge: prefab = nodePrefabForge; break;
                case DistrictType.Camp: prefab = nodePrefabCamp; break;
                case DistrictType.Shrine: prefab = nodePrefabShrine; break;
                case DistrictType.Arsenal: prefab = nodePrefabArsenal; break;
                case DistrictType.Sanctuary: prefab = nodePrefabSanctuary; break;
                case DistrictType.Watchtower: prefab = nodePrefabWatchtower; break;
                case DistrictType.Rampart: prefab = nodePrefabRampart; break;
                case DistrictType.Market: prefab = nodePrefabMarket; break;
                default: prefab = nodePrefabDefault; break;
            }
            NodeWar.View.DistrictVisual visual = BoardVisualFor(type);
            GameObject fromTable = visual != null ? visual.boardPrefab : null;
            return NodeWar.View.BoardArtRules.ChoosePrefab(fromTable, prefab, nodePrefabDefault, p => p != null);
        }

        internal void SpawnNodeViews()
        {
            nodeParent = new GameObject("NodeViews").transform;
            nodePresentations = new NodeWar.View.NodePresentation[state.nodes.Length];
            nodeViews = new NodeWar.View.NodeView[state.nodes.Length];
            nodeOutlines = new OutlineGroup[state.nodes.Length];

            for (int i = 0; i < state.nodes.Length; i++)
            {
                NodeData node = state.nodes[i];
                NodeWar.View.DistrictVisual visual = BoardVisualFor(node.districtType);
                GameObject nodeGO = node.districtType == DistrictType.Pier &&
                    (visual == null || visual.boardPrefab == null)
                    ? createPierNode(node.gridX, node.gridZ, nodeParent)
                    : SpawnBoardNode(node.districtType, nodeParent);
                nodeGO.name = "NodeView_" + i + "_" + state.nodes[i].districtType.ToString();
                nodeGO.transform.position = new Vector3(
                    state.nodes[i].gridX * boardConfig.nodeScale,
                    0f,
                    state.nodes[i].gridZ * boardConfig.nodeScale);

                NodeWar.View.NodeView view = nodeGO.GetComponent<NodeWar.View.NodeView>();
                if (view != null)
                    view.Initialize(state, i, balance.Data.claimThreshold);
                nodeViews[i] = view;

                NodeWar.View.VillagerPositioner slotManager = nodeGO.GetComponent<NodeWar.View.VillagerPositioner>();
                if (slotManager == null)
                    slotManager = nodeGO.AddComponent<NodeWar.View.VillagerPositioner>();
                slotManager.Initialize(i, boardConfig.nodeScale);
                villagerPositioners[i] = slotManager;

                NodeWar.View.NodePresentation presentation = nodeGO.GetComponent<NodeWar.View.NodePresentation>();
                if (presentation == null)
                    presentation = nodeGO.AddComponent<NodeWar.View.NodePresentation>();
                nodePresentations[i] = presentation;

                // Nodes are built after the camera has settled on a side (the
                // draft's, or the skip-draft board's), and POVChanged only
                // reports later turns.
                if (cameraController != null)
                    presentation.SetPOV(cameraController.POV);

                // One group for the whole node: the ground quad and every
                // building sprite share an ID, so the seams between them grow
                // no line and the node reads as a single silhouette. The
                // move-order pulse ring is a LineRenderer and the claim bar a
                // CanvasRenderer, so neither is collected.
                nodeOutlines[i] = nodeGO.AddComponent<OutlineGroup>();

                NodeClaimBar claimBar = nodeGO.GetComponentInChildren<NodeClaimBar>();
                if (claimBar != null)
                    claimBar.Initialize(state, i, balance.Data);
            }

            SpawnBreachBars();
            for (int i = 0; i < state.nodes.Length; i++)
                if (state.nodes[i].districtType == DistrictType.Storehouse)
                    villagerPositioners[i].gameObject.AddComponent<BankPips>().Initialize(state, i, boardConfig.nodeScale);

            outlineDriver.SetNodeGroups(nodeOutlines);

            for (int i = 0; i < nodePresentations.Length; i++)
            {
                nodePresentations[i].SetHidden();
            }

            selectionSystem.SetWorldPicking(worldPicking);
            pathRenderer.SetVillagerPositioners(villagerPositioners);
            pendingOrderView.SetVillagerPositioners(villagerPositioners);

            // Lets a move issued by node ID still fire the destination
            // highlight, which the raycast path got from the hit directly.
            commandSystem.SetOrderFeedback(new NodeWar.View.OrderFeedback(nodeViews));
        }

        private void SpawnBreachBars()
        {
            breachCues.breachBarMax = balance.Data.breachBarMax;
            if (breachCues.breachBarMax <= 0) return;

            for (int p = 0; p < state.players.Length; p++)
            {
                int core = state.players[p].coreNodeID;
                if (core < 0 || core >= villagerPositioners.Length || villagerPositioners[core] == null) continue;

                CoreBreachBar bar = villagerPositioners[core].gameObject.AddComponent<CoreBreachBar>();
                bar.Initialize(state, p, breachCues, boardConfig.nodeScale);
            }
        }

        internal void SpawnVillagerViews()
        {
            villagerParent = new GameObject("VillagerViews").transform;
            villagerTransforms = new Transform[state.villagers.Length];
            villagerOutlines = new OutlineGroup[state.villagers.Length];

            for (int i = 0; i < state.villagers.Length; i++)
                SpawnSingleVillagerView(i);

            BindVillagerViews();
        }

        internal void SpawnNewVillagerViews(int fromIndex, int toIndex, NodeWar.View.IndicatorDirector indicatorDirector)
        {
            Transform[] newArray = new Transform[toIndex];
            for (int i = 0; i < villagerTransforms.Length; i++)
                newArray[i] = villagerTransforms[i];
            villagerTransforms = newArray;

            // Grown in step. SpawnSingleVillagerView writes into this by index,
            // so a stale length here would silently stop outlining every
            // villager produced by a bonus spawn.
            OutlineGroup[] newOutlines = new OutlineGroup[toIndex];
            for (int i = 0; i < villagerOutlines.Length; i++)
                newOutlines[i] = villagerOutlines[i];
            villagerOutlines = newOutlines;

            for (int i = fromIndex; i < toIndex; i++)
                SpawnSingleVillagerView(i);

            BindVillagerViews();
            if (indicatorDirector != null)
                indicatorDirector.SetVillagerTransforms(villagerTransforms);
        }

        private void BindVillagerViews()
        {
            selectionSystem.SetVillagerTransforms(villagerTransforms);
            gestureSource.SetVillagerTransforms(villagerTransforms);
            outlineDriver.SetVillagerGroups(villagerOutlines);
            pathRenderer.SetTickProvider(tickProvider);
            pendingOrderView.SetVillagerTransforms(villagerTransforms);
            hitFlashRouter.SetVillagerTransforms(villagerTransforms);
        }

        private void SpawnSingleVillagerView(int index)
        {
            GameObject villagerGO = Instantiate(villagerPrefab, villagerParent);
            villagerGO.name = "V_" + index + "_P" + state.villagers[index].ownerID +
                "_" + state.villagers[index].suit + "_" + state.villagers[index].state;

            villagerTransforms[index] = villagerGO.transform;

            NodeWar.View.VillagerView view = villagerGO.GetComponent<NodeWar.View.VillagerView>();
            if (view != null)
            {
                view.Initialize(state, index);
                view.SetTickProvider(tickProvider);
                view.SetVillagerPositioners(villagerPositioners);
                view.SetPathCurveSettings(pathCurveSettings);
                view.SetBreachCueSettings(breachCues);

                NodeWar.View.VillagerFlash flash = villagerGO.AddComponent<NodeWar.View.VillagerFlash>();
                flash.Initialize(view, gestureSource.Thresholds.flashDuration);
            }

            // Added at runtime, like the touch target below, so the villager
            // prefab needs no edit. The component collects its own silhouette
            // from the children on enable -- MeshRenderer and SpriteRenderer
            // only, so the health ring's CanvasRenderer stays out of it.
            villagerOutlines[index] = villagerGO.AddComponent<OutlineGroup>();

            // Constant-size tap target, so a villager stays hittable at the far
            // end of the dolly range where its sprite is only a few pixels.
            NodeWar.View.VillagerTouchTarget touchTarget =
                villagerGO.AddComponent<NodeWar.View.VillagerTouchTarget>();
            touchTarget.Initialize(Camera.main, gestureSource.Thresholds);

            VillagerHealthBar healthBar = villagerGO.GetComponentInChildren<VillagerHealthBar>();
            if (healthBar != null)
                healthBar.Initialize(state, index, view);
        }
    }
}
