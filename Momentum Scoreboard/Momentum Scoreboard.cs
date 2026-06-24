using System;
using cAlgo.API;
using cAlgo.API.Internals;
using MomentumScoreboard;

namespace cAlgo.Indicators
{
    /// <summary>
    /// Momentum Scoreboard - Overlay indicator that displays aggregated momentum
    /// of the last N candles by decomposing each bar into lower wick, body, and upper wick.
    /// Shows bullish/bearish percentages and a cumulative zigzag in a floating Canvas panel.
    ///
    /// Changelog:
    /// 1.0.0 - Initial implementation: 3-part momentum, Canvas with zigzag, lookback buttons
    /// </summary>
    [Indicator(AccessRights = AccessRights.None, IsOverlay = true)]
    public partial class MomentumScoreboard : Indicator
    {
        private MomentumCalculator _calculator;
        private int _currentBars;

        /// <summary>
        /// Initialises the calculator and the Canvas.
        /// </summary>
        protected override void Initialize()
        {
            _currentBars = InitialBars;
            _calculator = new MomentumCalculator(Bars);
            InitializeCanvas();
        }

        /// <summary>
        /// Called on every tick/bar. Updates only on the last bar.
        /// </summary>
        /// <param name="index">Index of the current bar.</param>
        public override void Calculate(int index)
        {
            if (index != Bars.Count - 1)
                return;

            TryRefreshAll();
        }

        /// <summary>
        /// Recalculates momentum and zigzag and updates the Canvas.
        /// No-op when the Canvas is collapsed.
        /// </summary>
        internal void TryRefreshAll()
        {
            if (!_isExpanded)
                return;

            MomentumResult result = _calculator.Calculate(_currentBars);
            System.Collections.Generic.List<ZigzagPoint> waypoints = _calculator.GenerateZigzag(_currentBars);

            UpdateScoreboard(result);
            RedrawZigzag(waypoints);
        }

        /// <summary>
        /// Cleanup: removes the Canvas from the chart.
        /// </summary>
        protected override void OnDestroy()
        {
            if (_canvas != null)
                Chart.RemoveControl(_canvas);

            base.OnDestroy();
        }
    }
}
