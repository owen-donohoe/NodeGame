using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace NodeWar.Lobby
{
    /// <summary>
    /// A small vector glyph for the lobby, and for the in-match HUD's
    /// indicators and emotes, which have the same font problem.
    ///
    /// The prototype uses Unicode symbols and emoji, which the display font does not
    /// carry. Rather than add a second fallback font for seven glyphs, each is
    /// drawn once with Painter2D into a white VectorImage and shown as the
    /// element's background image. Colour is then
    /// -unity-background-image-tint-color, set in Lobby.uss - an ordinary style
    /// property, so a tab's icon colour transitions with the tab like any other.
    ///
    /// Size comes from USS width/height; the image scales to fit.
    ///
    /// TODO(art): these stand in for icon sprites that do not exist yet.
    /// </summary>
    [UxmlElement]
    public partial class LobbyIcon : VisualElement
    {
        // Design space. Every glyph is drawn inside a 24x24 box.
        private const float Box = 24f;

        private static readonly Dictionary<LobbyIconKind, VectorImage> cache =
            new Dictionary<LobbyIconKind, VectorImage>();
        private static readonly HashSet<LobbyIconKind> warnedKinds = new HashSet<LobbyIconKind>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static readonly HashSet<(LobbyIconKind, LobbyIconContext)> warnedUsages =
            new HashSet<(LobbyIconKind, LobbyIconContext)>();
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnEnterPlayMode()
        {
            cache.Clear();
            warnedKinds.Clear();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            warnedUsages.Clear();
#endif
        }

        private LobbyIconKind kind;
        private LobbyIconContext context;
        private bool keepOriginalColours;
        private Color? resourceTint;

        // Lobby-only authored icons. Match and market surfaces retain their theme
        // and procedural fallbacks; attaching is when the actual surface is known.
        private VectorImage LobbyImage()
        {
            if (context == LobbyIconContext.ShopCard) return null;
            bool lobby = false;
            for (VisualElement ancestor = parent; ancestor != null; ancestor = ancestor.parent)
            {
                if (ancestor.name == "page-shop") return null;
                if (ancestor.ClassListContains("lb-root")) lobby = true;
            }
            if (!lobby) return null;
            string icon = kind switch
            {
                LobbyIconKind.Controller => "game-controller",
                LobbyIconKind.Support => "lifebuoy",
                LobbyIconKind.External => "arrow-square-out",
                LobbyIconKind.Copy => "copy",
                LobbyIconKind.Google => "google-logo",
                LobbyIconKind.Apple => "apple-logo",
                LobbyIconKind.Facebook => "facebook-logo",
                LobbyIconKind.User => "user",
                LobbyIconKind.ChevronRight => "caret-right",
                LobbyIconKind.Burger => "list",
                LobbyIconKind.Bell => "bell",
                LobbyIconKind.Search => "magnifying-glass",
                LobbyIconKind.Funnel => "funnel",
                LobbyIconKind.Shop or LobbyIconKind.NavBarShop => "storefront",
                LobbyIconKind.Tools => "hammer",
                LobbyIconKind.NavBarHome or LobbyIconKind.District => "house",
                LobbyIconKind.Swords or LobbyIconKind.Suit => "sword",
                LobbyIconKind.Spectate or LobbyIconKind.Tv => "eye",
                LobbyIconKind.Guild => "crown-simple",
                LobbyIconKind.AddFriend or LobbyIconKind.Invite => "user-plus",
                LobbyIconKind.GoldLeaf => "coins",
                LobbyIconKind.Gear => "gear",
                LobbyIconKind.Refresh or LobbyIconKind.Swap or LobbyIconKind.Respawn => "arrows-clockwise",
                LobbyIconKind.Back => "caret-left",
                LobbyIconKind.Close => "x",
                LobbyIconKind.Lock => "lock",
                LobbyIconKind.Chat or LobbyIconKind.NavBarSocial => "chat-circle",
                LobbyIconKind.Laurel => "trophy",
                LobbyIconKind.Pointer => "play",
                LobbyIconKind.Food => "carrot",
                LobbyIconKind.Materials => "mountains",
                LobbyIconKind.Metal => "hammer",
                LobbyIconKind.Sleep => "moon",
                LobbyIconKind.CrateSmall or LobbyIconKind.CrateMedium or LobbyIconKind.DailyBox or LobbyIconKind.ShopBundle => "package",
                LobbyIconKind.Info => "info",
                LobbyIconKind.VictoryBox or LobbyIconKind.Envelope => "envelope",
                LobbyIconKind.Flag or LobbyIconKind.CosmeticPaperBanner => "flag",
                LobbyIconKind.Mouth or LobbyIconKind.Smile or LobbyIconKind.EmoteHappy => "smiley",
                LobbyIconKind.Spark or LobbyIconKind.MagicResource => "star",
                LobbyIconKind.Diamond or LobbyIconKind.Pip => "diamond",
                LobbyIconKind.Alert => "warning",
                LobbyIconKind.Hat or LobbyIconKind.CosmeticStrawHat => "baseball-cap",
                LobbyIconKind.CosmeticTinRoof => "house",
                LobbyIconKind.ProfileYouAreHere => "map-pin",
                LobbyIconKind.None => null,
                _ => "star"
            };
            return icon == null ? null : Resources.Load<VectorImage>("Lobby/Icons/Phosphor/" + icon + "-bold");
        }

        /// <summary>Live resource tint, respecting the theme's original-colour art.</summary>
        public void SetResourceTint(Color tint)
        {
            resourceTint = tint;
            style.unityBackgroundImageTintColor = keepOriginalColours ? Color.white : tint;
        }

        [UxmlAttribute]
        public LobbyIconKind Kind
        {
            get { return kind; }
            set
            {
                kind = value;
                RefreshArt();
            }
        }

        [UxmlAttribute]
        public LobbyIconContext Context
        {
            get { return context; }
            set { context = value; RefreshArt(); }
        }

        private void RefreshArt()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (panel != null) ValidateUsage();
#endif
            keepOriginalColours = false;
            VectorImage lobbyImage = LobbyImage();
            UIArtTheme theme = UIArt.Theme;
            if (lobbyImage != null)
            {
                style.backgroundImage = new StyleBackground(lobbyImage);
            }
            else if (theme != null && theme.TryIcon(kind, context, out UIArtTheme.IconEntry entry) && entry.sprite != null)
            {
                keepOriginalColours = entry.keepOriginalColours;
                style.backgroundImage = new StyleBackground(entry.sprite);
            }
            else
            {
                style.backgroundImage = new StyleBackground(ImageFor(kind));
            }
            style.unityBackgroundImageTintColor = keepOriginalColours ? new StyleColor(Color.white)
                : resourceTint.HasValue ? new StyleColor(resourceTint.Value) : new StyleColor(StyleKeyword.Null);
        }

        public LobbyIcon()
        {
            AddToClassList("lb-icon");
            pickingMode = PickingMode.Ignore;
            style.unityBackgroundScaleMode = ScaleMode.ScaleToFit;
            RegisterCallback<AttachToPanelEvent>(_ => RefreshArt());
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // UXML sets Kind and Context separately. Check only after both initial
            // attributes have been applied, avoiding warnings about temporary pairs.
            RegisterCallback<AttachToPanelEvent>(_ => ValidateUsage());
#endif
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void ValidateUsage()
        {
            // None is the intentional unset value of pooled/default-constructed icons.
            if (kind == LobbyIconKind.None || LobbyIconUsage.IsUsed(kind, context)) return;
            if (warnedUsages.Add((kind, context)))
                Debug.LogWarning("[LobbyIcon] Unlisted usage " + kind + " / " + context +
                    ". Update LobbyIconUsage or correct this icon's context.");
        }
#endif

        public LobbyIcon(LobbyIconKind kind, LobbyIconContext context = LobbyIconContext.Anywhere) : this()
        {
            this.context = context;
            Kind = kind;
        }

        private static VectorImage ImageFor(LobbyIconKind kind)
        {
            if (kind == LobbyIconKind.None) return null;

            VectorImage image;
            if (cache.TryGetValue(kind, out image) && image != null) return image;

            InkPen p = new InkPen(PaperMath.Seed(kind.ToString()));
            p.fillColor = Color.white;
            p.strokeColor = Color.white;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;

            // Two transparent corner dots pin the image bounds to the full
            // design box, so every glyph keeps the same scale and centre.
            p.fillColor = new Color(1f, 1f, 1f, 0f);
            p.BeginPath(); p.Arc(new Vector2(0.01f, 0.01f), 0.01f, 0f, 360f); p.Fill();
            p.BeginPath(); p.Arc(new Vector2(Box - 0.01f, Box - 0.01f), 0.01f, 0f, 360f); p.Fill();
            p.fillColor = Color.white;

            switch (kind)
            {
                case LobbyIconKind.NavBarShop: DrawMarket(p); break;
                case LobbyIconKind.CosmeticTinRoof:
                case LobbyIconKind.Shop: DrawShop(p); break;
                case LobbyIconKind.NavBarHome: DrawShop(p); break;
                case LobbyIconKind.DailyBox:
                case LobbyIconKind.MagicResource:
                case LobbyIconKind.IndicatorEffect:
                case LobbyIconKind.Spark: DrawSpark(p); break;
                case LobbyIconKind.Tools: DrawTools(p); break;
                case LobbyIconKind.NavBarSocial: DrawSocial(p); break;
                case LobbyIconKind.EmoteHappy:
                case LobbyIconKind.Smile: DrawSmile(p); break;
                case LobbyIconKind.Gear: DrawGear(p); break;
                case LobbyIconKind.VictoryBox:
                case LobbyIconKind.ShopBundle:
                case LobbyIconKind.Envelope: DrawEnvelope(p); break;
                case LobbyIconKind.Mouth: DrawMouth(p); break;
                case LobbyIconKind.Tv: DrawTv(p); break;
                case LobbyIconKind.Back: DrawBack(p); break;
                case LobbyIconKind.EmoteWhiteFlag:
                case LobbyIconKind.CosmeticPaperBanner:
                case LobbyIconKind.Flag: DrawFlag(p); break;
                case LobbyIconKind.CosmeticStrawHat:
                case LobbyIconKind.Hat: DrawHat(p); break;
                case LobbyIconKind.GoldLeaf:
                case LobbyIconKind.Diamond: DrawDiamond(p); break;
                case LobbyIconKind.District: DrawDistrict(p); break;
                case LobbyIconKind.Suit: DrawSuit(p); break;
                case LobbyIconKind.Lock: DrawLock(p); break;
                case LobbyIconKind.ProfileYouAreHere:
                case LobbyIconKind.Pip: Diamond(p, 12f, 12f, 10f); break;
                case LobbyIconKind.Close: DrawClose(p); break;
                case LobbyIconKind.IndicatorThreatToCore:
                case LobbyIconKind.IndicatorThreatToTerritory:
                case LobbyIconKind.Alert: DrawAlert(p); break;
                case LobbyIconKind.Swords: DrawSwords(p); break;
                case LobbyIconKind.IndicatorNodeUnderAttack:
                case LobbyIconKind.IndicatorNodeContested:
                case LobbyIconKind.Capture: DrawCapture(p); break;
                case LobbyIconKind.Sleep: DrawSleep(p); break;
                case LobbyIconKind.Respawn: DrawRespawn(p); break;
                case LobbyIconKind.Pointer: DrawPointer(p); break;
                case LobbyIconKind.Frown: DrawFrown(p); break;
                case LobbyIconKind.Angry: DrawAngry(p); break;
                case LobbyIconKind.Speaker: DrawSpeaker(p); break;
                case LobbyIconKind.Food: DrawFood(p); break;
                case LobbyIconKind.Materials: DrawMaterials(p); break;
                case LobbyIconKind.Metal: DrawMetal(p); break;
                case LobbyIconKind.Burger: DrawBurger(p); break;
                case LobbyIconKind.Bell: DrawBell(p); break;
                case LobbyIconKind.Funnel: DrawFunnel(p); break;
                case LobbyIconKind.Swap: DrawSwap(p); break;
                case LobbyIconKind.CrateSmall: DrawCrate(p, false); break;
                case LobbyIconKind.CrateMedium: DrawCrate(p, true); break;
                case LobbyIconKind.Info: DrawInfo(p); break;
                case LobbyIconKind.Spectate: DrawSpectate(p); break;
                case LobbyIconKind.Chat: DrawChat(p); break;
                case LobbyIconKind.Guild: DrawGuild(p); break;
                case LobbyIconKind.Refresh: DrawRespawn(p); break;
                case LobbyIconKind.AddFriend: DrawAddFriend(p); break;
                case LobbyIconKind.Invite: DrawInvite(p); break;
                case LobbyIconKind.Search: DrawSearch(p); break;
                case LobbyIconKind.Controller: DrawTools(p); break;
                case LobbyIconKind.Support: DrawInfo(p); break;
                case LobbyIconKind.User: DrawSocial(p); break;
                case LobbyIconKind.ChevronRight: DrawPointer(p); break;
                case LobbyIconKind.Laurel: DrawLaurel(p); break;
                default:
                    RoundedRect(p, 3f, 3f, 18f, 18f, 4f);
                    p.Stroke();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    if (warnedKinds.Add(kind)) Debug.LogWarning("[LobbyIcon] No drawer for " + kind + "; using placeholder.");
#endif
                    break;
            }

            image = ScriptableObject.CreateInstance<VectorImage>();
            image.hideFlags = HideFlags.DontSave;
            p.SaveToVectorImage(image);
            p.Dispose();

            cache[kind] = image;
            return image;
        }

        private static void Line(InkPen p, float x1, float y1, float x2, float y2)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(x1, y1));
            p.LineTo(new Vector2(x2, y2));
            p.Stroke();
        }

        private static void DrawBurger(InkPen p)
        {
            p.lineWidth = 2.2f;
            Line(p, 4, 6, 20, 6);
            Line(p, 4, 12, 20, 12);
            Line(p, 4, 18, 20, 18);
        }

        private static void DrawMarket(InkPen p)
        {
            p.lineWidth = 2;
            p.BeginPath(); p.MoveTo(new Vector2(3, 10)); p.LineTo(new Vector2(6, 3));
            p.LineTo(new Vector2(18, 3)); p.LineTo(new Vector2(21, 10)); p.ClosePath(); p.Stroke();
            Line(p, 5, 10, 5, 21); Line(p, 19, 10, 19, 21); Line(p, 5, 21, 19, 21);
            Line(p, 9, 4, 8, 10); Line(p, 15, 4, 16, 10); Line(p, 8, 16, 16, 16);
        }

        private static void DrawSocial(InkPen p)
        {
            p.lineWidth = 2;
            p.BeginPath(); p.Arc(new Vector2(8, 7), 3, 0, 360); p.Stroke();
            p.BeginPath(); p.Arc(new Vector2(17, 8), 2.5f, 0, 360); p.Stroke();
            p.BeginPath(); p.Arc(new Vector2(8, 21), 6, 180, 360); p.Stroke();
            p.BeginPath(); p.Arc(new Vector2(17, 21), 4.5f, 220, 360); p.Stroke();
        }

        private static void DrawBell(InkPen p)
        {
            p.lineWidth = 2;
            p.BeginPath();
            p.MoveTo(new Vector2(4, 17));
            p.LineTo(new Vector2(6, 14));
            p.LineTo(new Vector2(6, 9));
            p.Arc(new Vector2(12, 9), 6, 180, 360);
            p.LineTo(new Vector2(18, 14));
            p.LineTo(new Vector2(20, 17));
            p.ClosePath(); p.Stroke();
            Line(p, 10, 21, 14, 21);
            Line(p, 12, 1, 12, 3);
        }

        private static void DrawFunnel(InkPen p)
        {
            p.lineWidth = 2;
            p.BeginPath();
            p.MoveTo(new Vector2(3, 4)); p.LineTo(new Vector2(21, 4));
            p.LineTo(new Vector2(14, 12)); p.LineTo(new Vector2(14, 20));
            p.LineTo(new Vector2(10, 18)); p.LineTo(new Vector2(10, 12));
            p.ClosePath(); p.Stroke();
        }

        private static void DrawSwap(InkPen p)
        {
            p.lineWidth = 2;
            Line(p, 4, 7, 20, 7); Line(p, 16, 3, 20, 7); Line(p, 16, 11, 20, 7);
            Line(p, 4, 17, 20, 17); Line(p, 4, 17, 8, 13); Line(p, 4, 17, 8, 21);
        }

        private static void DrawCrate(InkPen p, bool medium)
        {
            p.lineWidth = 2;
            RoundedRect(p, medium ? 2 : 5, medium ? 5 : 8, medium ? 20 : 14, medium ? 16 : 13, 2);
            p.Stroke();
            Line(p, medium ? 2 : 5, 12, medium ? 22 : 19, 12);
            Line(p, 10, medium ? 5 : 8, 10, 21);
            Line(p, 14, medium ? 5 : 8, 14, 21);
        }

        private static void DrawInfo(InkPen p)
        {
            p.lineWidth = 2;
            p.BeginPath(); p.Arc(new Vector2(12, 12), 9, 0, 360); p.Stroke();
            Line(p, 12, 11, 12, 17);
            p.BeginPath(); p.Arc(new Vector2(12, 7), 1, 0, 360); p.Fill();
        }

        private static void DrawSpectate(InkPen p)
        {
            p.lineWidth = 2;
            p.BeginPath(); p.MoveTo(new Vector2(2, 12));
            p.QuadraticCurveTo(new Vector2(12, -2), new Vector2(22, 12));
            p.QuadraticCurveTo(new Vector2(12, 26), new Vector2(2, 12));
            p.Stroke();
            p.BeginPath(); p.Arc(new Vector2(12, 12), 3, 0, 360); p.Fill();
        }

        private static void DrawChat(InkPen p)
        {
            p.lineWidth = 2;
            p.BeginPath(); p.MoveTo(new Vector2(3, 4)); p.LineTo(new Vector2(21, 4));
            p.LineTo(new Vector2(21, 17)); p.LineTo(new Vector2(10, 17));
            p.LineTo(new Vector2(5, 21)); p.LineTo(new Vector2(5, 17));
            p.LineTo(new Vector2(3, 17)); p.ClosePath(); p.Stroke();
            Line(p, 7, 9, 17, 9); Line(p, 7, 13, 14, 13);
        }

        private static void DrawGuild(InkPen p)
        {
            p.lineWidth = 2;
            p.BeginPath(); p.MoveTo(new Vector2(12, 2)); p.LineTo(new Vector2(21, 6));
            p.LineTo(new Vector2(19, 16)); p.LineTo(new Vector2(12, 22));
            p.LineTo(new Vector2(5, 16)); p.LineTo(new Vector2(3, 6)); p.ClosePath(); p.Stroke();
            Line(p, 8, 9, 16, 9); Line(p, 12, 9, 12, 17);
        }

        private static void DrawAddFriend(InkPen p)
        {
            p.lineWidth = 2;
            p.BeginPath(); p.Arc(new Vector2(9, 7), 4, 0, 360); p.Stroke();
            p.BeginPath(); p.Arc(new Vector2(9, 21), 7, 180, 360); p.Stroke();
            Line(p, 16, 11, 22, 11); Line(p, 19, 8, 19, 14);
        }

        private static void DrawInvite(InkPen p)
        {
            p.lineWidth = 2;
            RoundedRect(p, 2, 4, 18, 13, 2); p.Stroke();
            Line(p, 3, 5, 11, 11); Line(p, 11, 11, 19, 5);
            Line(p, 15, 20, 23, 20); Line(p, 19, 16, 19, 24);
        }

        private static void DrawSearch(InkPen p)
        {
            p.lineWidth = 2;
            p.BeginPath(); p.Arc(new Vector2(10, 10), 7, 0, 360); p.Stroke();
            Line(p, 15, 15, 22, 22);
        }

        private static void DrawLaurel(InkPen p)
        {
            p.lineWidth = 1.8f;
            p.BeginPath(); p.Arc(new Vector2(12, 10), 9, 20, 160); p.Stroke();
            for (int i = 0; i < 3; i++)
            {
                float y = 6 + i * 4;
                Line(p, 4, y, 7, y + 3); Line(p, 2, y + 2, 5, y + 4);
                Line(p, 20, y, 17, y + 3); Line(p, 22, y + 2, 19, y + 4);
            }
        }

        // ⌂ - a house outline.
        private static void DrawShop(InkPen p)
        {
            p.lineWidth = 2.2f;
            p.BeginPath();
            p.MoveTo(new Vector2(4f, 21f));
            p.LineTo(new Vector2(4f, 10.5f));
            p.LineTo(new Vector2(12f, 3.5f));
            p.LineTo(new Vector2(20f, 10.5f));
            p.LineTo(new Vector2(20f, 21f));
            p.ClosePath();
            p.Stroke();
        }

        // ✦ - a four-pointed star with concave sides.
        private static void DrawSpark(InkPen p)
        {
            Vector2 c = new Vector2(12f, 12f);
            p.BeginPath();
            p.MoveTo(new Vector2(12f, 1f));
            p.QuadraticCurveTo(c + new Vector2(1.6f, -1.6f), new Vector2(23f, 12f));
            p.QuadraticCurveTo(c + new Vector2(1.6f, 1.6f), new Vector2(12f, 23f));
            p.QuadraticCurveTo(c + new Vector2(-1.6f, 1.6f), new Vector2(1f, 12f));
            p.QuadraticCurveTo(c + new Vector2(-1.6f, -1.6f), new Vector2(12f, 1f));
            p.ClosePath();
            p.Fill();
        }

        // ⚒ - a hammer and a pick, crossed.
        private static void DrawTools(InkPen p)
        {
            p.lineWidth = 2.2f;

            // Handles.
            p.BeginPath();
            p.MoveTo(new Vector2(5f, 21f));
            p.LineTo(new Vector2(17f, 7f));
            p.MoveTo(new Vector2(19f, 21f));
            p.LineTo(new Vector2(7f, 7f));
            p.Stroke();

            // Hammer head, on the handle rising to the right.
            p.BeginPath();
            p.MoveTo(new Vector2(12.5f, 3.5f));
            p.LineTo(new Vector2(17.5f, 2f));
            p.LineTo(new Vector2(21.5f, 6.5f));
            p.LineTo(new Vector2(20f, 11f));
            p.ClosePath();
            p.Fill();

            // Pick head, curved, on the handle rising to the left.
            p.lineWidth = 2.4f;
            p.BeginPath();
            p.MoveTo(new Vector2(2.5f, 9.5f));
            p.QuadraticCurveTo(new Vector2(4f, 3f), new Vector2(10.5f, 2.5f));
            p.Stroke();
        }

        // ☺ - a face.
        private static void DrawSmile(InkPen p)
        {
            p.lineWidth = 2f;
            p.BeginPath();
            p.Arc(new Vector2(12f, 12f), 10f, 0f, 360f);
            p.Stroke();

            p.BeginPath(); p.Arc(new Vector2(8.6f, 9.5f), 1.5f, 0f, 360f); p.Fill();
            p.BeginPath(); p.Arc(new Vector2(15.4f, 9.5f), 1.5f, 0f, 360f); p.Fill();

            p.lineWidth = 1.9f;
            p.BeginPath();
            p.Arc(new Vector2(12f, 12.5f), 5.2f, 25f, 155f);
            p.Stroke();
        }

        // ⚙ - eight teeth on a ring.
        private static void DrawGear(InkPen p)
        {
            Vector2 c = new Vector2(12f, 12f);
            const int teeth = 8;
            const float outer = 11f;
            const float inner = 8.2f;
            const float halfTooth = 12f;   // degrees either side of a tooth centre, at the tip
            const float halfRoot = 17f;    // degrees either side, at the root

            p.BeginPath();
            for (int i = 0; i < teeth; i++)
            {
                float a = i * 360f / teeth;
                Vector2 r0 = Polar(c, inner, a - halfRoot);
                Vector2 t0 = Polar(c, outer, a - halfTooth);
                Vector2 t1 = Polar(c, outer, a + halfTooth);
                Vector2 r1 = Polar(c, inner, a + halfRoot);

                if (i == 0) p.MoveTo(r0); else p.LineTo(r0);
                p.LineTo(t0);
                p.LineTo(t1);
                p.LineTo(r1);
            }
            p.ClosePath();

            // The hole is a second sub-path in the same path; even-odd filling
            // leaves it empty.
            p.MoveTo(c + new Vector2(3.6f, 0f));
            p.Arc(c, 3.6f, 0f, 360f);
            p.ClosePath();
            p.Fill(FillRule.OddEven);
        }

        // ✉ - an envelope.
        private static void DrawEnvelope(InkPen p)
        {
            p.lineWidth = 2f;
            p.BeginPath();
            p.MoveTo(new Vector2(3f, 6f));
            p.LineTo(new Vector2(21f, 6f));
            p.LineTo(new Vector2(21f, 18.5f));
            p.LineTo(new Vector2(3f, 18.5f));
            p.ClosePath();
            p.Stroke();

            p.BeginPath();
            p.MoveTo(new Vector2(3.5f, 6.5f));
            p.LineTo(new Vector2(12f, 13f));
            p.LineTo(new Vector2(20.5f, 6.5f));
            p.Stroke();
        }

        // The villager's smile, in the top half of the box so a square element
        // can be placed by its top edge.
        private static void DrawMouth(InkPen p)
        {
            p.lineWidth = 2.8f;
            p.BeginPath();
            p.MoveTo(new Vector2(2.5f, 3f));
            p.QuadraticCurveTo(new Vector2(12f, 13.5f), new Vector2(21.5f, 3f));
            p.Stroke();
        }

        // A television: screen, antennae, feet.
        private static void DrawTv(InkPen p)
        {
            p.lineWidth = 2f;
            RoundedRect(p, 2.5f, 7f, 19f, 13f, 2.5f);
            p.Stroke();

            p.BeginPath();
            p.MoveTo(new Vector2(8f, 2.5f));
            p.LineTo(new Vector2(12f, 6.5f));
            p.LineTo(new Vector2(16f, 2.5f));
            p.MoveTo(new Vector2(7f, 20f));
            p.LineTo(new Vector2(6f, 22.5f));
            p.MoveTo(new Vector2(17f, 20f));
            p.LineTo(new Vector2(18f, 22.5f));
            p.Stroke();
        }

        // ← - an arrow pointing left.
        private static void DrawBack(InkPen p)
        {
            p.lineWidth = 2.4f;
            p.BeginPath();
            p.MoveTo(new Vector2(20f, 12f));
            p.LineTo(new Vector2(4.5f, 12f));
            p.MoveTo(new Vector2(11f, 5f));
            p.LineTo(new Vector2(4f, 12f));
            p.LineTo(new Vector2(11f, 19f));
            p.Stroke();
        }

        // ✕ - two strokes, drawn rather than typed so no font has to carry it.
        private static void DrawClose(InkPen p)
        {
            p.lineWidth = 2.4f;
            p.BeginPath();
            p.MoveTo(new Vector2(6f, 6f));
            p.LineTo(new Vector2(18f, 18f));
            p.MoveTo(new Vector2(18f, 6f));
            p.LineTo(new Vector2(6f, 18f));
            p.Stroke();
        }

        // ⚑ - a pennant on a pole.
        private static void DrawFlag(InkPen p)
        {
            p.lineWidth = 2.2f;
            p.BeginPath();
            p.MoveTo(new Vector2(5f, 22f));
            p.LineTo(new Vector2(5f, 2.5f));
            p.Stroke();

            p.BeginPath();
            p.MoveTo(new Vector2(6f, 3f));
            p.LineTo(new Vector2(20f, 7.5f));
            p.LineTo(new Vector2(6f, 12.5f));
            p.ClosePath();
            p.Fill();
        }

        // ◠ - an upper half-circle, the prototype's straw hat.
        private static void DrawHat(InkPen p)
        {
            p.lineWidth = 2.4f;
            p.BeginPath();
            p.MoveTo(new Vector2(4f, 16f));
            p.QuadraticCurveTo(new Vector2(4f, 6f), new Vector2(12f, 6f));
            p.QuadraticCurveTo(new Vector2(20f, 6f), new Vector2(20f, 16f));
            p.Stroke();
        }

        // ❖ - four diamonds in a diamond.
        private static void DrawDiamond(InkPen p)
        {
            Diamond(p, 12f, 5f, 4f);
            Diamond(p, 19f, 12f, 4f);
            Diamond(p, 12f, 19f, 4f);
            Diamond(p, 5f, 12f, 4f);
        }

        // 🏛 - a columned building.
        private static void DrawDistrict(InkPen p)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(2.5f, 8.5f));
            p.LineTo(new Vector2(12f, 2.5f));
            p.LineTo(new Vector2(21.5f, 8.5f));
            p.ClosePath();
            p.Fill();

            p.lineWidth = 2.4f;
            p.BeginPath();
            p.MoveTo(new Vector2(6f, 11f)); p.LineTo(new Vector2(6f, 18f));
            p.MoveTo(new Vector2(12f, 11f)); p.LineTo(new Vector2(12f, 18f));
            p.MoveTo(new Vector2(18f, 11f)); p.LineTo(new Vector2(18f, 18f));
            p.Stroke();

            p.lineWidth = 2.6f;
            p.BeginPath();
            p.MoveTo(new Vector2(3f, 21f));
            p.LineTo(new Vector2(21f, 21f));
            p.Stroke();
        }

        // 🥋 - a robe with a belt.
        private static void DrawSuit(InkPen p)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(8f, 3f));
            p.LineTo(new Vector2(12f, 7f));
            p.LineTo(new Vector2(16f, 3f));
            p.LineTo(new Vector2(22f, 7f));
            p.LineTo(new Vector2(19.5f, 11.5f));
            p.LineTo(new Vector2(17.5f, 10.5f));
            p.LineTo(new Vector2(17.5f, 21.5f));
            p.LineTo(new Vector2(6.5f, 21.5f));
            p.LineTo(new Vector2(6.5f, 10.5f));
            p.LineTo(new Vector2(4.5f, 11.5f));
            p.LineTo(new Vector2(2f, 7f));
            p.ClosePath();
            p.Fill();
        }

        // 🔒 - a padlock.
        private static void DrawLock(InkPen p)
        {
            p.lineWidth = 2.4f;
            p.BeginPath();
            p.MoveTo(new Vector2(7.5f, 11f));
            p.LineTo(new Vector2(7.5f, 8f));
            p.Arc(new Vector2(12f, 8f), 4.5f, 180f, 360f);
            p.LineTo(new Vector2(16.5f, 11f));
            p.Stroke();

            RoundedRect(p, 4f, 10.5f, 16f, 11.5f, 2f);
            p.Fill();
        }

        // ! - a rounded bar over a dot.
        private static void DrawAlert(InkPen p)
        {
            p.lineWidth = 4.2f;
            p.BeginPath();
            p.MoveTo(new Vector2(12f, 4f));
            p.LineTo(new Vector2(12f, 13.5f));
            p.Stroke();

            p.BeginPath();
            p.Arc(new Vector2(12f, 19.5f), 2.4f, 0f, 360f);
            p.Fill();
        }

        // ⚔ - two swords crossed, hilts down.
        private static void DrawSwords(InkPen p)
        {
            // Blades.
            p.lineWidth = 2.4f;
            p.BeginPath();
            p.MoveTo(new Vector2(4f, 4f));
            p.LineTo(new Vector2(16f, 16f));
            p.MoveTo(new Vector2(20f, 4f));
            p.LineTo(new Vector2(8f, 16f));
            p.Stroke();

            // Crossguards, square to each blade.
            p.lineWidth = 2.2f;
            p.BeginPath();
            p.MoveTo(new Vector2(13f, 19f));
            p.LineTo(new Vector2(19f, 13f));
            p.MoveTo(new Vector2(5f, 13f));
            p.LineTo(new Vector2(11f, 19f));
            p.Stroke();

            // Grips.
            p.lineWidth = 3f;
            p.BeginPath();
            p.MoveTo(new Vector2(16.5f, 16.5f));
            p.LineTo(new Vector2(20.5f, 20.5f));
            p.MoveTo(new Vector2(7.5f, 16.5f));
            p.LineTo(new Vector2(3.5f, 20.5f));
            p.Stroke();
        }

        // ↓ onto a line - ground being pushed away from you.
        private static void DrawCapture(InkPen p)
        {
            p.lineWidth = 2.6f;
            p.BeginPath();
            p.MoveTo(new Vector2(12f, 3f));
            p.LineTo(new Vector2(12f, 14.5f));
            p.MoveTo(new Vector2(6.5f, 9.5f));
            p.LineTo(new Vector2(12f, 15f));
            p.LineTo(new Vector2(17.5f, 9.5f));
            p.MoveTo(new Vector2(4f, 20.5f));
            p.LineTo(new Vector2(20f, 20.5f));
            p.Stroke();
        }

        // zz - a large Z and a small one above it.
        private static void DrawSleep(InkPen p)
        {
            p.lineWidth = 2.3f;
            p.BeginPath();
            p.MoveTo(new Vector2(3.5f, 10f));
            p.LineTo(new Vector2(12.5f, 10f));
            p.LineTo(new Vector2(3.5f, 20.5f));
            p.LineTo(new Vector2(12.5f, 20.5f));
            p.Stroke();

            p.lineWidth = 2f;
            p.BeginPath();
            p.MoveTo(new Vector2(14.5f, 3.5f));
            p.LineTo(new Vector2(20.5f, 3.5f));
            p.LineTo(new Vector2(14.5f, 10.5f));
            p.LineTo(new Vector2(20.5f, 10.5f));
            p.Stroke();
        }

        // ↻ - most of a circle, with a head on its clockwise end.
        private static void DrawRespawn(InkPen p)
        {
            Vector2 c = new Vector2(12f, 12.5f);
            const float r = 7.5f;
            const float end = 260f;

            p.lineWidth = 2.4f;
            p.BeginPath();
            p.Arc(c, r, -30f, end);
            p.Stroke();

            // Painter2D measures from +x and turns clockwise on screen, so the
            // clockwise tangent at an angle is (-sin, cos).
            float rad = end * Mathf.Deg2Rad;
            Vector2 radial = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            Vector2 tangent = new Vector2(-radial.y, radial.x);
            Vector2 tip = c + radial * r;

            p.BeginPath();
            p.MoveTo(tip + tangent * 4f);
            p.LineTo(tip + radial * 3.6f);
            p.LineTo(tip - radial * 3.6f);
            p.ClosePath();
            p.Fill();
        }

        // Speaker and sound waves, tinted by the current mute state.
        private static void DrawSpeaker(InkPen p)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(3f, 9f));
            p.LineTo(new Vector2(7f, 9f));
            p.LineTo(new Vector2(12f, 5f));
            p.LineTo(new Vector2(12f, 19f));
            p.LineTo(new Vector2(7f, 15f));
            p.LineTo(new Vector2(3f, 15f));
            p.ClosePath();
            p.Fill();
            p.lineWidth = 2f;
            p.BeginPath();
            p.Arc(new Vector2(12f, 12f), 5f, -45f, 45f);
            p.Stroke();
            p.BeginPath();
            p.Arc(new Vector2(12f, 12f), 9f, -45f, 45f);
            p.Stroke();
        }

        // ▶ - a solid triangle pointing right. The edge arrow rotates it.
        private static void DrawPointer(InkPen p)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(6f, 4f));
            p.LineTo(new Vector2(20f, 12f));
            p.LineTo(new Vector2(6f, 20f));
            p.ClosePath();
            p.Fill();
        }

        // ☹ - the smile's face with the mouth turned over.
        private static void DrawFrown(InkPen p)
        {
            p.lineWidth = 2f;
            p.BeginPath();
            p.Arc(new Vector2(12f, 12f), 10f, 0f, 360f);
            p.Stroke();

            p.BeginPath(); p.Arc(new Vector2(8.6f, 9.5f), 1.5f, 0f, 360f); p.Fill();
            p.BeginPath(); p.Arc(new Vector2(15.4f, 9.5f), 1.5f, 0f, 360f); p.Fill();

            p.lineWidth = 1.9f;
            p.BeginPath();
            p.Arc(new Vector2(12f, 20f), 5.2f, 215f, 325f);
            p.Stroke();
        }

        // A face with its brows pulled down and in.
        private static void DrawAngry(InkPen p)
        {
            p.lineWidth = 2f;
            p.BeginPath();
            p.Arc(new Vector2(12f, 12f), 10f, 0f, 360f);
            p.Stroke();

            p.lineWidth = 2f;
            p.BeginPath();
            p.MoveTo(new Vector2(6.5f, 7f));
            p.LineTo(new Vector2(10.5f, 9.2f));
            p.MoveTo(new Vector2(17.5f, 7f));
            p.LineTo(new Vector2(13.5f, 9.2f));
            p.Stroke();

            p.BeginPath(); p.Arc(new Vector2(8.8f, 11.5f), 1.4f, 0f, 360f); p.Fill();
            p.BeginPath(); p.Arc(new Vector2(15.2f, 11.5f), 1.4f, 0f, 360f); p.Fill();

            p.lineWidth = 1.9f;
            p.BeginPath();
            p.MoveTo(new Vector2(8f, 17.5f));
            p.LineTo(new Vector2(16f, 17.5f));
            p.Stroke();
        }

        // 🍖 - a lumpy meat mass, filled, on a stroked bone so the drumstick
        // reads as two-tone the way DrawLock's shackle-and-body does.
        private static void DrawFood(InkPen p)
        {
            p.BeginPath();
            p.Arc(new Vector2(9.5f, 8.5f), 7f, 0f, 360f);
            p.Fill();
            p.BeginPath();
            p.Arc(new Vector2(15f, 12f), 5.5f, 0f, 360f);
            p.Fill();

            p.lineWidth = 2.4f;
            p.BeginPath();
            p.MoveTo(new Vector2(13.5f, 15f));
            p.LineTo(new Vector2(19.5f, 21f));
            p.Stroke();

            p.BeginPath(); p.Arc(new Vector2(19f, 18.5f), 2.4f, 0f, 360f); p.Stroke();
            p.BeginPath(); p.Arc(new Vector2(21f, 20.5f), 2f, 0f, 360f); p.Stroke();
        }

        // 🪨 - a faceted rock: a stroked outline with one filled facet, the
        // same fill-plus-outline contrast as the rest of this set.
        private static void DrawMaterials(InkPen p)
        {
            p.lineWidth = 2.2f;
            p.BeginPath();
            p.MoveTo(new Vector2(6f, 17.5f));
            p.LineTo(new Vector2(3f, 11f));
            p.LineTo(new Vector2(8.5f, 4.5f));
            p.LineTo(new Vector2(16.5f, 4f));
            p.LineTo(new Vector2(21f, 10f));
            p.LineTo(new Vector2(19f, 18f));
            p.LineTo(new Vector2(11.5f, 21f));
            p.ClosePath();
            p.Stroke();

            p.BeginPath();
            p.MoveTo(new Vector2(8.5f, 4.5f));
            p.LineTo(new Vector2(16.5f, 4f));
            p.LineTo(new Vector2(12.5f, 11f));
            p.ClosePath();
            p.Fill();
        }

        // A filled ingot bar under a stroked top facet - the raised face that
        // reads as its second tone.
        private static void DrawMetal(InkPen p)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(4f, 18.5f));
            p.LineTo(new Vector2(6.5f, 9.5f));
            p.LineTo(new Vector2(17.5f, 9.5f));
            p.LineTo(new Vector2(20f, 18.5f));
            p.ClosePath();
            p.Fill();

            p.lineWidth = 2f;
            p.BeginPath();
            p.MoveTo(new Vector2(6.5f, 9.5f));
            p.LineTo(new Vector2(9f, 6f));
            p.LineTo(new Vector2(15f, 6f));
            p.LineTo(new Vector2(17.5f, 9.5f));
            p.Stroke();
        }

        private static void Diamond(InkPen p, float cx, float cy, float r)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(cx, cy - r));
            p.LineTo(new Vector2(cx + r, cy));
            p.LineTo(new Vector2(cx, cy + r));
            p.LineTo(new Vector2(cx - r, cy));
            p.ClosePath();
            p.Fill();
        }

        private static void RoundedRect(InkPen p, float x, float y, float w, float h, float r)
        {
            p.BeginPath();
            p.MoveTo(new Vector2(x + r, y));
            p.LineTo(new Vector2(x + w - r, y));
            p.ArcTo(new Vector2(x + w, y), new Vector2(x + w, y + r), r);
            p.LineTo(new Vector2(x + w, y + h - r));
            p.ArcTo(new Vector2(x + w, y + h), new Vector2(x + w - r, y + h), r);
            p.LineTo(new Vector2(x + r, y + h));
            p.ArcTo(new Vector2(x, y + h), new Vector2(x, y + h - r), r);
            p.LineTo(new Vector2(x, y + r));
            p.ArcTo(new Vector2(x, y), new Vector2(x + r, y), r);
            p.ClosePath();
        }

        private static Vector2 Polar(Vector2 centre, float radius, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            return centre + new Vector2(Mathf.Sin(rad), -Mathf.Cos(rad)) * radius;
        }
    }
}
