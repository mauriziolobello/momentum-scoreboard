using cAlgo.API;

namespace cAlgo.Indicators
{
    /// <summary>Canvas position on the chart.</summary>
    public enum CanvasCorner
    {
        TopLeft,
        TopCenter,
        TopRight,
        LeftCenter,
        RightCenter,
        BottomLeft,
        BottomCenter,
        BottomRight
    }

    /// <summary>
    /// Configurable parameters of the Momentum Scoreboard.
    /// </summary>
    public partial class MomentumScoreboard
    {
        // ── General ──────────────────────────────────────────────────

        /// <summary>Initial number of bars to analyse.</summary>
        [Parameter("Initial Bars", Group = "General", DefaultValue = 20, MinValue = 1, MaxValue = 500)]
        public int InitialBars { get; set; }

        // ── Canvas ───────────────────────────────────────────────────

        /// <summary>Canvas position on the chart.</summary>
        [Parameter("Canvas Position", Group = "Canvas", DefaultValue = CanvasCorner.TopRight)]
        public CanvasCorner CanvasPosition { get; set; }

        /// <summary>Canvas width in pixels.</summary>
        [Parameter("Canvas Width", Group = "Canvas", DefaultValue = 300, MinValue = 200, MaxValue = 600)]
        public int CanvasWidth { get; set; }

        /// <summary>Canvas margin from the chart edge in pixels.</summary>
        [Parameter("Canvas Margin", Group = "Canvas", DefaultValue = 10, MinValue = 0, MaxValue = 50)]
        public int CanvasMargin { get; set; }

        /// <summary>Canvas background color.</summary>
        [Parameter("Background Color", Group = "Canvas", DefaultValue = "Black")]
        public Color BackgroundColor { get; set; }

        /// <summary>Background opacity (0 = transparent, 100 = opaque).</summary>
        [Parameter("Background Opacity", Group = "Canvas", DefaultValue = 85, MinValue = 0, MaxValue = 100)]
        public int BackgroundOpacity { get; set; }

        /// <summary>Text color inside the Canvas.</summary>
        [Parameter("Text Color", Group = "Canvas", DefaultValue = "White")]
        public Color TextColor { get; set; }

        /// <summary>Font size for text inside the Canvas.</summary>
        [Parameter("Font Size", Group = "Canvas", DefaultValue = 11, MinValue = 8, MaxValue = 16)]
        public int FontSize { get; set; }

        // ── Chart ────────────────────────────────────────────────────

        /// <summary>Color of bullish zigzag segments.</summary>
        [Parameter("Bullish Color", Group = "Chart", DefaultValue = "Lime")]
        public Color BullishColor { get; set; }

        /// <summary>Color of bearish zigzag segments.</summary>
        [Parameter("Bearish Color", Group = "Chart", DefaultValue = "Red")]
        public Color BearishColor { get; set; }

        /// <summary>Zigzag segment thickness in pixels.</summary>
        [Parameter("Segment Thickness", Group = "Chart", DefaultValue = 1, MinValue = 1, MaxValue = 5)]
        public int SegmentThickness { get; set; }
    }
}
