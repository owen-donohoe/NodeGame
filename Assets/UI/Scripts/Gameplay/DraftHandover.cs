namespace NodeWar.UI
{
    public static class DraftHandover
    {
        public const float ProxyFadeDistance = 110f;
        public const float GhostFadeDistance = 45f;
        public static float ProxyOpacity(float aboveBar)
        {
            if (aboveBar <= 0f) return 1f;
            if (aboveBar >= ProxyFadeDistance) return 0f;
            return 1f - aboveBar / ProxyFadeDistance;
        }
        public static float GhostOpacity(float aboveBar)
        {
            if (aboveBar <= 0f) return 0f;
            if (aboveBar >= GhostFadeDistance) return 1f;
            return aboveBar / GhostFadeDistance;
        }
    }
}
