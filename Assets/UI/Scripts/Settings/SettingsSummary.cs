using System.Collections.Generic;
namespace NodeWar.Lobby
{
    public static class SettingsSummary
    {

        public static string Summarize(IReadOnlyList<string> labels, int mask)
        {
            var first = new List<string>();
            int count = 0;
            for (int i = 0; i < labels.Count; i++)
                if ((mask & (1 << i)) != 0)
                {
                    if (count < 2) first.Add(labels[i]);
                    count++;
                }
            return count == 0 ? "None" : string.Join(", ", first) + (count > 2 ? " +" + (count - 2) : "");
        }
    }
}
