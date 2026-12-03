using UnityEngine;
using UnityEngine.UIElements;

namespace NodeWar.Lobby
{
    // PanelSettings scales screen pixels; insets must use proportions of the panel's size.
    public class SafeAreaBinder
    {
        [System.Flags]
        public enum Edges
        {
            None = 0,
            Left = 1,
            Right = 2,
            Top = 4,
            Bottom = 8,
            All = Left | Right | Top | Bottom
        }

        private readonly VisualElement target;
        private readonly Edges edges;

        private Rect lastSafeArea = new Rect(0, 0, 0, 0);
        private int lastScreenWidth;
        private int lastScreenHeight;
        private float lastPanelWidth;
        private float lastPanelHeight;

        public SafeAreaBinder(VisualElement target) : this(target, Edges.All)
        {
        }

        public SafeAreaBinder(VisualElement target, Edges edges)
        {
            this.target = target ?? throw new System.ArgumentNullException(nameof(target));
            this.edges = edges;
        }

        public void Update()
        {
            float panelWidth = target.resolvedStyle.width;
            float panelHeight = target.resolvedStyle.height;

            // Before the first layout pass these are NaN or zero. Nothing to do
            // yet; the next frame will have real numbers.
            if (float.IsNaN(panelWidth) || float.IsNaN(panelHeight)) return;
            if (panelWidth <= 0f || panelHeight <= 0f) return;
            if (Screen.width <= 0 || Screen.height <= 0) return;

            Rect safeArea = Screen.safeArea;

            bool unchanged =
                safeArea == lastSafeArea &&
                Screen.width == lastScreenWidth &&
                Screen.height == lastScreenHeight &&
                Mathf.Approximately(panelWidth, lastPanelWidth) &&
                Mathf.Approximately(panelHeight, lastPanelHeight);

            if (unchanged) return;

            lastSafeArea = safeArea;
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            lastPanelWidth = panelWidth;
            lastPanelHeight = panelHeight;

            Apply(safeArea, panelWidth, panelHeight);
        }

        private void Apply(Rect safeArea, float panelWidth, float panelHeight)
        {
            float screenWidth = Screen.width;
            float screenHeight = Screen.height;

            // Screen.safeArea is Y-up with its origin at the bottom-left, so
            // yMin is the bottom inset and the top inset is what is left above
            // yMax. Panel padding is Y-down, hence the swap.
            float leftPx = safeArea.xMin;
            float rightPx = screenWidth - safeArea.xMax;
            float bottomPx = safeArea.yMin;
            float topPx = screenHeight - safeArea.yMax;

            if ((edges & Edges.Left) != 0) target.style.paddingLeft = ToPanelUnits(leftPx, screenWidth, panelWidth);
            if ((edges & Edges.Right) != 0) target.style.paddingRight = ToPanelUnits(rightPx, screenWidth, panelWidth);
            if ((edges & Edges.Top) != 0) target.style.paddingTop = ToPanelUnits(topPx, screenHeight, panelHeight);
            if ((edges & Edges.Bottom) != 0) target.style.paddingBottom = ToPanelUnits(bottomPx, screenHeight, panelHeight);
        }

        private static float ToPanelUnits(float screenPixels, float screenExtent, float panelExtent)
        {
            if (screenExtent <= 0f) return 0f;

            // Negative would mean a safe area larger than the screen. Clamp
            // rather than trust it; some editor device simulators report odd
            // rects mid-rotation.
            float units = screenPixels / screenExtent * panelExtent;
            return units > 0f ? units : 0f;
        }
    }
}
