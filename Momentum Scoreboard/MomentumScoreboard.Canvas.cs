using System;
using System.Collections.Generic;
using cAlgo.API;
using MomentumScoreboard;

namespace cAlgo.Indicators
{
    /// <summary>
    /// Canvas management: layout, toggle expand/collapse, scoreboard, chart zigzag, bar selector.
    /// </summary>
    public partial class MomentumScoreboard
    {
        // ── Costanti layout ──────────────────────────────────────────

        private const int PADDING = 10;
        private const int BUTTON_HEIGHT = 30;
        private const int SCORE_HEIGHT = 50;
        private const int BAR_HEIGHT = 12;
        private const int CHART_HEIGHT = 160;
        private const int SLIDER_HEIGHT = 50;
        private const int CANVAS_HEIGHT_COLLAPSED = 50;
        // Additional offset for Bottom* positions: compensates for the X-axis (time) area
        private const int BOTTOM_AXIS_OFFSET = 25;
        private const int CANVAS_HEIGHT_EXPANDED =
            PADDING + BUTTON_HEIGHT +
            PADDING + SCORE_HEIGHT +
            PADDING + BAR_HEIGHT +
            PADDING + CHART_HEIGHT +
            PADDING + SLIDER_HEIGHT +
            PADDING;

        // ── Campi Canvas ─────────────────────────────────────────────

        private Canvas _canvas;
        private Button _toggleButton;
        private bool _isExpanded = false;

        // Scoreboard
        private TextBlock _bullsPctText;
        private TextBlock _bearsPctText;
        private Rectangle _bullsBarRect;
        private Rectangle _bearsBarRect;

        // Score section controls (added/removed on expand/collapse)
        private TextBlock _bullsLabel;
        private TextBlock _bearsLabel;

        // Bar section
        private Canvas _barCanvas;

        // Chart area
        private Canvas _chartCanvas;
        private readonly List<ControlBase> _zigzagLines = new List<ControlBase>();
        private TextBlock _highLabel;
        private TextBlock _lowLabel;

        // Bar selector
        private Canvas    _sliderCanvas;
        private Button    _minusButton;
        private Button    _plusButton;
        private TextBlock _barsCountText;

        // Score section canvas
        private Canvas _scoreCanvas;

        // \u2500\u2500 Initialisation \u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500

        /// <summary>
        /// Creates the main Canvas, the toggle button, and adds it to the chart.
        /// </summary>
        private void InitializeCanvas()
        {
            Color bgColor = Color.FromArgb(
                (int)(255 * BackgroundOpacity / 100.0),
                BackgroundColor.R, BackgroundColor.G, BackgroundColor.B);

            _canvas = new Canvas
            {
                Width = CanvasWidth,
                Height = CANVAS_HEIGHT_COLLAPSED,
                BackgroundColor = bgColor,
                IsHitTestVisible = true
            };

            PositionCanvas();

            _toggleButton = new Button
            {
                Width = CanvasWidth - 2 * PADDING,
                Height = BUTTON_HEIGHT,
                Text = "\u25BC Momentum Scoreboard",
                Margin = new Thickness(PADDING, PADDING, 0, 0),
                BackgroundColor = Color.FromArgb(150, 50, 50, 50),
                ForegroundColor = TextColor
            };
            _toggleButton.Click += OnToggleClick;
            _canvas.AddChild(_toggleButton);

            // Pre-create all sections so state persists across collapse/expand
            CreateAllSections();

            Chart.AddControl(_canvas);
        }

        /// <summary>
        /// Sets the Canvas position based on the CanvasPosition parameter.
        /// Handles alignment and margins for corners and centre positions.
        /// </summary>
        private void PositionCanvas()
        {
            double m = CanvasMargin;

            switch (CanvasPosition)
            {
                case CanvasCorner.TopLeft:
                    _canvas.HorizontalAlignment = HorizontalAlignment.Left;
                    _canvas.VerticalAlignment   = VerticalAlignment.Top;
                    _canvas.Margin = new Thickness(m, m, 0, 0);
                    break;
                case CanvasCorner.TopCenter:
                    _canvas.HorizontalAlignment = HorizontalAlignment.Center;
                    _canvas.VerticalAlignment   = VerticalAlignment.Top;
                    _canvas.Margin = new Thickness(0, m, 0, 0);
                    break;
                case CanvasCorner.TopRight:
                    _canvas.HorizontalAlignment = HorizontalAlignment.Right;
                    _canvas.VerticalAlignment   = VerticalAlignment.Top;
                    _canvas.Margin = new Thickness(0, m, m, 0);
                    break;
                case CanvasCorner.LeftCenter:
                    _canvas.HorizontalAlignment = HorizontalAlignment.Left;
                    _canvas.VerticalAlignment   = VerticalAlignment.Center;
                    _canvas.Margin = new Thickness(m, 0, 0, 0);
                    break;
                case CanvasCorner.RightCenter:
                    _canvas.HorizontalAlignment = HorizontalAlignment.Right;
                    _canvas.VerticalAlignment   = VerticalAlignment.Center;
                    _canvas.Margin = new Thickness(0, 0, m, 0);
                    break;
                case CanvasCorner.BottomLeft:
                    _canvas.HorizontalAlignment = HorizontalAlignment.Left;
                    _canvas.VerticalAlignment   = VerticalAlignment.Bottom;
                    _canvas.Margin = new Thickness(m, 0, 0, m + BOTTOM_AXIS_OFFSET);
                    break;
                case CanvasCorner.BottomCenter:
                    _canvas.HorizontalAlignment = HorizontalAlignment.Center;
                    _canvas.VerticalAlignment   = VerticalAlignment.Bottom;
                    _canvas.Margin = new Thickness(0, 0, 0, m + BOTTOM_AXIS_OFFSET);
                    break;
                default: // BottomRight
                    _canvas.HorizontalAlignment = HorizontalAlignment.Right;
                    _canvas.VerticalAlignment   = VerticalAlignment.Bottom;
                    _canvas.Margin = new Thickness(0, 0, m, m + BOTTOM_AXIS_OFFSET);
                    break;
            }
        }

        /// <summary>
        /// Pre-creates all sections of the expanded Canvas.
        /// </summary>
        private void CreateAllSections()
        {
            double topOffset = PADDING + BUTTON_HEIGHT + PADDING;
            topOffset = CreateScoreSection(topOffset);
            topOffset = CreateBarSection(topOffset);
            topOffset = CreateChartSection(topOffset);
            CreateSliderSection(topOffset);
        }

        // ── Toggle ──────────────────────────────────────────────────

        /// <summary>
        /// Handles the toggle button click to expand or collapse the Canvas.
        /// </summary>
        private void OnToggleClick(ButtonClickEventArgs _)
        {
            _isExpanded = !_isExpanded;
            if (_isExpanded)
                ExpandCanvas();
            else
                CollapseCanvas();
        }

        /// <summary>
        /// Expands the Canvas showing all sections.
        /// </summary>
        private void ExpandCanvas()
        {
            _canvas.Height = CANVAS_HEIGHT_EXPANDED;
            _toggleButton.Text = "\u25B2 Momentum Scoreboard";

            _canvas.AddChild(_scoreCanvas);
            _canvas.AddChild(_barCanvas);
            _canvas.AddChild(_highLabel);
            _canvas.AddChild(_chartCanvas);
            _canvas.AddChild(_lowLabel);
            _canvas.AddChild(_sliderCanvas);

            TryRefreshAll();
        }

        /// <summary>
        /// Collapses the Canvas hiding the sections while preserving their state.
        /// </summary>
        private void CollapseCanvas()
        {
            _canvas.Height = CANVAS_HEIGHT_COLLAPSED;
            _toggleButton.Text = "\u25BC Momentum Scoreboard";

            _canvas.RemoveChild(_scoreCanvas);
            _canvas.RemoveChild(_barCanvas);
            _canvas.RemoveChild(_highLabel);
            _canvas.RemoveChild(_chartCanvas);
            _canvas.RemoveChild(_lowLabel);
            _canvas.RemoveChild(_sliderCanvas);
        }

        // ── Score Section ───────────────────────────────────────────

        /// <summary>
        /// Creates the scoreboard section with bulls/bears percentages.
        /// </summary>
        /// <param name="topOffset">Starting Y position.</param>
        /// <returns>Y position after this section.</returns>
        private double CreateScoreSection(double topOffset)
        {
            double availableWidth = CanvasWidth - 2 * PADDING;

            _scoreCanvas = new Canvas
            {
                Width = availableWidth,
                Height = SCORE_HEIGHT,
                Left = PADDING,
                Top = topOffset
            };

            // Bulls percentage (left)
            _bullsPctText = new TextBlock
            {
                Text = "50%",
                ForegroundColor = BullishColor,
                FontSize = FontSize + 4,
                Left = 0,
                Top = 0
            };
            _scoreCanvas.AddChild(_bullsPctText);

            // BULLS label
            _bullsLabel = new TextBlock
            {
                Text = "BULLS",
                ForegroundColor = Color.FromArgb(180, 180, 180, 180),
                FontSize = FontSize - 2,
                Left = 0,
                Top = 28
            };
            _scoreCanvas.AddChild(_bullsLabel);

            // Bears percentage (right)
            _bearsPctText = new TextBlock
            {
                Text = "50%",
                ForegroundColor = BearishColor,
                FontSize = FontSize + 4,
                Left = availableWidth - 50,
                Top = 0
            };
            _scoreCanvas.AddChild(_bearsPctText);

            // BEARS label
            _bearsLabel = new TextBlock
            {
                Text = "BEARS",
                ForegroundColor = Color.FromArgb(180, 180, 180, 180),
                FontSize = FontSize - 2,
                Left = availableWidth - 50,
                Top = 28
            };
            _scoreCanvas.AddChild(_bearsLabel);

            return topOffset + SCORE_HEIGHT + PADDING;
        }

        // ── Bar Section ─────────────────────────────────────────────

        /// <summary>
        /// Creates the proportional bulls/bears bar.
        /// </summary>
        /// <param name="topOffset">Starting Y position.</param>
        /// <returns>Y position after this section.</returns>
        private double CreateBarSection(double topOffset)
        {
            double availableWidth = CanvasWidth - 2 * PADDING;

            _barCanvas = new Canvas
            {
                Width = availableWidth,
                Height = BAR_HEIGHT,
                Left = PADDING,
                Top = topOffset
            };

            _bullsBarRect = new Rectangle
            {
                Width = availableWidth / 2,
                Height = BAR_HEIGHT,
                FillColor = BullishColor,
                Left = 0,
                Top = 0
            };
            _barCanvas.AddChild(_bullsBarRect);

            _bearsBarRect = new Rectangle
            {
                Width = availableWidth / 2,
                Height = BAR_HEIGHT,
                FillColor = BearishColor,
                Left = availableWidth / 2,
                Top = 0
            };
            _barCanvas.AddChild(_bearsBarRect);

            return topOffset + BAR_HEIGHT + PADDING;
        }

        // ── Chart Section ───────────────────────────────────────────

        /// <summary>
        /// Creates the chart area with background, High/Low labels, and grid lines.
        /// </summary>
        /// <param name="topOffset">Starting Y position.</param>
        /// <returns>Y position after this section.</returns>
        private double CreateChartSection(double topOffset)
        {
            double chartWidth = CanvasWidth - 2 * PADDING;

            // High label
            _highLabel = new TextBlock
            {
                Text = "High",
                ForegroundColor = Color.FromArgb(120, 180, 180, 180),
                FontSize = FontSize - 3,
                Left = PADDING,
                Top = topOffset - 2
            };

            _chartCanvas = new Canvas
            {
                Width = chartWidth,
                Height = CHART_HEIGHT,
                Left = PADDING,
                Top = topOffset + 12
            };

            // Dark background
            Rectangle chartBg = new Rectangle
            {
                Width = chartWidth,
                Height = CHART_HEIGHT,
                FillColor = Color.FromArgb(40, 30, 30, 30),
                StrokeColor = Color.FromArgb(80, 80, 80, 80),
                StrokeThickness = 1
            };
            _chartCanvas.AddChild(chartBg);

            // Horizontal grid lines (25%, 50%, 75%)
            Color gridColor = Color.FromArgb(40, 100, 100, 100);
            for (int i = 1; i <= 3; i++)
            {
                double gridY = CHART_HEIGHT * i / 4.0;
                Rectangle gridLine = new Rectangle
                {
                    Width = chartWidth,
                    Height = 1,
                    FillColor = gridColor,
                    Left = 0,
                    Top = gridY
                };
                _chartCanvas.AddChild(gridLine);
            }

            // Low label
            _lowLabel = new TextBlock
            {
                Text = "Low",
                ForegroundColor = Color.FromArgb(120, 180, 180, 180),
                FontSize = FontSize - 3,
                Left = PADDING,
                Top = topOffset + 12 + CHART_HEIGHT + 2
            };

            return topOffset + 12 + CHART_HEIGHT + 16 + PADDING;
        }

        // \u2500\u2500 Bar Selector \u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500

        private const int BTN_SIZE = 26;

        /// <summary>
        /// Creates the [−] / count / [+] selector to adjust the bar count.
        /// </summary>
        /// <param name="topOffset">Starting Y position.</param>
        /// <returns>Y position after this section.</returns>
        private double CreateSliderSection(double topOffset)
        {
            double availableWidth = CanvasWidth - 2 * PADDING;

            _sliderCanvas = new Canvas
            {
                Width = availableWidth,
                Height = SLIDER_HEIGHT,
                Left = PADDING,
                Top = topOffset
            };

            // Label "Lookback Window"
            TextBlock lookbackLabel = new TextBlock
            {
                Text = "Lookback Window",
                ForegroundColor = Color.FromArgb(180, 180, 180, 180),
                FontSize = FontSize - 2,
                Left = 0,
                Top = 2
            };
            _sliderCanvas.AddChild(lookbackLabel);

            // [−] button
            _minusButton = new Button
            {
                Text = "\u2212",
                Width = BTN_SIZE,
                Height = BTN_SIZE,
                BackgroundColor = Color.FromArgb(120, 60, 60, 60),
                ForegroundColor = TextColor,
                FontSize = FontSize,
                Margin = new Thickness(0, 22, 0, 0)
            };
            _minusButton.Click += OnMinusClick;
            _sliderCanvas.AddChild(_minusButton);

            // Bar counter
            _barsCountText = new TextBlock
            {
                Text = $"{_currentBars} bars",
                ForegroundColor = TextColor,
                FontSize = FontSize - 1,
                Left = BTN_SIZE + 6,
                Top = 27
            };
            _sliderCanvas.AddChild(_barsCountText);

            // [+] button
            _plusButton = new Button
            {
                Text = "+",
                Width = BTN_SIZE,
                Height = BTN_SIZE,
                BackgroundColor = Color.FromArgb(120, 60, 60, 60),
                ForegroundColor = TextColor,
                FontSize = FontSize,
                Margin = new Thickness(availableWidth - BTN_SIZE, 22, 0, 0)
            };
            _plusButton.Click += OnPlusClick;
            _sliderCanvas.AddChild(_plusButton);

            return topOffset + SLIDER_HEIGHT + PADDING;
        }

        /// <summary>
        /// Decreases the bar count by 1 (minimum 1).
        /// </summary>
        private void OnMinusClick(ButtonClickEventArgs _)
        {
            if (_currentBars <= 1) return;
            _currentBars--;
            _barsCountText.Text = $"{_currentBars} bars";
            TryRefreshAll();
        }

        /// <summary>
        /// Increases the bar count by 1 (maximum 500).
        /// </summary>
        private void OnPlusClick(ButtonClickEventArgs _)
        {
            if (_currentBars >= 500) return;
            _currentBars++;
            _barsCountText.Text = $"{_currentBars} bars";
            TryRefreshAll();
        }

        // ── Update Scoreboard ───────────────────────────────────────

        /// <summary>
        /// Updates the percentage text blocks and the widths of the proportional bars.
        /// </summary>
        /// <param name="result">Momentum calculation result.</param>
        internal void UpdateScoreboard(MomentumResult result)
        {
            double availableWidth = CanvasWidth - 2 * PADDING;

            double bullPct = result.BullishPct;
            double bearPct = result.BearishPct;

            _bullsPctText.Text = Math.Round(bullPct, 0) + "%";
            _bearsPctText.Text = Math.Round(bearPct, 0) + "%";

            double bullWidth = availableWidth * bullPct / 100.0;
            double bearWidth = availableWidth - bullWidth;

            _bullsBarRect.Width = bullWidth;
            _bearsBarRect.Width = bearWidth;
            _bearsBarRect.Left = bullWidth;
        }

        // ── Redraw Zigzag ───────────────────────────────────────────

        /// <summary>
        /// Removes old zigzag segments, normalises waypoint coordinates,
        /// and draws new segments inside the chart canvas.
        /// </summary>
        /// <param name="waypoints">List of zigzag points from the calculator.</param>
        internal void RedrawZigzag(List<ZigzagPoint> waypoints)
        {
            // 1. Remove old segments
            foreach (ControlBase ln in _zigzagLines)
                _chartCanvas.RemoveChild(ln);
            _zigzagLines.Clear();

            if (waypoints == null || waypoints.Count < 2)
                return;

            // 2. Compute Y bounds
            double minRawY = waypoints[0].RawY;
            double maxRawY = waypoints[0].RawY;
            for (int j = 1; j < waypoints.Count; j++)
            {
                if (waypoints[j].RawY < minRawY) minRawY = waypoints[j].RawY;
                if (waypoints[j].RawY > maxRawY) maxRawY = waypoints[j].RawY;
            }

            double chartWidth = CanvasWidth - 2 * PADDING;
            double rangeY = maxRawY - minRawY;

            // 3. Normalise and draw
            for (int j = 1; j < waypoints.Count; j++)
            {
                double x1 = chartWidth * (j - 1) / (waypoints.Count - 1);
                double x2 = chartWidth * j / (waypoints.Count - 1);

                double y1;
                double y2;

                if (rangeY <= 0.0)
                {
                    // All at centre when range is flat
                    y1 = CHART_HEIGHT / 2.0;
                    y2 = CHART_HEIGHT / 2.0;
                }
                else
                {
                    // Inverted: high rawY = low screenY (top of canvas)
                    y1 = 2.0 + (CHART_HEIGHT - 4.0) * (1.0 - (waypoints[j - 1].RawY - minRawY) / rangeY);
                    y2 = 2.0 + (CHART_HEIGHT - 4.0) * (1.0 - (waypoints[j].RawY - minRawY) / rangeY);
                }

                // Skip zero-length segments
                double dy = Math.Abs(y2 - y1);
                double dx = Math.Abs(x2 - x1);
                if (dy < 0.5 && dx < 0.5)
                    continue;

                // Colour based on segment direction
                bool goingUp = waypoints[j].RawY > waypoints[j - 1].RawY;
                Color color = goingUp ? BullishColor : BearishColor;

                Line line = new Line
                {
                    X1 = x1,
                    Y1 = y1,
                    X2 = x2,
                    Y2 = y2,
                    StrokeColor = color,
                    StrokeThickness = SegmentThickness
                };
                _chartCanvas.AddChild(line);
                _zigzagLines.Add(line);
            }
        }
    }
}
