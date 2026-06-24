# Momentum Scoreboard — Implementation Plan

## 1. Goal and Behaviour

`IsOverlay = true` indicator that displays, on a floating Canvas panel, the aggregated momentum
of the last N candles by decomposing each bar into 3 parts (lower wick,
body, upper wick) and classifying each as bullish or bearish.

**The Canvas is the only output area.** No separate sub-pane, no
`Chart.DrawTrendLine` on the main chart. Everything is self-contained in the
floating panel.

---

## 2. Canvas Layout (visual structure)

```
┌────────────────────────────────────────┐
│ [▲ Momentum Scoreboard]                │  ← toggle button (collapsed: ▼)
├────────────────────────────────────────┤
│  76%  BULLS        BEARS  24%          │  ← scoreboard text
│  [██████████████████████░░░░░░░░░░░░]  │  ← proportional green|red bar
├────────────────────────────────────────┤
│ High                                   │  ← "High" label top-left
│ ┌──────────────────────────────────┐   │
│ │      /\       /\                 │   │  ← chart area with coloured zigzag
│ │     /  \     /  \                │   │     green = up (bullish)
│ │    /    \___/    \___            │   │     red   = down (bearish)
│ └──────────────────────────────────┘   │
│ Low                                    │  ← "Low" label bottom-left
├────────────────────────────────────────┤
│ Lookback Window [−] 20 bars [+]        │  ← bar selector
└────────────────────────────────────────┘
```

---

## 3. Momentum Calculation

### Per-candle decomposition

| Part          | Direction      | Length                                |
|---------------|----------------|---------------------------------------|
| Lower wick    | UP (bullish)   | `Min(Open,Close) − Low`               |
| Body bull     | UP (bullish)   | `Max(0, Close − Open)`                |
| Body bear     | DOWN (bearish) | `Max(0, Open − Close)`                |
| Upper wick    | DOWN (bearish) | `High − Max(Open,Close)`              |

### Aggregate over N bars

```
total_range      = Σ (High[i] − Low[i])          [only bars with range > 0]
total_lower_wick = Σ (Min(Open[i],Close[i]) − Low[i])
total_bull_body  = Σ Max(0, Close[i] − Open[i])
total_upper_wick = Σ (High[i] − Max(Open[i],Close[i]))
total_bear_body  = Σ Max(0, Open[i] − Close[i])

bullish_pct = (total_lower_wick + total_bull_body) / total_range × 100
bearish_pct = (total_upper_wick + total_bear_body) / total_range × 100
```

`bullish_pct + bearish_pct = 100%` by construction.

### Zigzag: waypoint generation

For each bar i in the range `[Count − N, Count − 1]`:

```
lower_wick = Min(Open[i], Close[i]) − Low[i]
body_net   = Close[i] − Open[i]     [positive = bullish, negative = bearish]
upper_wick = High[i] − Max(Open[i], Close[i])

Waypoint A: startY (unchanged from previous candle)
Waypoint B: A + lower_wick   [UP, green  — even if lower_wick = 0]
Waypoint C: B + body_net     [UP=green, DOWN=red  — even if body = 0]
Waypoint D: C − upper_wick   [DOWN, red — even if upper_wick = 0]
```

Point D of bar i coincides with point A of bar i+1. The continuous sequence
of points forms the connected zigzag.

**Initial anchor Y:** 0. Y values are in price units. They are not real prices —
they are logical coordinates that are then normalised to pixels in the Canvas.

---

## 4. cTrader Architecture

### Choice: IsOverlay = true, everything in Canvas

- **No sub-pane** (`IsOverlay = true`)
- **No `Chart.DrawTrendLine`** on the main chart
- The zigzag is drawn INSIDE the Canvas using `Line` controls
  (or `Rectangle` as fallback)

### `Line` control in cTrader Canvas

The cTrader documentation references a `Line` control for Canvas with WPF-style properties:

```csharp
var segment = new Line
{
    X1 = x1,            // pixel coordinates in the Canvas (absolute)
    Y1 = y1,
    X2 = x2,
    Y2 = y2,
    StrokeColor = color,
    StrokeThickness = 2
};
_chartCanvas.AddChild(segment);
```

**Fallback:** If `Line` is not available, use the Bresenham algorithm
with `Rectangle` 2×2 px along the diagonal path.

---

## 5. File Structure

```
Momentum Scoreboard/
├── Momentum Scoreboard.cs              ← main class (partial)
├── MomentumScoreboard.Parameters.cs   ← parameters (partial)
├── MomentumScoreboard.Canvas.cs       ← Canvas: layout, toggle, scoreboard, zigzag drawing
├── MomentumData.cs                    ← namespace MomentumScoreboard — data models
└── MomentumCalculator.cs              ← namespace MomentumScoreboard — calculations
```

**Namespaces:**
- Main class: `cAlgo.Indicators`
- Supporting classes: `MomentumScoreboard`

---

## 6. Data Model (`MomentumData.cs`)

```csharp
namespace MomentumScoreboard
{
    internal class MomentumResult
    {
        public double BullishPct { get; set; }
        public double BearishPct { get; set; }
        public bool   IsValid    { get; set; }
    }

    internal class ZigzagPoint
    {
        public double RawY      { get; set; }  // cumulative value in price units
        public bool   IsBullish { get; set; }  // true = segment ARRIVING here is bullish
    }
}
```

---

## 7. Calculator (`MomentumCalculator.cs`)

```csharp
namespace MomentumScoreboard
{
    internal class MomentumCalculator
    {
        private readonly Bars _bars;

        internal MomentumCalculator(Bars bars) => _bars = bars;

        internal MomentumResult Calculate(int barCount) { ... }

        /// <summary>
        /// Generates (barCount × 3 + 1) zigzag waypoints.
        /// RawY grows (bullish) or shrinks (bearish).
        /// </summary>
        internal List<ZigzagPoint> GenerateZigzag(int barCount) { ... }
    }
}
```

---

## 8. Canvas — Control Structure

### Main Canvas `_canvas`

```
_canvas (Canvas, dark opaque background)
├── _toggleButton (Button)               — always visible
│   text "▼ Momentum Scoreboard" / "▲ Momentum Scoreboard"
└── [expanded content — added/removed on toggle]
    ├── _scoreCanvas (Canvas, H=50px)
    │   ├── _bullsPctText  (TextBlock, green, large font)
    │   ├── _bullsLabel    (TextBlock, grey, "BULLS")
    │   ├── _bearsLabel    (TextBlock, grey, "BEARS")
    │   └── _bearsPctText  (TextBlock, red, large font)
    ├── _barCanvas (Canvas, fixed height ≈ 12px)
    │   ├── _bullsBarRect (Rectangle, green, proportional width)
    │   └── _bearsBarRect (Rectangle, red, proportional width)
    ├── _highLabel  (TextBlock, "High", small, grey)
    ├── _chartCanvas (Canvas, chart area with zigzag)
    │   ├── _chartBg     (Rectangle, dark background)
    │   ├── grid lines   (Rectangle thin, grey)
    │   └── zigzag lines (Line × n — managed dynamically)
    ├── _lowLabel   (TextBlock, "Low", small, grey)
    └── _sliderCanvas (Canvas, H=50px)
        ├── _lookbackLabel (TextBlock, "Lookback Window")
        ├── _minusButton   (Button, "−", W=26px, H=26px)
        ├── _barsCountText (TextBlock, "20 bars")
        └── _plusButton    (Button, "+", W=26px, H=26px)
```

### Canvas dimensions (fixed or parameterised)

| Element           | Typical size                  |
|-------------------|-------------------------------|
| Canvas width      | 300 px (parameter)            |
| Toggle button     | H=30px, W=canvas_width-2*PAD  |
| Scoreboard area   | H=50px                        |
| % bar             | H=12px                        |
| Chart area        | H=160px                       |
| Selector area     | H=50px                        |
| Canvas (expanded) | H≈340px                       |
| Canvas (collapsed)| H≈50px                        |

---

## 9. Zigzag Rendering in the Canvas Chart

### Chart pixel coordinates

```
chartLeft  = PADDING
chartTop   = yOffset  (position in canvas after scoreboard)
chartWidth = CanvasWidth - 2 * PADDING
chartHeight = CHART_HEIGHT  (e.g. 160px, excluding labels)
```

### Y normalisation

```
minRawY = min(all zigzag RawY)
maxRawY = max(all zigzag RawY)
range   = maxRawY - minRawY (if 0 → dummy range = 1)

screenY(rawY) = chartTop + chartHeight * (1 - (rawY - minRawY) / range)
              ↑ inverted: high rawY → low screenY (top of canvas = small y)
```

### X normalisation

```
totalPoints = waypoints.Count        // = barCount × 3 + 1
screenX(j)  = chartLeft + chartWidth * j / (totalPoints - 1)
```

### Segment drawing

```csharp
private void RedrawZigzag(List<ZigzagPoint> waypoints)
{
    // 1. Remove previous segments
    foreach (var seg in _zigzagLines)
        _chartCanvas.RemoveChild(seg);
    _zigzagLines.Clear();

    if (waypoints == null || waypoints.Count < 2) return;

    // 2. Normalise coordinates
    var (pixelX, pixelY) = Normalize(waypoints);

    // 3. Draw segments
    for (int j = 1; j < waypoints.Count; j++)
    {
        bool goingUp = waypoints[j].RawY > waypoints[j - 1].RawY;
        Color color  = goingUp ? BullishColor : BearishColor;

        // Skip flat segments (zero length)
        if (Math.Abs(pixelY[j] - pixelY[j-1]) < 0.5 &&
            Math.Abs(pixelX[j] - pixelX[j-1]) < 0.5) continue;

        ControlBase line = CreateSegment(
            pixelX[j-1], pixelY[j-1],
            pixelX[j],   pixelY[j],
            color);

        _chartCanvas.AddChild(line);
        _zigzagLines.Add(line);
    }
}

/// <summary>
/// Creates a segment using Line (if available) or Bresenham fallback.
/// </summary>
private ControlBase CreateSegment(double x1, double y1, double x2, double y2, Color color)
{
    return new Line
    {
        X1 = x1, Y1 = y1,
        X2 = x2, Y2 = y2,
        StrokeColor = color,
        StrokeThickness = SegmentThickness
    };
}
```

### Reference list for cleanup

```csharp
private readonly List<ControlBase> _zigzagLines = new();
```

---

## 10. Bar Selector — Real-time Update

Instead of a `Slider`, a pair of `[−]`/`[+]` buttons is used:

```csharp
private void OnMinusClick(ButtonClickEventArgs _)
{
    if (_currentBars <= 1) return;
    _currentBars--;
    _barsCountText.Text = $"{_currentBars} bars";
    TryRefreshAll();
}

private void OnPlusClick(ButtonClickEventArgs _)
{
    if (_currentBars >= 500) return;
    _currentBars++;
    _barsCountText.Text = $"{_currentBars} bars";
    TryRefreshAll();
}
```

`TryRefreshAll()` recalculates momentum and zigzag, then updates all Canvas controls.
It is also called from `Calculate(index)` on every tick
(only when `index == Bars.Count - 1`). It is a no-op when the Canvas is collapsed.

---

## 11. Toggle Expand / Collapse

```csharp
private void OnToggleClick(ButtonClickEventArgs _)
{
    _isExpanded = !_isExpanded;
    if (_isExpanded)
        ExpandCanvas();
    else
        CollapseCanvas();
}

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
    TryRefreshAll();  // populate data on first expand
}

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
    // Zigzag segments remain in _chartCanvas (not lost)
}
```

---

## 12. Main Class (`Momentum Scoreboard.cs`)

```csharp
[Indicator(AccessRights = AccessRights.None, IsOverlay = true)]
public partial class MomentumScoreboard : Indicator
{
    private MomentumCalculator _calculator;
    private int                _currentBars;

    protected override void Initialize()
    {
        _currentBars = InitialBars;
        _calculator  = new MomentumCalculator(Bars);
        InitializeCanvas();
    }

    public override void Calculate(int index)
    {
        if (index != Bars.Count - 1) return;
        TryRefreshAll();
    }

    internal void TryRefreshAll()
    {
        if (!_isExpanded) return;  // no-op when collapsed

        var result    = _calculator.Calculate(_currentBars);
        var waypoints = _calculator.GenerateZigzag(_currentBars);

        UpdateScoreboard(result);
        RedrawZigzag(waypoints);
    }

    protected override void OnDestroy()
    {
        if (_canvas != null)
            Chart.RemoveControl(_canvas);

        base.OnDestroy();
    }
}
```

---

## 13. Parameters (`MomentumScoreboard.Parameters.cs`)

### Group "General"

| Parameter       | Type  | Default | Range   |
|-----------------|-------|---------|---------|
| `InitialBars`   | int   | 20      | 1–500   |

### Group "Canvas"

| Parameter            | Type          | Default    | Note                                    |
|----------------------|---------------|------------|-----------------------------------------|
| `CanvasPosition`     | CanvasCorner  | TopRight   | TopLeft/TopCenter/TopRight/… (8 values) |
| `CanvasWidth`        | int           | 300        | 200–600                                 |
| `CanvasMargin`       | int           | 10         | 0–50                                    |
| `BackgroundColor`    | Color         | Black      | Canvas background                       |
| `BackgroundOpacity`  | int           | 85         | 0–100                                   |
| `TextColor`          | Color         | White      |                                         |
| `FontSize`           | int           | 11         | 8–16                                    |

### Group "Chart"

| Parameter          | Type  | Default | Note                     |
|--------------------|-------|---------|--------------------------|
| `BullishColor`     | Color | Lime    | Bullish segment colour   |
| `BearishColor`     | Color | Red     | Bearish segment colour   |
| `SegmentThickness` | int   | 1       | 1–5                      |

---

## 14. Graphic Object Cleanup (CLAUDE.md §Graphic Object Management)

- Zigzag segments are stored in `_zigzagLines` (List<ControlBase>).
  They are removed with `_chartCanvas.RemoveChild(seg)` before each redraw.
- The Canvas is removed with `Chart.RemoveControl(_canvas)` in `OnDestroy()`.
- Grid lines and chart labels are added once in `CreateChartSection()`.

---

## 15. Versioning and Changelog

Version: `1.0.0`

File: `CHANGELOG.md`
```
1.0.0 - Initial implementation: 3-part momentum, Canvas with zigzag, lookback bar selector
```

---

## 16. Confirmed Assumptions Summary

| Aspect                      | Decision                                            |
|-----------------------------|-----------------------------------------------------|
| IsOverlay                   | **true** (no sub-pane)                              |
| Zigzag on main chart        | **No** — everything inside the Canvas               |
| Line drawing in Canvas      | `Line` control (X1,Y1,X2,Y2,StrokeColor)            |
| Forming bar included        | **Yes** — tick by tick on current bar               |
| Toggle collapse/expand      | **Yes**                                             |
| Lookback control            | **Yes** — [−]/[+] buttons, real-time update         |
| Zigzag anchor Y             | 0 (cumulative) — normalised to pixels in Canvas     |