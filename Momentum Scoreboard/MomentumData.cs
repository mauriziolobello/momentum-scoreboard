namespace MomentumScoreboard
{
    /// <summary>
    /// Aggregated momentum result over N bars.
    /// </summary>
    internal class MomentumResult
    {
        /// <summary>Bullish momentum percentage (lower wick + bull body).</summary>
        public double BullishPct { get; set; }

        /// <summary>Bearish momentum percentage (upper wick + bear body).</summary>
        public double BearishPct { get; set; }

        /// <summary>False when total_range == 0 (all flat doji bars).</summary>
        public bool IsValid { get; set; }
    }

    /// <summary>
    /// Single waypoint of the cumulative zigzag.
    /// </summary>
    internal class ZigzagPoint
    {
        /// <summary>Cumulative Y value (in price units).</summary>
        public double RawY { get; set; }

        /// <summary>True if the segment ARRIVING at this point is bullish (up).</summary>
        public bool IsBullish { get; set; }
    }
}
