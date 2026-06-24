using System;
using System.Collections.Generic;
using cAlgo.API;
using cAlgo.API.Internals;

namespace MomentumScoreboard
{
    /// <summary>
    /// Computes aggregated momentum and generates zigzag waypoints
    /// by decomposing each candle into lower wick, body, and upper wick.
    /// </summary>
    internal class MomentumCalculator
    {
        private readonly Bars _bars;

        /// <summary>
        /// Creates a new instance of the calculator.
        /// </summary>
        /// <param name="bars">Bar series of the current chart.</param>
        internal MomentumCalculator(Bars bars)
        {
            _bars = bars;
        }

        /// <summary>
        /// Calcola le percentuali bullish/bearish aggregate sulle ultime barCount barre.
        /// </summary>
        /// <param name="barCount">Number of bars to analyse.</param>
        /// <returns>Result containing percentages and a validity flag.</returns>
        internal MomentumResult Calculate(int barCount)
        {
            int effectiveCount = Math.Min(barCount, _bars.Count);
            int startIndex = _bars.Count - effectiveCount;

            double totalRange = 0.0;
            double totalLowerWick = 0.0;
            double totalBullBody = 0.0;
            double totalUpperWick = 0.0;
            double totalBearBody = 0.0;

            for (int i = startIndex; i < _bars.Count; i++)
            {
                double open = _bars.OpenPrices[i];
                double high = _bars.HighPrices[i];
                double low = _bars.LowPrices[i];
                double close = _bars.ClosePrices[i];

                double range = high - low;
                if (range <= 0.0)
                    continue;

                double minOC = Math.Min(open, close);
                double maxOC = Math.Max(open, close);

                double lowerWick = minOC - low;
                double bullBody = Math.Max(0.0, close - open);
                double bearBody = Math.Max(0.0, open - close);
                double upperWick = high - maxOC;

                totalRange += range;
                totalLowerWick += lowerWick;
                totalBullBody += bullBody;
                totalBearBody += bearBody;
                totalUpperWick += upperWick;
            }

            if (totalRange <= 0.0)
            {
                return new MomentumResult
                {
                    BullishPct = 50.0,
                    BearishPct = 50.0,
                    IsValid = false
                };
            }

            double bullishPct = (totalLowerWick + totalBullBody) / totalRange * 100.0;
            double bearishPct = 100.0 - bullishPct;

            return new MomentumResult
            {
                BullishPct = bullishPct,
                BearishPct = bearishPct,
                IsValid = true
            };
        }

        /// <summary>
        /// Generates (barCount * 3 + 1) waypoints of the cumulative zigzag.
        /// Per bar: lower_wick (UP), body_net (UP/DOWN), upper_wick (DOWN).
        /// Bars with range == 0 are skipped.
        /// </summary>
        /// <param name="barCount">Number of bars to analyse.</param>
        /// <returns>List of zigzag points with cumulative coordinates.</returns>
        internal List<ZigzagPoint> GenerateZigzag(int barCount)
        {
            int effectiveCount = Math.Min(barCount, _bars.Count);
            int startIndex = _bars.Count - effectiveCount;

            List<ZigzagPoint> waypoints = new List<ZigzagPoint>(effectiveCount * 3 + 1);

            double currentY = 0.0;

            // First waypoint: starting point
            waypoints.Add(new ZigzagPoint { RawY = 0.0, IsBullish = true });

            for (int i = startIndex; i < _bars.Count; i++)
            {
                double open = _bars.OpenPrices[i];
                double high = _bars.HighPrices[i];
                double low = _bars.LowPrices[i];
                double close = _bars.ClosePrices[i];

                double range = high - low;
                if (range <= 0.0)
                    continue;

                double minOC = Math.Min(open, close);
                double maxOC = Math.Max(open, close);

                double lowerWick = minOC - low;
                double bodyNet = close - open;
                double upperWick = high - maxOC;

                // Waypoint B: after lower wick (UP)
                double prevY = currentY;
                currentY += lowerWick;
                waypoints.Add(new ZigzagPoint
                {
                    RawY = currentY,
                    IsBullish = currentY > prevY
                });

                // Waypoint C: after body (UP if bull, DOWN if bear)
                prevY = currentY;
                currentY += bodyNet;
                waypoints.Add(new ZigzagPoint
                {
                    RawY = currentY,
                    IsBullish = currentY > prevY
                });

                // Waypoint D: after upper wick (DOWN)
                prevY = currentY;
                currentY -= upperWick;
                waypoints.Add(new ZigzagPoint
                {
                    RawY = currentY,
                    IsBullish = currentY > prevY
                });
            }

            return waypoints;
        }
    }
}
