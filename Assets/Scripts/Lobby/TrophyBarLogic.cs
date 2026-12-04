namespace NodeWar.Lobby
{
    public class TrophyBarLogic
    {
        private int rangeMin;
        private int rangeMax;
        private readonly int rangeSize;

        public int RangeMin => rangeMin;
        public int RangeMax => rangeMax;

        public TrophyBarLogic(int currentTrophies, int rangeSize = 100)
        {
            this.rangeSize = rangeSize;
            CenterOnValue(currentTrophies);
        }

        public float UpdateAndGetFill(int currentTrophies)
        {
            int seventyPercent = rangeMin + (int)(rangeSize * 0.7f);
            if (currentTrophies > seventyPercent)
            {
                rangeMin = currentTrophies - (int)(rangeSize * 0.4f);
                rangeMax = rangeMin + rangeSize;
            }

            if (currentTrophies < rangeMin)
            {
                rangeMin = currentTrophies - (int)(rangeSize * 0.3f);
                rangeMax = rangeMin + rangeSize;
            }

            if (rangeMin < 0)
            {
                rangeMin = 0;
                rangeMax = rangeSize;
            }

            return GetFill(currentTrophies);
        }

        public float GetFill(int currentTrophies)
        {
            if (rangeSize <= 0) return 0f;
            float fill = (float)(currentTrophies - rangeMin) / rangeSize;
            if (fill < 0f) fill = 0f;
            if (fill > 1f) fill = 1f;
            return fill;
        }

        private void CenterOnValue(int value)
        {
            rangeMin = value - (int)(rangeSize * 0.4f);
            if (rangeMin < 0) rangeMin = 0;
            rangeMax = rangeMin + rangeSize;
        }
    }
}