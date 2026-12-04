using UnityEngine;
using NodeWar.Simulation;

namespace NodeWar.View
{
    /// <summary>Resolves district art from serialized entries and procedural fallbacks.</summary>
    [CreateAssetMenu(fileName = "DistrictVisualTable", menuName = "NodeWar/District Visual Table")]
    public sealed class DistrictVisualTable : ScriptableObject
    {
        [Tooltip("One entry per DistrictType. Tools > Node War > Create District " +
                 "Visuals fills this; a duplicate or a null is reported by OnValidate.")]
        [SerializeField] private DistrictVisual[] entries;

        /// <summary>Returns null for inactive districts or missing fallback art.</summary>
        public DistrictVisual For(DistrictType district)
        {
            if (!DistrictRoster.IsActive(district)) return null;
            if (entries == null) return FallbackFor(district);

            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i] != null && entries[i].district == district) return entries[i];
            }

            return FallbackFor(district);
        }

        private DistrictVisual FallbackFor(DistrictType district)
        {
            var descriptor = DistrictFallback.Describe(district);
            if (string.IsNullOrEmpty(descriptor.PrefabKey)) return null;
            int index = (int)district;
            if (fallbacks[index] == null)
            {
                var visual = CreateInstance<DistrictVisual>();
                visual.hideFlags = HideFlags.HideAndDontSave;
                visual.name = descriptor.Name;
                visual.district = district;
                DistrictType art = DistrictFallback.ResolveArt(district, type => Entry(type)?.boardPrefab != null);
                visual.boardPrefab = Entry(art)?.boardPrefab;
                fallbacks[index] = visual;
            }
            return fallbacks[index];
        }

        private DistrictVisual Entry(DistrictType type)
        {
            if (entries != null)
                foreach (var entry in entries)
                    if (entry != null && entry.district == type) return entry;
            return null;
        }

        private readonly DistrictVisual[] fallbacks = new DistrictVisual[(int)DistrictType.Workshop + 1];

        /// <summary>How many districts have nothing drawn for them. The art checklist's number.</summary>
        public int CountUnillustrated()
        {
            if (entries == null) return 0;

            int n = 0;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i] != null && DistrictRoster.IsActive(entries[i].district) && entries[i].IsUnillustrated) n++;
            }

            return n;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (entries == null) return;

            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i] == null) continue;

                for (int j = i + 1; j < entries.Length; j++)
                {
                    if (entries[j] != null && entries[j].district == entries[i].district)
                    {
                        Debug.LogWarning("[DistrictVisualTable] " + name + " has two entries for " +
                                         entries[i].district + " (" + entries[i].name + ", " +
                                         entries[j].name + "). Lookup will take the first.", this);
                    }
                }
            }
        }
#endif
    }
}
