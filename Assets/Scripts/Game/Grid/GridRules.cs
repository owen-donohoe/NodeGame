using System;

namespace NodeWar.Grid
{
    public sealed class GridRules
    {
        private readonly DistrictLayout[] layouts;
        public int DefaultMaxLinkTiles { get; }

        public GridRules(DistrictLayout[] layoutsByTypeId, int defaultMaxLinkTiles = 8)
        {
            if (layoutsByTypeId == null)
            {
                throw new ArgumentNullException(nameof(layoutsByTypeId));
            }

            layouts = (DistrictLayout[])layoutsByTypeId.Clone();
            for (int i = 0; i < layouts.Length; i++)
            {
                if (layouts[i] != null && layouts[i].TypeId != i)
                {
                    throw new ArgumentException("Layout index must equal TypeId.");
                }
            }

            if (defaultMaxLinkTiles < 0 || defaultMaxLinkTiles > 64)
            {
                throw new ArgumentOutOfRangeException(nameof(defaultMaxLinkTiles));
            }

            DefaultMaxLinkTiles = defaultMaxLinkTiles;
        }

        public bool HasLayout(int typeId) => typeId >= 0 && typeId < layouts.Length && layouts[typeId] != null;
        public DistrictLayout Layout(int typeId) => HasLayout(typeId) ? layouts[typeId] : throw new ArgumentOutOfRangeException(nameof(typeId));
    }
}
