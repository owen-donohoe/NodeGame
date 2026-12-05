using System;
using NodeWar.Grid;

namespace NodeWar.MapEditing
{
    public static class LevelLabel
    {
        public static string For(int level) => level switch
        {
            TerrainLevel.Ocean => "Ocean",
            TerrainLevel.Lake => "Lake",
            1 => "1",
            2 => "2",
            3 => "3",
            4 => "4",
            5 => "5",
            6 => "6",
            7 => "7",
            8 => "8",
            TerrainLevel.MaxLand => "9",
            _ => throw new ArgumentOutOfRangeException(nameof(level))
        };
    }
}
