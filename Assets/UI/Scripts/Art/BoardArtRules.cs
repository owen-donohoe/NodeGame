using System;

namespace NodeWar.View
{
    /// <summary>Selects district prefabs and identifies neutral placement tuning.</summary>
    public static class BoardArtRules
    {
        /// <summary>Table art wins over scene slots and fallback; present must use Unity's destroyed-object null semantics.</summary>
        public static T ChoosePrefab<T>(T fromTable, T fromSlot, T fallback, Func<T, bool> present) where T : class
        {
            if (present(fromTable)) return fromTable;
            if (present(fromSlot)) return fromSlot;
            return fallback;
        }

        private const float Epsilon = 1e-5f;

        /// <summary>True when the tuning changes nothing, so the instance is left exactly as the prefab made it.</summary>
        public static bool IsIdentity(float offsetX, float offsetY, float offsetZ,
            float eulerX, float eulerY, float eulerZ, float scale)
        {
            return Math.Abs(offsetX) < Epsilon && Math.Abs(offsetY) < Epsilon && Math.Abs(offsetZ) < Epsilon
                && Math.Abs(eulerX) < Epsilon && Math.Abs(eulerY) < Epsilon && Math.Abs(eulerZ) < Epsilon
                && Math.Abs(scale - 1f) < Epsilon;
        }

        /// <summary>A zero, negative or non-finite scale from the Inspector means "leave it": 1.</summary>
        public static float SafeScale(float scale)
        {
            return scale > 0f && !float.IsNaN(scale) && !float.IsInfinity(scale) ? scale : 1f;
        }
    }
}
