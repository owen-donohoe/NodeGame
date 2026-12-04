namespace NodeWar.UI
{
    public static class ResourceVisibility
    {
        private static int localArena;
        private static bool debugMetal;
        private static bool debugMagic;

        public static void SetDebugOverrides(bool localOrBot, bool metal, bool magic)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            debugMetal = localOrBot && metal;
            debugMagic = localOrBot && magic;
#else
            debugMetal = debugMagic = false;
#endif
        }
        public static void SetLocalArena(int arena)
        {
            localArena = arena;
        }

        public static int LocalArena() => localArena;

        public static bool MetalVisible(int metal)
        {
            return ResourceHudMath.MetalVisible(LocalArena(), metal, debugMetal);
        }

        public static bool MagicVisible()
        {
            return ResourceHudMath.MagicVisible(LocalArena(), debugMagic);
        }
    }
}
