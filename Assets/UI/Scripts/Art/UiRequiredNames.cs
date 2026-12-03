namespace NodeWar.UI
{
    // The runtime binding names and the dotnet UXML contract tests share this list.
    public static class UiRequiredNames
    {
        public static class GameplayHud
        {
            public const string HudRoot = "hud-root";
            public const string HudSafeArea = "hud-safe-area";
            public const string HudResSafeBottom = "hud-res-safe-bottom";
            public const string HudClock = "hud-clock";
            public const string HudFood = "hud-food";
            public const string HudRingFood = "hud-ring-food";
            public const string HudMaterials = "hud-materials";
            public const string HudRingMaterials = "hud-ring-materials";
            public const string HudMetal = "hud-metal";
            public const string HudRingMetal = "hud-ring-metal";
            public const string HudMagic = "hud-magic";
            public const string HudRingMagic = "hud-ring-magic";
            public const string HudResMetal = "hud-res-metal";
            public const string HudResMagic = "hud-res-magic";
            public const string HudVillagerToggle = "hud-villager-toggle";
            public const string HudVillagers = "hud-villagers";
            public const string HudVillagersP0 = "hud-villagers-p0";
            public const string HudVillagersP1 = "hud-villagers-p1";
            public const string HudSelection = "hud-selection";
            public const string HudSelectionText = "hud-selection-text";
            public const string HudSelbar = "hud-selbar";
            public const string HudSelbarCount = "hud-selbar-count";
            public const string HudRecentreDock = "hud-recentre-dock";
            public const string HudZoom = "hud-zoom";
            public const string HudZoomValue = "hud-zoom-value";
            public const string HudZoomFill = "hud-zoom-fill";
            public const string HudRecentre = "hud-recentre";
            public const string HudCountdown = "hud-countdown";
            public const string HudCountdownStep = "hud-countdown-step";
            public const string HudTempo = "hud-tempo";
            public const string HudTempoBanner = "hud-tempo-banner";
            public const string HudTempoTitle = "hud-tempo-title";
            public const string HudTempoSub = "hud-tempo-sub";
            public const string HudSdCountdown = "hud-sd-countdown";
            public const string HudSdTitle = "hud-sd-title";
            public const string HudSdSub = "hud-sd-sub";
            public const string HudEnd = "hud-end";
            public const string HudEndTitle = "hud-end-title";
            public const string HudEndSub = "hud-end-sub";
            public const string HudEndRank = "hud-end-rank";
            public const string HudEndRankHeadline = "hud-end-rank-headline";
            public const string HudEndRankDetail = "hud-end-rank-detail";
            public const string HudEndReturn = "hud-end-return";
            public const string HudHold = "hud-hold";
            public const string HudHoldTitle = "hud-hold-title";
            public const string HudHoldLine = "hud-hold-line";
            public const string HudHoldAction = "hud-hold-action";
            public const string HudConnection = "hud-connection";
            public static readonly string[] All =
            {
                HudRoot,
                HudSafeArea,
                HudResSafeBottom,
                HudClock,
                HudFood,
                HudRingFood,
                HudMaterials,
                HudRingMaterials,
                HudMetal,
                HudRingMetal,
                HudMagic,
                HudRingMagic,
                HudResMetal,
                HudResMagic,
                HudVillagerToggle,
                HudVillagers,
                HudVillagersP0,
                HudVillagersP1,
                HudSelection,
                HudSelectionText,
                HudSelbar,
                HudSelbarCount,
                HudRecentreDock,
                HudZoom,
                HudZoomValue,
                HudZoomFill,
                HudRecentre,
                HudCountdown,
                HudCountdownStep,
                HudTempo,
                HudTempoBanner,
                HudTempoTitle,
                HudTempoSub,
                HudSdCountdown,
                HudSdTitle,
                HudSdSub,
                HudEnd,
                HudEndTitle,
                HudEndSub,
                HudEndRank,
                HudEndRankHeadline,
                HudEndRankDetail,
                HudEndReturn,
                HudHold,
                HudHoldTitle,
                HudHoldLine,
                HudHoldAction,
                HudConnection,
            };
        }
        public static class Settings
        {
            public const string SafeArea = "push-safe-area";
            public const string Back = "push-back";
            public const string Title = "settings-title";
            public const string Scroll = "settings-scroll";
            public static readonly string[] All = { SafeArea, Back, Title, Scroll };
        }
        public static class MatchSettings
        {
            public const string HudSettingsScrim = "hud-settings-scrim";
            public const string HudSettings = "hud-settings";
            public const string HudSettingsGear = "hud-settings-gear";
            public const string HudSettingsMusic = "hud-settings-music";
            public const string HudSettingsEffects = "hud-settings-effects";
            public const string HudSettingsRoutes = "hud-settings-routes";
            public const string HudSettingsEmotes = "hud-settings-emotes";
            public const string HudSettingsFramecap = "hud-settings-framecap";
            public const string HudSettingsGraphics = "hud-settings-graphics";
            public const string HudSettingsRowGraphics = "hud-settings-row-graphics";
            public const string HudSettingsRowRoutes = "hud-settings-row-routes";
            public const string HudSettingsRowEmotes = "hud-settings-row-emotes";
            public const string HudSettingsRowFramecap = "hud-settings-row-framecap";
            public const string HudSettingsCamerabutton = "hud-settings-camerabutton";
            public const string HudSettingsSide = "hud-settings-side";
            public const string HudSettingsTooltips = "hud-settings-tooltips";
            public const string HudSettingsTarget = "hud-settings-target";
            public const string HudSettingsSurrenderArea = "hud-settings-surrender-area";
            public const string HudSettingsSurrenderLine = "hud-settings-surrender-line";
            public const string HudSettingsSurrender = "hud-settings-surrender";
            public const string HudSettingsSurrenderNo = "hud-settings-surrender-no";
            public const string HudSettingsSurrenderYes = "hud-settings-surrender-yes";
            public const string HudSettingsRowTarget = "hud-settings-row-target";
            public const string HudSettingsRowCamerabutton = "hud-settings-row-camerabutton";
            public const string HudSettingsRowTooltips = "hud-settings-row-tooltips";
            public const string HudSettingsRowSide = "hud-settings-row-side";
            public const string HudSettingsRowControlsReset = "hud-settings-row-controls-reset";
            public static readonly string[] All =
            {
                HudSettingsScrim,
                HudSettings,
                HudSettingsGear,
                HudSettingsMusic,
                HudSettingsEffects,
                HudSettingsRoutes,
                HudSettingsEmotes,
                HudSettingsFramecap,
                HudSettingsGraphics,
                HudSettingsRowGraphics,
                HudSettingsRowRoutes,
                HudSettingsRowEmotes,
                HudSettingsRowFramecap,
                HudSettingsCamerabutton,
                HudSettingsSide,
                HudSettingsTooltips,
                HudSettingsTarget,
                HudSettingsSurrenderArea,
                HudSettingsSurrenderLine,
                HudSettingsSurrender,
                HudSettingsSurrenderNo,
                HudSettingsSurrenderYes,
                HudSettingsRowTarget,
                HudSettingsRowCamerabutton,
                HudSettingsRowTooltips,
                HudSettingsRowSide,
                HudSettingsRowControlsReset,
            };
        }
    }
}
