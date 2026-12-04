using System;
using System.Collections.Generic;
using NodeWar.Backend;
using UnityEngine;
using UnityEngine.UIElements;
using NodeWar.UI;
using NodeWar.Settings;
namespace NodeWar.Lobby
{
    public sealed class SettingsPage
    {

        private sealed class ContentPage : LobbyPushPage
        {
            public ScrollView Scroll { get; }
            public ContentPage(string title, VisualTreeAsset layout)
                : base("settings-" + title, layout, "Settings layout missing", expands: true)
            {
                UiRequired.Q<Label>(Root, UiRequiredNames.Settings.Title, nameof(SettingsPage)).text = title;
                Scroll = UiRequired.Q<ScrollView>(Root, UiRequiredNames.Settings.Scroll, nameof(SettingsPage));
                Scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;
            }
        }
        private readonly MkPanel panel;
        private readonly ScrollView home;
        private readonly SettingsSection homeAccount;
        private readonly Dictionary<string, ContentPage> pages = new Dictionary<string, ContentPage>();
        private readonly Dictionary<string, VisualElement> triggers = new Dictionary<string, VisualElement>();
        private readonly VisualTreeAsset layout;
        private readonly AccountFlow accountFlow;
        private readonly LobbySheet sheet;
        private readonly LobbyOverlayRouter router;
        private readonly LobbyToast toast;
        private readonly SupportLinks links;
        private readonly bool mobile;
        private readonly Func<PlayerProfile> profileSource;

        private IAccountService account;

        private GameSettingsData current;

        private bool dirty;

        private int accountVisit;

        private VisualElement homeFooter;

        public VisualElement Root { get; }

        public bool IsOpen => panel.IsOpen;

        public GameSettingsData Settings => current;

        public event Action<GameSettingsData> Changed;

        public event Action Opened;

        internal SettingsPage(VisualTreeAsset layout, AccountFlow accountFlow, LobbySheet sheet,
            LobbyOverlayRouter router, LobbyToast toast, SupportLinks links, Func<PlayerProfile> profileSource)
        {
            this.profileSource = profileSource ?? throw new ArgumentNullException(nameof(profileSource));
            this.layout = layout;
            this.accountFlow = accountFlow ?? throw new ArgumentNullException(nameof(accountFlow));
            this.sheet = sheet ?? throw new ArgumentNullException(nameof(sheet));
            this.router = router ?? throw new ArgumentNullException(nameof(router));
            this.toast = toast;
            this.links = links ?? new SupportLinks();
#if UNITY_ANDROID || UNITY_IOS
            mobile = true;
#endif
            current = ReadSettings();
            Root = new VisualElement
            {
                name = "settings-host",
                pickingMode = PickingMode.Ignore
            };
            Root.AddToClassList("st-settings-host");
            if (layout != null)
            {
                var styles = layout.CloneTree();
                for (int i = 0; i < styles.styleSheets.count; i++) Root.styleSheets.Add(styles.styleSheets[i]);
            }
            panel = new MkPanel
            {
                name = "settings-panel"
            };
            panel.AddToClassList("st-home");
            panel.Title.text = "Settings";
            panel.BindRouter(router, "settings");
            Root.Add(panel);
            home = new ScrollView();
            home.AddToClassList("st-home-scroll");
            home.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;
            panel.Body.Add(home);
            homeAccount = new SettingsSection("Account");
            home.Add(homeAccount);
            AddHomeCard("Controls", LobbyIconKind.Controller);
            AddHomeCard("General", LobbyIconKind.Gear);
            AddHomeCard("Support", LobbyIconKind.Support);
            panel.Opened += () => Opened?.Invoke();
            panel.Closed += () =>
            {
                while (router.Stack.Top != null && (router.Stack.Top.ID.StartsWith("settings-") || router.Stack.Top.ID == "sheet"))
                    router.Close(router.Stack.Top.ID);
                UnsubscribeAccount();
                Commit();
            };
            RenderAccount();
        }

        private GameSettingsData ReadSettings()
        {
            PlayerProfile profile = profileSource();
            return GameSettingsData.Normalized(profile != null ? profile.Settings : GameSettingsData.CreateDefault());
        }

        private void AddHomeCard(string title, LobbyIconKind icon)
        {
            NavCard card = null;
            card = new NavCard(title, () => Push(title, card), icon);
            home.Add(card);
        }

        public void Open()
        {
            if (IsOpen || !router.Allows("settings")) return;
            current = ReadSettings();
            dirty = false;
            account = BackendServices.Account;
            account.Changed += OnAccountChanged;
            accountFlow.Changed += RenderAccount;
            RenderAccount();
            panel.Open();
            Changed?.Invoke(current);
            _ = accountFlow.EnsureAsync();
        }

        public void Update()
        {
            foreach (var page in pages.Values) if (page.IsOpen) page.Update();
        }

        public void Flush()
        {
            UnsubscribeAccount();
            Commit();
        }

        private void UnsubscribeAccount()
        {
            accountVisit++;
            accountFlow.CloseDialog();
            if (account != null) account.Changed -= OnAccountChanged;
            accountFlow.Changed -= RenderAccount;
            account = null;
        }

        private void OnAccountChanged(AccountInfo info)
        {
            accountVisit++;
            RenderAccount();
        }

        private void Edit(Func<GameSettingsData, GameSettingsData> edit, bool commit = true)
        {
            current = GameSettingsData.Normalized(edit(current));
            dirty = true;
            Changed?.Invoke(current);
            if (commit) Commit();
        }

        private delegate void SettingsEdit(ref GameSettingsData settings);

        private void Set(SettingsEdit edit, bool commit = true)
        {
            var settings = current;
            edit(ref settings);
            Edit(_ => settings, commit);
        }

        private void Commit()
        {
            if (!dirty) return;
            dirty = false;
            profileSource()?.SetSettings(current);
        }

        private void Confirm(string title, string message, Action action, bool typed = false)
        {
            int visit = accountVisit;
            _ = accountFlow.ConfirmActionAsync(title, message, action, () => IsOpen && accountVisit == visit, typed);
        }

        private void Push(string title, VisualElement trigger)
        {
            if (layout == null)
            {
                toast.Show("Settings layout missing");
                return;
            }
            if (!pages.TryGetValue(title, out var page))
            {
                page = new ContentPage(title, layout);
                pages.Add(title, page);
                Root.Add(page.Root);
                page.Opened += () =>
                {
                    page.Root.BringToFront();
                    router.Open(new LobbyOverlay("settings-" + title, OverlayKind.Fullscreen, true, true), page.Close);
                };
                page.Closed += () =>
                {
                    router.Closed("settings-" + title);
                    Commit();
                    if (triggers.TryGetValue(title, out var source)) source.Focus();
                };
            }
            if (page.IsOpen) return;
            triggers[title] = trigger;
            BuildPage(title, page.Scroll);
            page.Scroll.scrollOffset = Vector2.zero;
            page.OpenFrom(trigger);
            page.Root.Q<Button>("push-back")?.Focus();
        }

        private void Navigate(VisualElement body, string label)
        {
            NavRow row = null;
            row = new NavRow(label, () => Push(label, row));
            body.Add(row);
        }

        private void BuildPage(string title, VisualElement body)
        {
            body.Clear();
            switch (title)
            {
                case "Controls":
                    body.Add(new ControlsPanel(() => current, edit => Edit(edit),
                        seconds => Edit(s => ControlsViewModel.SetHoldTime(s, seconds), false), sheet,
                        action => Confirm("Reset controls", "Restore all control settings and gesture bindings?", action), mobile,
                        edit => Edit(edit, false)));
                    break;
                case "General":
                    BuildGeneral(body);
                    break;
                case "Account":
                    BuildAccountPage(body);
                    break;
                case "Account details":
                    var details = Section(body, "Account details");
                    details.Add(Text(BackendServices.Account.Current.DisplayName ?? "Guest"));
                    details.Add(Text(BackendServices.Account.Current.PlayerId ?? "Not signed in"));
                    break;
                case "Support":
                    BuildSupport(body);
                    break;
                case "Purchases & refunds":
                    var purchases = Section(body, "Purchases");
                    purchases.Add(new NavRow("Restore purchases", ComingSoon));
                    Navigate(purchases, "Purchase history");
                    var refunds = Section(body, "How refunds work");
                    refunds.Add(Text("Apple App Store\nFor store purchases, use Apple’s refund request process."));
                    refunds.Add(Text("Google Play\nFor store purchases, use Google Play’s refund request process."));
                    refunds.Add(Text("Placeholder copy: production will link each store’s current refund instructions."));
                    break;
                case "Data & privacy choices":
                    var choices = Section(body, "Your choices");
                    choices.Add(new SwitchRow("Analytics consent", current.analyticsConsent,
                        value => Set((ref GameSettingsData s) => s.analyticsConsent = value), "Share usage data to help improve Node War."));
                    choices.Add(new SwitchRow("Personalised offers", current.personalisedOffers,
                        value => Set((ref GameSettingsData s) => s.personalisedOffers = value)));
                    var data = Section(body, "Your data");
                    data.Add(new NavRow("Download my data", ComingSoon));
                    data.Add(new DangerRow("Delete account", () => Confirm("Delete account",
                        "Permanently removes progress and account links. Type DELETE to confirm. Account deletion is coming soon.", ComingSoon, true),
                        "Permanently removes progress and account links."));
                    break;
                case "Purchase history":
                    Section(body, "Purchase history").Add(Text("Purchase history is coming soon."));
                    break;
                case "Licences & credits":
                    Section(body, "Made with care").Add(Text("Node War\nLilita One and Fredoka (SIL Open Font License). Phosphor icons (MIT)."));
                    break;
            }
            LobbyScrollbars.Hide(body);
        }

        private void RenderAccount()
        {
            homeAccount.Clear();
            BuildAccountBlock(homeAccount, true);
            homeFooter?.RemoveFromHierarchy();
            homeFooter = Footer();
            home.Add(homeFooter);
            if (pages.TryGetValue("Account", out var page) && page.IsOpen)
            {
                var offset = page.Scroll.scrollOffset;
                page.Scroll.Clear();
                BuildAccountPage(page.Scroll);
                page.Scroll.scrollOffset = offset;
            }
        }

        private void BuildAccountBlock(VisualElement body, bool onHome)
        {
            var info = BackendServices.Account.Current;
            bool linked = info.Status == AccountStatus.Linked;
            NavRow identity = null;
            identity = new NavRow(linked ? info.DisplayName ?? "Linked account" : "Guest",
                onHome ? () => Push("Account", identity) : (Action)null,
                icon: LobbyIconKind.User, disclosure: onHome);
            identity.AddToClassList("st-account__identity");
            identity.Q<LobbyIcon>().AddToClassList("st-account__avatar");
            body.Add(identity);
            body.Add(Text(info.PlayerId ?? "Not signed in"));
            if (linked)
            {
                body.Add(Text("Linked account"));
                if (onHome)
                {
                    NavRow manage = null;
                    manage = new NavRow("Manage account", () => Push("Account", manage));
                    body.Add(manage);
                }
                var linkedMessage = Text(accountFlow.Busy ? accountFlow.BusyText : accountFlow.Message);
                linkedMessage.EnableInClassList("st-hidden", string.IsNullOrEmpty(linkedMessage.text));
                body.Add(linkedMessage);
                return;
            }
            body.Add(Text("Connect an account to keep your progress."));
            var providers = new VisualElement();
            providers.AddToClassList("st-account__providers");
            string[] names = { "Google", "Apple", "Facebook", "Email" };
            LobbyIconKind[] icons = { LobbyIconKind.Google, LobbyIconKind.Apple, LobbyIconKind.Facebook, LobbyIconKind.Envelope };
            for (int i = 0; i < names.Length; i++)
            {
                var button = new NavRow(names[i], LinkAccount, icon: icons[i]);
                button.SetEnabled(!accountFlow.Busy);
                providers.Add(button);
            }
            var signIn = new NavRow("Already have an account? Sign in", () =>
            {
                int visit = accountVisit;
                _ = accountFlow.SignInAsync(() => IsOpen && accountVisit == visit);
            });
            signIn.SetEnabled(!accountFlow.Busy);
            providers.Add(signIn);
            body.Add(providers);
            var message = Text(accountFlow.Busy ? accountFlow.BusyText : accountFlow.Message);
            message.EnableInClassList("st-hidden", string.IsNullOrEmpty(message.text));
            body.Add(message);
        }

        private void LinkAccount()
        {
            int visit = accountVisit;
            _ = accountFlow.LinkAsync(() => IsOpen && accountVisit == visit);
        }

        private void BuildAccountPage(VisualElement body)
        {
            body.Add(Text("Keep your progress connected."));
            var status = Section(body, "Account");
            BuildAccountBlock(status, false);
            Navigate(status, "Account details");
            if (BackendServices.Account.Current.Status == AccountStatus.Linked)
            {
                var session = Section(body, "Session");
                session.Add(new DangerRow("Sign out", () => Confirm("Sign out",
                    "Continue on this device as a guest. Your settings stay on this device.", () =>
                    {
                        _ = accountFlow.SignOutAsync();
                    }),
                    "Continue on this device as a guest."));
            }
        }

        private void BuildGeneral(VisualElement body)
        {
            var notifications = Section(body, "Notifications");
            var types = new ChecklistAccordion("Notification types",
                new[] { "Match found", "Friend requests", "Friend online", "Guild messages", "Replays shared with you", "Shop & offers" },
                new[] { "Matches", "Friends", "Online friends", "Guild", "Replays", "Offers" }, current.notificationTypes,
                mask => Set((ref GameSettingsData s) => s.notificationTypes = mask), current.notificationsEnabled, "Needs Allow notifications");
            notifications.Add(new SwitchRow("Allow notifications", current.notificationsEnabled, value =>
            {
                Set((ref GameSettingsData s) => s.notificationsEnabled = value);
                types.SetAvailable(value);
            }));
            notifications.Add(types);
            var audio = Section(body, "Audio");
            audio.Add(new SliderRow("Master", 0, 100, 1, current.masterVolume * 100, "%", value => Set((ref GameSettingsData s) => s.masterVolume = value / 100, commit: false)));
            audio.Add(new SliderRow("Music", 0, 100, 1, current.musicVolume * 100, "%", value => Set((ref GameSettingsData s) => s.musicVolume = value / 100, commit: false)));
            audio.Add(new SliderRow("Effects", 0, 100, 1, current.effectsVolume * 100, "%", value => Set((ref GameSettingsData s) => s.effectsVolume = value / 100, commit: false)));
            var access = Section(body, "Accessibility");
            access.Add(new SwitchRow("Colourblind marks", current.colourblindMarks, value => Set((ref GameSettingsData s) => s.colourblindMarks = value)));
            access.Add(new SwitchRow("Reduced motion", current.reducedMotion, value => Set((ref GameSettingsData s) => s.reducedMotion = value)));
            access.Add(new SegmentedRow("Interface size", new[] { "Small", "Default", "Large" }, current.interfaceSize,
                value => Set((ref GameSettingsData s) => s.interfaceSize = value)));
            var gameplay = Section(body, "Gameplay");
            gameplay.Add(new SwitchRow("Show opponent routes", current.opponentRoutes, value => Set((ref GameSettingsData s) => s.opponentRoutes = value)));
            gameplay.Add(new SwitchRow("Show opponent emotes", current.opponentEmotes, value => Set((ref GameSettingsData s) => s.opponentEmotes = value)));
            var display = Section(body, "Display & device");
            void Display()
            {
                display.Clear();
                bool forced = current.batterySaver;
                string note = forced ? "Battery saver is on" : "";
                display.Add(new SegmentedRow("Graphics", new[] { "Low", "High" }, GameSettingsData.EffectiveGraphicsQuality(current),
                    value => Set((ref GameSettingsData s) => s.graphicsQuality = value), !forced, note));
                var cap = new PickerRow("Frame rate cap", new[] { "30", "60", "120", "Uncapped" }, GameSettingsData.EffectiveFrameCap(current),
                    value => Set((ref GameSettingsData s) => s.frameCap = value), sheet);
                cap.SetAvailable(!forced, note);
                display.Add(cap);
                if (mobile)
                {
                    display.Add(new SwitchRow("Haptics", current.haptics, value => Set((ref GameSettingsData s) => s.haptics = value)));
                    display.Add(new SwitchRow("Battery saver", current.batterySaver, value =>
                    {
                        Set((ref GameSettingsData s) => s.batterySaver = value);
                        Display();
                    }, "Caps frame rate at 30 and uses Low graphics"));
                }
            }
            Display();
        }

        private void BuildSupport(VisualElement body)
        {
            var help = Section(body, "Here to help");
            External(help, "Help & FAQ", links.help);
            External(help, "Contact support", links.contact);
            External(help, "Report a bug", links.reportBug);
            Navigate(help, "Purchases & refunds");
            var policies = Section(body, "Policies & community");
            External(policies, "Privacy policy", links.privacyPolicy);
            External(policies, "Terms of service", links.terms);
            Navigate(policies, "Data & privacy choices");
            Navigate(policies, "Licences & credits");
            External(policies, "Community guidelines", links.communityGuidelines);
            body.Add(Footer());
        }

        private void External(VisualElement body, string label, string url)
        {
            body.Add(new NavRow(label, () =>
            {
                if (string.IsNullOrWhiteSpace(url)) ComingSoon();
                else Application.OpenURL(url);
            }, external: true));
        }

        private void ComingSoon() => toast.Show("Coming soon");

        private VisualElement Footer()
        {
            var footer = new VisualElement();
            footer.AddToClassList("st-footer");
            footer.Add(new Label("Version " + Application.version));
            string id = BackendServices.Account.Current.PlayerId ?? "Not signed in";
            var row = new VisualElement();
            row.AddToClassList("st-footer__copy");
            row.Add(new Label(id));
            var copy = new PaperButton(() =>
            {
                GUIUtility.systemCopyBuffer = id;
                toast.Show("Player ID copied");
            });
            copy.tooltip = "Copy player ID";
            copy.AddToClassList("st-copy");
            copy.Add(new LobbyIcon(LobbyIconKind.Copy, LobbyIconContext.InlineText));
            row.Add(copy);
            footer.Add(row);
            return footer;
        }

        private static SettingsSection Section(VisualElement body, string title)
        {
            var section = new SettingsSection(title);
            body.Add(section);
            return section;
        }

        private static Label Text(string text)
        {
            var label = new Label(text)
            {
                enableRichText = false
            };
            label.AddToClassList("st-row__note");
            return label;
        }
    }
}
