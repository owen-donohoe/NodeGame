using NodeWar.Contracts;
using NodeWar.Backend;
using UnityEngine;
using UnityEngine.UIElements;

namespace NodeWar.Lobby
{
    /// <summary>
    /// The battle sheet: pick a mode, then start, host or join.
    ///
    /// Looks like the prototype's "Find a match" sheet. Behaviour is the same as
    /// before the reskin: local modes (Bot, Testing) are handed to LobbyManager
    /// so there is one definition of starting a local match, and networked play
    /// goes through MatchLauncher, which owns the handshake.
    ///
    /// Local network play is kept, against the prototype, which is relay-only.
    /// NetworkManager has a working DirectUDP transport and the shipped
    /// NetworkingModal already offers it; what does not exist is LAN
    /// *discovery*. Removing a working feature is not a reskin.
    /// </summary>
    public class PlayPopup
    {
        private enum View
        {
            Find,
            Join,
            Status,
            Ranked
        }

        public VisualElement Root { get; private set; }

        private readonly MatchLauncher launcher;
        private readonly LobbyManager lobbyManager;
        private readonly LobbyToast toast;
        private readonly LobbySheet sheet;
        private readonly LoadoutCatalog catalog;

        private readonly VisualElement findView;
        private readonly VisualElement joinView;
        private readonly VisualElement statusView;
        private readonly VisualElement rankedView;

        // The swap point: replace this initializer with any other
        // IRankedQueueView to restyle the ranked queue screen. It must also
        // be a VisualElement to mount below, but RankedQueuePresenter and
        // IRankedQueueService never need to know that.
        private readonly IRankedQueueView rankedQueueView = new RankedQueueViewElement();
        private RankedQueuePresenter rankedPresenter;

        private readonly Button modeOnline;
        private readonly Button modeBot;
        private readonly Button modeTesting;
        private readonly Button modeLocked;
        private readonly VisualElement transportRow;
        private readonly Button relayTabButton;
        private readonly Button lanTabButton;
        private readonly Label note;
        private readonly VisualElement loadoutLine;
        private readonly Label loadoutNodes;
        private readonly Label loadoutSuits;
        private readonly VisualElement hostWrap;
        private readonly VisualElement joinOpenWrap;
        private readonly VisualElement startWrap;
        private readonly Button startButton;

        private readonly Label joinTitle;
        private readonly Label joinHint;
        private readonly TextField codeField;

        private readonly Label statusLabel;
        private readonly VisualElement codeDisplay;
        private readonly Label codeValue;
        private readonly Label recoveryLabel;
        private readonly VisualElement copyWrap;
        private readonly VisualElement retryWrap;
        private readonly Button cancelButton;

        private GameMode mode = GameMode.OneVsOne;
        private bool useLan;
        public event System.Action<GameMode> ModeChanged;
        public event System.Action BotRequested;
        public event System.Action<string> PrivateJoinRequested;
        private bool internalEntry;

        public PlayPopup(VisualTreeAsset layout, LobbyManager lobbyManager, LobbyToast toast, LobbySheet sheet,
                         LoadoutCatalog catalog)
        {
            this.catalog = catalog != null ? catalog : new LoadoutCatalog(null, null);
            this.lobbyManager = lobbyManager;
            this.toast = toast;
            this.sheet = sheet;

            Root = new VisualElement();
            Root.name = "play-popup";
            Root.pickingMode = PickingMode.Ignore;
            if (layout != null) layout.CloneTree(Root);

            findView = Root.Q<VisualElement>("play-find");
            joinView = Root.Q<VisualElement>("play-join");
            statusView = Root.Q<VisualElement>("play-status");
            rankedView = Root.Q<VisualElement>("play-ranked");
            if (rankedView != null && rankedQueueView is VisualElement rankedQueueVisual)
                rankedView.Add(rankedQueueVisual);
            rankedQueueView.CancelRequested += OnRankedBack;

            modeOnline = Root.Q<Button>("play-mode-1v1");
            modeBot = Root.Q<Button>("play-mode-bot");
            modeTesting = Root.Q<Button>("play-mode-testing");
            // Testing is reached through the development-only burger destination.
            modeTesting?.RemoveFromHierarchy();
            if (modeOnline != null) modeOnline.style.display = DisplayStyle.None;
            if (modeBot != null) modeBot.style.display = DisplayStyle.None;
            if (modeLocked != null) modeLocked.style.display = DisplayStyle.None;
            modeLocked = Root.Q<Button>("play-mode-locked");
            transportRow = Root.Q<VisualElement>("play-transport");
            relayTabButton = Root.Q<Button>("play-transport-relay");
            lanTabButton = Root.Q<Button>("play-transport-lan");
            note = Root.Q<Label>("play-note");
            loadoutLine = Root.Q<VisualElement>("play-loadout");
            loadoutNodes = Root.Q<Label>("play-loadout-nodes");
            loadoutSuits = Root.Q<Label>("play-loadout-suits");
            hostWrap = Root.Q<VisualElement>("play-host-wrap");
            joinOpenWrap = Root.Q<VisualElement>("play-join-wrap");
            startWrap = Root.Q<VisualElement>("play-start-wrap");
            startButton = Root.Q<Button>("play-start");

            joinTitle = Root.Q<Label>("play-join-title");
            joinHint = Root.Q<Label>("play-join-hint");
            codeField = Root.Q<TextField>("play-code");

            statusLabel = Root.Q<Label>("play-status-text");
            codeDisplay = Root.Q<VisualElement>("play-code-display");
            codeValue = Root.Q<Label>("play-code-value");
            recoveryLabel = Root.Q<Label>("play-failure-recovery");
            copyWrap = Root.Q<VisualElement>("play-copy-wrap");
            retryWrap = Root.Q<VisualElement>("play-retry-wrap");
            cancelButton = Root.Q<Button>("play-cancel");

            Wire();

            launcher = new MatchLauncher(this.catalog);
            launcher.Changed += RefreshStatus;

            // Whatever closes the sheet - scrim, handle or Cancel - a connection
            // attempt must not outlive it, or the next attempt binds a second
            // NetworkManager while the first keeps receiving.
            if (sheet != null)
                sheet.Closed += content =>
                {
                    if (content != Root) return;
                    launcher.Cancel();
                    if (rankedPresenter != null && rankedPresenter.IsActive)
                        _ = rankedPresenter.RequestCancelAsync();
                };
        }

        private void Wire()
        {
            Bind(modeOnline, () => SetMode(GameMode.OneVsOne));
            Bind(modeBot, () => SetMode(GameMode.Bot));
            Bind(modeTesting, () => SetMode(GameMode.Testing));

            // GameMode.Locked is the ranked slot: LobbyManager still short-
            // circuits LaunchMatch for it (no local board to start), so
            // selecting it here routes play-start to the ranked queue instead.
            Bind(modeLocked, () => SetMode(GameMode.Locked));

            Bind(relayTabButton, () => SetTransport(false));
            Bind(lanTabButton, () => SetTransport(true));

            Bind(Root.Q<Button>("play-host"), OnHost);
            Bind(Root.Q<Button>("play-join-open"), () => ShowView(View.Join));
            Bind(startButton, OnStart);

            Bind(Root.Q<Button>("play-join-go"), OnJoin);
            Bind(Root.Q<Button>("play-join-back"), () => ShowView(View.Find));

            Bind(Root.Q<Button>("play-copy"), OnCopy);
            Bind(Root.Q<Button>("play-retry"), OnRetry);
            Bind(cancelButton, OnCancel);
        }

        private static void Bind(Button button, System.Action action)
        {
            if (button != null) button.clicked += action;
        }

        private void Say(string message)
        {
            if (toast != null) toast.Show(message);
        }

        // ===== VISIBILITY =====

        public void Show()
        {
            // Ranked is the default play (D14). Private modes stay one tap away
            // until the Social tab takes them over.
            Show(GameMode.Locked);
        }

        public void Show(GameMode selectedMode)
        {
            internalEntry = false;
#if !UNITY_EDITOR && !DEVELOPMENT_BUILD
            if (selectedMode == GameMode.Testing) selectedMode = GameMode.Locked;
#endif
            mode = selectedMode;

            SetTransport(useLan);
            SetMode(mode);
            ShowView(View.Find);

            if (sheet != null) sheet.Open(Root);
        }

        public void OpenRankedFlow()
        {
            Show(GameMode.Locked);
            internalEntry = true;
            StartRankedQueue();
        }

        public void OpenJoinCode(bool lan)
        {
            Show(GameMode.OneVsOne);
            internalEntry = true;
            SetTransport(lan);
            SetVisible(transportRow, false);
        }

        public void Hide()
        {
            // The sheet's Closed event cancels any connection attempt.
            if (sheet != null && sheet.IsShowing(Root)) sheet.Close();
        }

        public bool IsOpen
        {
            get { return sheet != null && sheet.IsShowing(Root); }
        }

        private View currentView = View.Find;

        private void ShowView(View view)
        {
            currentView = view;
            SetVisible(findView, view == View.Find);
            SetVisible(joinView, view == View.Join);
            SetVisible(statusView, view == View.Status);
            SetVisible(rankedView, view == View.Ranked);
        }

        private static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null) element.EnableInClassList("lb-view--hidden", !visible);
        }

        // ===== MODES =====

        private void SetMode(GameMode value)
        {
            mode = value;

            SetOn(modeOnline, mode == GameMode.OneVsOne);
            SetOn(modeBot, mode == GameMode.Bot);
            SetOn(modeTesting, mode == GameMode.Testing);
            SetOn(modeLocked, mode == GameMode.Locked);

            bool online = mode == GameMode.OneVsOne;
            SetVisible(transportRow, online);
            SetVisible(hostWrap, online);
            SetVisible(joinOpenWrap, online);
            SetVisible(startWrap, !online);

            if (startButton != null)
            {
                startButton.text = mode == GameMode.Testing ? "Start testing board"
                    : mode == GameMode.Locked ? "Find ranked match"
                    : "Play a Bot";
            }

            RefreshNote();
            ModeChanged?.Invoke(mode);
        }

        private static void SetOn(Button button, bool on)
        {
            if (button != null) button.EnableInClassList("lb-seg__btn--on", on);
        }

        /// <summary>
        /// The loadout counts and the note under the mode row. Testing has no
        /// draft, so it shows no loadout. A side that is short - a slot empty
        /// although the player owns enough to fill it - is orange, the same rule
        /// and colour as Home's loadout preview.
        /// </summary>
        private void RefreshNote()
        {
            bool testing = mode == GameMode.Testing;
            SetVisible(loadoutLine, !testing);

            if (!testing)
            {
                LoadoutEditor loadout = catalog.CurrentLoadout();

                SetCount(loadoutNodes, loadout.FilledDistrictCount, loadout.DistrictSlotCount, "districts",
                         !loadout.DistrictSlotsFull);
                SetCount(loadoutSuits, loadout.FilledSuitCount, loadout.SuitSlotCount, "suits",
                         !loadout.SuitSlotsFull);
            }

            string text = testing
                ? "Development shortcut: hardcoded board, no draft."
                : (mode == GameMode.OneVsOne && useLan ? "Same Wi-Fi. Join with the host's IP address." : "");

            if (note != null)
            {
                note.text = text;
                SetVisible(note, text.Length > 0);
            }
        }

        private static void SetCount(Label label, int filled, int slots, string noun, bool isShort)
        {
            if (label == null) return;

            label.text = filled + "/" + slots + " " + noun;
            label.EnableInClassList("lb-loadout-line__part--short", isShort);
        }

        private void OnStart()
        {
            if (mode == GameMode.Locked) StartRankedQueue();
            else if (mode == GameMode.Bot) BotRequested?.Invoke();
            else LaunchLocal(mode);
        }

        private void StartRankedQueue()
        {
            _ = StartRankedQueueAsync();
        }

        private async System.Threading.Tasks.Task StartRankedQueueAsync()
        {

            ShowView(View.Ranked);
            rankedQueueView.ShowSearching(0);

            // An unsent ranked log settles its match before preflight asks about
            // it; otherwise the winner of that match would be offered a forfeit.
            await PendingRankedReports.RetryAsync();
            if (!IsOpen || currentView != View.Ranked) return;
            if (!await launcher.PrepareAsync(true))
            {
                Say(launcher.FailureMessage);
                RefreshNote();
                ShowView(View.Find);
                return;
            }
            if (!IsOpen) return;
            if (currentView != View.Ranked) return;

            DisposeRankedPresenter();

            // The rendezvous drives this popup's own launcher, which Update()
            // already pumps; its Succeed() loads Gameplay once both peers agree.
            rankedPresenter = new RankedQueuePresenter(BackendServices.RankedQueue, rankedQueueView,
                BackendServices.RankedMatch, BackendServices.PlayerState,
                () => new MatchLauncherConnection(launcher));
            rankedPresenter.BotMatchAccepted += OnRankedBotAccepted;

            // Not awaited: the attempt can pause on a forfeit prompt indefinitely.
            _ = rankedPresenter.StartAsync(NowSeconds());
        }

        /// <summary>Bot offer accepted: the ticket is already cancelled. Unranked by construction.</summary>
        private void OnRankedBotAccepted()
        {
            BotRequested?.Invoke();
        }

        /// <summary>The view's Cancel/Back. While an attempt runs the presenter handles it.</summary>
        private void OnRankedBack()
        {
            if (rankedPresenter != null && rankedPresenter.IsActive) return;
            if (internalEntry) Hide();
            else ShowView(View.Find);
        }

        private void DisposeRankedPresenter()
        {
            if (rankedPresenter == null) return;
            rankedPresenter.BotMatchAccepted -= OnRankedBotAccepted;
            rankedPresenter.Dispose();
            rankedPresenter = null;
        }

        private static double NowSeconds()
        {
            return Time.realtimeSinceStartupAsDouble;
        }

        private async void LaunchLocal(GameMode value)
        {
            if (lobbyManager == null)
            {
                Debug.LogError("[PlayPopup] No LobbyManager, cannot start a local match.");
                Say("Cannot start a match: no LobbyManager in the scene");
                return;
            }

            if (!await launcher.LaunchLocalAsync(value == GameMode.Bot))
            {
                Say(launcher.FailureMessage);
                RefreshNote();
            }
        }

        private void SetTransport(bool lan)
        {
            useLan = lan;

            SetOn(relayTabButton, !lan);
            SetOn(lanTabButton, lan);

            if (joinTitle != null) joinTitle.text = lan ? "Enter the address" : "Enter the code";
            if (joinHint != null)
                joinHint.text = lan ? "The host's local IP address" : "The join code from your opponent";

            Button joinOpen = Root.Q<Button>("play-join-open");
            if (joinOpen != null) joinOpen.text = lan ? "Join by IP" : "Join with a code";

            RefreshNote();
        }

        // ===== CONNECT =====

        private void OnHost()
        {
            if (useLan) launcher.HostLan(); else launcher.HostRelay();
            ShowView(View.Status);
            RefreshStatus();
        }

        private void OnJoin()
        {
            string entered = codeField != null ? codeField.value : "";

            if (!useLan && PrivateJoinRequested != null)
            {
                Hide(); PrivateJoinRequested.Invoke(entered); return;
            }
            if (useLan) launcher.JoinLan(entered); else launcher.JoinRelay(entered);
            ShowView(View.Status);
            RefreshStatus();
        }

        private void OnCopy()
        {
            if (string.IsNullOrEmpty(launcher.JoinCode)) return;

            GUIUtility.systemCopyBuffer = launcher.JoinCode;
            Say("Code copied");
        }

        private void OnRetry()
        {
            launcher.Cancel();
            ShowView(View.Find);
        }

        private void OnCancel()
        {
            launcher.Cancel();
            ShowView(View.Find);
        }

        // ===== STATUS =====

        public void Update()
        {
            if (!IsOpen) return;
            launcher.Update();
            rankedPresenter?.Tick(NowSeconds());
        }

        private void RefreshStatus()
        {
            bool failed = launcher.CurrentPhase == MatchLauncher.Phase.Failed;

            if (statusLabel != null)
                statusLabel.text = failed ? launcher.FailureMessage : DescribePhase();

            // The code panel only appears once there is a real code to read out.
            bool showCode =
                !failed &&
                launcher.CurrentPhase == MatchLauncher.Phase.WaitingForOpponent &&
                !string.IsNullOrEmpty(launcher.JoinCode);

            SetVisible(codeDisplay, showCode);
            SetVisible(copyWrap, showCode);
            if (codeValue != null && showCode) codeValue.text = launcher.JoinCode;

            if (recoveryLabel != null)
            {
                SetVisible(recoveryLabel, failed);
                recoveryLabel.text = failed ? launcher.FailureRecovery : "";
            }

            // Retry is only an answer to a failure. Offering it mid-connection
            // would just be a second way to cancel.
            SetVisible(retryWrap, failed);

            if (cancelButton != null)
                cancelButton.text = failed ? "Back" : "Cancel";
        }

        private string DescribePhase()
        {
            switch (launcher.CurrentPhase)
            {
                case MatchLauncher.Phase.CreatingRoom:
                    return launcher.JoinCode == null ? "Creating room..." : "Joining room...";
                case MatchLauncher.Phase.WaitingForOpponent:
                    return "Waiting for an opponent";
                case MatchLauncher.Phase.Connecting:
                    return "Connecting...";
                case MatchLauncher.Phase.Connected:
                    return "Connected. Starting match...";
                default:
                    return "";
            }
        }

        public void Dispose()
        {
            launcher.Changed -= RefreshStatus;
            rankedQueueView.CancelRequested -= OnRankedBack;
            DisposeRankedPresenter();
            launcher.Dispose();
        }
    }
}
