## Architectural Principles

### Class Organisation

1. **Separate Classes per Entity**
   - Each entity has its own dedicated class
   - One file per class
   - Promotes testability, maintainability and separation of concerns

2. **Partial Class only for the Main Class**
   - The indicator class may be split into partial classes

3. **Do not use Partial Classes for additional entities**

This approach:
- Eliminates code duplication
- Makes adding new formations easier
- Maintains visual consistency across similar formations

### Namespaces

1. **Main Class in `cAlgo`**
   - If you create additional classes (beyond the indicator class), define a namespace separate from `cAlgo` (required by cTrader)
   - All additional classes will use the new namespace
   - This separates domain logic from the cTrader framework
   - Import with `using <namespace>;` in files that need it

### SOLID Principles

The project strictly follows the SOLID principles:

1. **Single Responsibility Principle (SRP)**
2. **Open/Closed Principle**
3. **Liskov Substitution Principle**
4. **Interface Segregation Principle**
5. **Dependency Inversion Principle**

#### DIP in cTrader: do not inject `Robot` into service classes

**FUNDAMENTAL RULE**: Never pass the entire `Robot` instance to service classes (managers, calculators, chart managers, etc.). `Robot` is a God-object with dozens of responsibilities. Depending on it violates DIP and makes classes untestable.

**Correct pattern — inject only what is needed:**

```csharp
// ❌ WRONG: dependency on the entire Robot instance
public class MyManager
{
    private readonly Robot _robot;
    public MyManager(Robot robot) { _robot = robot; }

    // uses _robot.Symbol.Bid, _robot.ModifyPosition(), _robot.Chart, ...
}

// ✅ CORRECT: specific and minimal dependencies
public class MyManager
{
    private readonly Symbol _symbol;           // for Bid/Ask/PipSize
    private readonly ITradeExecutor _executor; // for ModifyPosition
    private readonly Chart _chart;             // for chart operations

    public MyManager(Symbol symbol, ITradeExecutor executor, Chart chart) { ... }
}
```

**Practical guidelines:**

| Need | What to inject |
|---|---|
| Current prices (Bid/Ask) and pips | `Symbol symbol` |
| Drawing on chart | `Chart chart` |
| Bar access | `Bars bars` |
| Modifying broker positions | `ITradeExecutor` (custom interface) |
| Cost calculations (commissions, swap) | `ICostCalculator` (custom interface) |
| Logging | `ILogService` (already present in the project) |

**Adapter for `ModifyPosition`:**

When a manager needs to modify positions, create a thin interface and its adapter — once for the whole project:

```csharp
// Interface (Management/ITradeExecutor.cs)
public interface ITradeExecutor
{
    TradeResult ModifyPosition(Position position, double? stopLoss,
        double? takeProfit, ProtectionType protectionType);
}

// Adapter (Management/RobotTradeExecutor.cs)
internal class RobotTradeExecutor : ITradeExecutor
{
    private readonly Robot _robot;
    internal RobotTradeExecutor(Robot robot) { _robot = robot; }
    public TradeResult ModifyPosition(Position pos, double? sl, double? tp, ProtectionType pt)
        => _robot.ModifyPosition(pos, sl, tp, pt);
}

// In OnStart — the single coupling point with Robot
_myManager = new MyManager(Symbol, new RobotTradeExecutor(this), _logService);
```

**Why it matters:**
- Service classes become testable (mocks of `ITradeExecutor`, `Symbol`, etc. can be passed)
- The coupling point with `Robot` is concentrated in `OnStart`, not scattered throughout the code
- Adding a new implementation (e.g. for backtesting) only requires a new adapter

---

## Coding Rules

### Naming Conventions

- **Private fields:** `_camelCase` (e.g. `_congestionZones`)
- **Public properties:** `PascalCase` (e.g. `CongestionColor`)
- **Methods:** `PascalCase` (e.g. `ProcessBar()`)
- **Parameters:** `PascalCase` in `[Parameter]`, `camelCase` in methods
- **Constants:** `UPPER_CASE` (e.g. `MIN_BARS_IN_CONGESTION`)

### Documentation

- **All methods** must have `/// <summary>` XML documentation
- **Complex parameters** must have detailed descriptions
- **Non-obvious logic** must be commented inline

### Graphic Object Management

**IMPORTANT:** All graphic objects (`Chart.Draw*`) must be tracked.
Provide a parameter that limits the number of candles that show the formation's graphic objects.

```csharp
// ✅ CORRECT
zone.Rectangle = Chart.DrawRectangle(...);

// ❌ WRONG (memory leak)
Chart.DrawRectangle(...);
```

**Mandatory cleanup:**
```csharp
if (zone.Rectangle != null)
{
    Chart.RemoveObject(zone.Rectangle.Name);
    zone.Rectangle = null;
}
```

---

## Versioning

### Semantic Format: `major.minor.fix`

- **major:** Important architectural changes
- **minor:** New features
- **fix:** Bug fixes and minor improvements

### Update Rules

**ALWAYS** update the version when:
- ✅ Adding new features
- ✅ Fixing bugs
- ✅ Changing existing behaviour
- ✅ Adding configurable parameters

**Update the changelog in a separate file named CHANGELOG.md:**
```
/// Changelog:
/// 1.1.0 - Refactoring: RangeFormation base class, unified rendering
/// 1.0.0 - Initial implementation: Congestion and Trading Range
```

---

## Unicode and Logging

### Special Characters

**ALWAYS** use `\uxxxx` escape sequences:

```csharp
// ✅ CORRECT
Print("\u2554\u2550\u2557"); // ╔═╗

// ❌ WRONG (rendering issues)
Print("╔═╗");
```

### Box Drawing Characters

- Top-left: `\u2554` (╔)
- Top-right: `\u2557` (╗)
- Bottom-left: `\u255A` (╚)
- Bottom-right: `\u255D` (╝)
- Horizontal: `\u2550` (═)
- Vertical: `\u2551` (║)

---

## cTrader Specifics

### Platform Constraints

- **AccessRights:** `None` (no file system, no network)
- **LocalStorage:** Available for data persistence
- **No reflection:** Limitations on runtime type inspection

### Best Practices

1. **Avoid `Thread.Sleep()`** → Blocks the UI
2. **Do not remove graphic objects** unless necessary
3. **Track all objects** created dynamically

### Canvas — Collapsible Panel with Custom Chart

#### Available Canvas APIs in cTrader

**Available UI controls:**
- `Canvas` — container with absolute positioning (`Left`, `Top` of children)
- `StackPanel` — flow layout (horizontal/vertical)
- `Button` — click handler
- `TextBlock` — text (`ForegroundColor`, `FontSize`, `Left`, `Top`)
- ~~`Slider`~~ — **DOES NOT EXIST** in the cTrader Canvas API. Use `[−]`/`[+]` Buttons as alternative.
- `Border` — rectangle with border (`BackgroundColor`, `BorderColor`)
- `Rectangle` — shape (`FillColor`, `StrokeColor`, `StrokeThickness`, `Left`, `Top`, `Width`, `Height`)
- `Line` — diagonal segment (`X1`, `Y1`, `X2`, `Y2`, `StrokeColor`, `StrokeThickness`)

**Critical `IndicatorArea` limitation:** it only has `DrawHorizontalLine`, `DrawText`, `DrawIcon`, `DrawStaticText`, `SetYRange`. **It does not have `DrawTrendLine`**. For diagonal segments in a custom panel, use `Line` inside a Canvas (not `IndicatorArea`).

#### Pattern: collapsible Canvas (toggle expand/collapse)

```csharp
// Initialisation (in Initialize())
private Canvas   _canvas;
private Button   _toggleButton;
private bool     _isExpanded = false;

private void InitializeCanvas()
{
    Color bgColor = Color.FromArgb(
        (int)(255 * BackgroundOpacity / 100.0),
        BackgroundColor.R, BackgroundColor.G, BackgroundColor.B);

    _canvas = new Canvas
    {
        Width            = CanvasWidth,
        Height           = CANVAS_HEIGHT_COLLAPSED,
        BackgroundColor  = bgColor,
        IsHitTestVisible = true
    };

    PositionCanvas();  // sets HorizontalAlignment, VerticalAlignment, Margin

    _toggleButton = new Button
    {
        Width           = CanvasWidth - 2 * PADDING,
        Height          = BUTTON_HEIGHT,
        Text            = "\u25BC My Indicator",
        Margin          = new Thickness(PADDING, PADDING, 0, 0),
        BackgroundColor = Color.FromArgb(150, 50, 50, 50),
        ForegroundColor = TextColor
    };
    _toggleButton.Click += OnToggleClick;
    _canvas.AddChild(_toggleButton);

    Chart.AddControl(_canvas);
}

private void OnToggleClick(ButtonClickEventArgs _)
{
    _isExpanded = !_isExpanded;
    if (_isExpanded) ExpandCanvas();
    else             CollapseCanvas();
}

private void ExpandCanvas()
{
    _canvas.Height = CANVAS_HEIGHT_EXPANDED;
    _toggleButton.Text = "\u25B2 My Indicator";
    _canvas.AddChild(_contentPanel);   // add expanded children
    TryRefreshAll();
}

private void CollapseCanvas()
{
    _canvas.Height = CANVAS_HEIGHT_COLLAPSED;
    _toggleButton.Text = "\u25BC My Indicator";
    _canvas.RemoveChild(_contentPanel); // remove children — they remain in memory
}
```

**Pattern notes:**
- Children removed with `RemoveChild` **are not destroyed** — their state persists.
  When re-added with `AddChild`, the data is intact.
- The Canvas uses absolute positioning: direct children use `Left`/`Top` for position.
- `StackPanel` uses `Margin` for spacing between elements (not `Left`/`Top`).
- Cleanup in `OnDestroy()`: `Chart.RemoveControl(_canvas)`.

#### Pattern: Custom chart in Canvas with Line

```csharp
private Canvas             _chartCanvas;
private List<ControlBase>  _chartLines = new();

private void InitializeChartCanvas()
{
    _chartCanvas = new Canvas
    {
        Width  = chartWidth,
        Height = CHART_HEIGHT,
        Left   = PADDING,
        Top    = yOffset
    };

    // Dark background
    _chartCanvas.AddChild(new Rectangle
    {
        Width           = chartWidth, Height = CHART_HEIGHT,
        FillColor       = Color.FromArgb(40, 30, 30, 30),
        StrokeColor     = Color.FromArgb(80, 80, 80, 80),
        StrokeThickness = 1
    });
}

private void RedrawLines(List<(double x1,double y1,double x2,double y2,Color c)> segments)
{
    // Cleanup
    foreach (var ln in _chartLines)
        _chartCanvas.RemoveChild(ln);
    _chartLines.Clear();

    // Redraw
    foreach (var (x1, y1, x2, y2, color) in segments)
    {
        var line = new Line
        {
            X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
            StrokeColor     = color,
            StrokeThickness = 2
        };
        _chartCanvas.AddChild(line);
        _chartLines.Add(line);
    }
}
```

**Fallback if `Line` is not available:** use Bresenham with Rectangle 2×2px:

```csharp
private void DrawLineBresenham(Canvas canvas, int x1, int y1, int x2, int y2, Color color)
{
    int dx = Math.Abs(x2-x1), sx = x1<x2 ? 1 : -1;
    int dy = -Math.Abs(y2-y1), sy = y1<y2 ? 1 : -1;
    int err = dx+dy, x = x1, y = y1;
    while (true)
    {
        canvas.AddChild(new Rectangle
            { Width=2, Height=2, FillColor=color, Left=x-1, Top=y-1 });
        if (x==x2 && y==y2) break;
        int e2 = 2*err;
        if (e2 >= dy) { err += dy; x += sx; }
        if (e2 <= dx) { err += dx; y += sy; }
    }
}
```

#### Canvas and IsOverlay

- `IsOverlay = true` (overlay) → `Chart.AddControl()` adds the Canvas on the main chart.
  The Canvas floats above the candles in the configured corner.
- `IsOverlay = false` (sub-pane) → `Chart.AddControl()` adds the Canvas on the **main chart**,
  not in the sub-pane. The sub-pane only shows the `[Output]` series.
- **Practical conclusion:** if you want a Canvas with a custom chart without interfering with candles,
  use `IsOverlay = true` and position the Canvas in a corner.

---

### ChartArea.SetYRange() — Trade Environment Limitation

**CRITICAL:** `ChartArea.SetYRange()` behaves differently between Algo and Trade:

**Algo environment (Automate):**
- ✅ `ChartArea.SetYRange()` works correctly
- ✅ Dynamic auto-zoom works as expected

**Trade environment:**
- ❌ `ChartArea.SetYRange()` is **silently ignored**
- ❌ All bars are drawn overlapping in the same vertical space
- ❌ Result: unreadable chart with stacked elements

```csharp
// This code works ONLY in Algo environment
ChartArea.SetYRange(bottomY, topY);  // Ignored in Trade!
```

**Solution:**
```csharp
// Disable auto-zoom for Trade environment
[Parameter("Enable Auto Zoom", DefaultValue = false, Group = "Zoom")]
public bool EnableAutoZoom { get; set; }

// Add warning in log
if (EnableAutoZoom)
{
    Print("WARNING: Auto Zoom may not work in Trade environment");
}
```

**Best practices:**
- Default `EnableAutoZoom = false` for Trade compatibility
- Document the limitation in the README
- Add a log warning if auto-zoom is enabled
- User can manually enable auto-zoom if using only the Algo environment

### DrawText — Font Size Control

`Chart.DrawText(...)` returns a `ChartText` object on which `FontSize` can be set:

```csharp
// ✅ Compact pattern: set font size inline
_chart.DrawText(name, "Stop Loss", barIndex, price, Color.OrangeRed).FontSize = 10;

// Explicit equivalent:
ChartText ct = _chart.DrawText(name, "Stop Loss", barIndex, price, Color.OrangeRed);
ct.FontSize = 10;
```

If you are not storing the reference (because you use `RemoveObject(name)` for cleanup), the inline pattern is preferred.

---

### LocalStorage Key Validation

**CRITICAL:** LocalStorage keys have very strict validation rules:

**Allowed characters:**
- ✅ Latin letters (a-z, A-Z)
- ✅ Numbers (0-9)
- ✅ Spaces (but NOT at the beginning or end)

**NOT allowed characters:**
- ❌ Underscore `_`
- ❌ Hyphens `-`
- ❌ Slash `/`
- ❌ Any other special character

```csharp
// ❌ WRONG - Generates validation error
string key = "Footprint_BTCUSD";  // underscore not allowed
string key = "Footprint-BTCUSD";  // hyphen not allowed

// ✅ CORRECT - Use spaces as separators
string key = "Footprint BTCUSD";  // space allowed
string key = "FootprintBTCUSD";   // no separator

// ✅ CORRECT - Sanitise the symbol name
public static string GenerateStorageKey(string symbol)
{
    StringBuilder sanitized = new StringBuilder();
    foreach (char c in symbol)
    {
        if (char.IsLetterOrDigit(c))
            sanitized.Append(c);
    }
    return $"Footprint {sanitized}";  // use space as separator
}
```

**Typical error when the rule is violated:**
```
[Storage] Error saving: Keys may only contain Latin characters,
numbers and spaces. Spaces at the beginning and end of the key are not allowed. (Parameter 'key')
```

**Best practices:**
- Always sanitise symbol names by removing special characters
- Use spaces or no separator in keys
- Test key generation with symbols that contain `/`, `-`, or other special characters

### Bar Index Management

**IMPORTANT:** cTrader periodically re-indexes bars during chart refresh/reload. Bar indices **are NOT stable** over time.

**Fundamental rule:**
- ❌ **DO NOT store** bar indices (`int index`)
- ✅ **Store** bar DateTimes (`DateTime barTime`)

```csharp
// ❌ WRONG - The index may change after refresh
public int MeasuringBarIndex { get; }

// ✅ CORRECT - The DateTime is stable
public DateTime MeasuringBarTime { get; }
```

**When an index is needed**, derive it on demand:
```csharp
int index = Bars.OpenTimes.GetIndexByTime(barTime);
```

This ensures the indicator works correctly even after long periods of execution.

---

## Common Pitfalls

### Memory Leaks

```csharp
// ❌ MEMORY LEAK
for (int i = 0; i < 1000; i++)
{
    Chart.DrawLine(...); // Not tracked!
}

// ✅ CORRECT
private List<ChartObject> _lines = new List<ChartObject>();
_lines.Add(Chart.DrawLine(...));
```

### Index Out of Bounds

```csharp
// ❌ DANGEROUS
int idx = zone.MeasuringBarIndex + 2;
var time = Bars.OpenTimes[idx]; // May crash!

// ✅ SAFE
if (zone.MeasuringBarIndex + 2 < Bars.Count)
{
    var time = Bars.OpenTimes[zone.MeasuringBarIndex + 2];
}
```

### Performance

```csharp
// ❌ SLOW (every tick)
foreach (var zone in AllZones)
{
    Chart.RemoveObject(...);
    Chart.DrawRectangle(...);
}

// ✅ FAST (only when needed)
if (zone.NeedsUpdate)
{
    UpdateRectangle(zone);
}
```

---

## Learned Patterns — After The Wick Bot

This section documents specific cTrader/cAlgo situations discovered during bot development, not documented elsewhere.

### Bar Indexing — Two Different Conventions

**CRITICAL:** cTrader uses **two** different indexing conventions depending on the series type. Confusing them causes silent bugs that are hard to diagnose.

| Context | `[0]` | `[Count-1]` | Notes |
|---|---|---|---|
| `Bars.OpenPrices[i]` (Robot) | **oldest** bar in memory | **forming** bar (most recent) | **Sequential** indices |
| `IndicatorDataSeries[i]` (e.g. ATR, EMA) | **oldest** bar | **most recent** bar | **Sequential** indices |
| Bar index for Chart draw (DrawTrendLine, etc.) | oldest bar | most recent bar | **Sequential** indices |

All three forms use the same sequential convention. `LastValue` = `[Count-1]` on both types.

**Accessing recent bars with `Bars.OpenPrices`:**

```csharp
// [Count-1] = forming bar (current, still open)
// [Count-2] = last completed bar
// [Count-3] = second-to-last, ...
// [0]       = oldest bar in memory

double lastClose = _bars.ClosePrices[_bars.Count - 2];   // ✅ last completed bar
double prevClose = _bars.ClosePrices[_bars.Count - 3];   // ✅ second-to-last

// Bar duration (positive):
TimeSpan barDur = _bars.OpenTimes[_bars.Count - 1] - _bars.OpenTimes[_bars.Count - 2];  // ✅ > 0

// Last 5 completed bars aligned with ema.Result:
for (int i = 1; i <= 5; i++)
{
    double hi     = _bars.HighPrices[_bars.Count - 1 - i];   // ✅ i bars ago
    int    emaIdx = _ema.Result.Count - 1 - i;                // ✅ same bar
}
```

**`Last(k)`:** `_bars.Last(0)` = last completed bar (= `_bars.ClosePrices[_bars.Count - 2]`, not `[Count-1]`). It is an alternative access API, not equivalent to direct indexing.

**`IndicatorDataSeries` (e.g. ATR, EMA) — same sequential convention:**

```csharp
// ❌ WRONG — reads the 5 OLDEST bars (all NaN if ATR not yet warmed up)
for (int i = 0; i < 5; i++)
    sum += atr.Result[i];

// ✅ CORRECT — reads the 5 MOST RECENT bars
int from = Math.Max(0, atr.Result.Count - 5);
for (int i = from; i < atr.Result.Count; i++)
    sum += atr.Result[i];
```

`LastValue` is equivalent to `[Count-1]` and is safe on both series types.

---

### Bot-Managed SL/TP — Pattern for SL/TP Without Broker

When managing SL/TP on the bot side (tick-by-tick) without setting them on the broker:

```csharp
// SELL: SL above entry, triggered when Ask >= SL
//       TP below entry, triggered when Bid <= TP
// BUY:  SL below entry, triggered when Bid <= SL
//       TP above entry, triggered when Bid >= TP
```

**Why Ask for SELL-SL and Bid for BUY-SL:** the trader pays Ask to close a SELL (buy), pays Bid to close a BUY (sell).

---

### Trailing Stop — Requires Broker SL Before Activation

**PROBLEM:** `ModifyPosition(pos, null, null, null, true)` does not activate the TSL if no broker SL is set — the TSL has no price to start from and remains silently inactive.

**SOLUTION:** Always pass `slPrice` (bot-managed SL price) when activating the TSL:

```csharp
// ✅ CORRECT: sets broker SL AND activates TSL in a single call
_robot.ModifyPosition(position, slPrice, null, ProtectionType.Absolute, true);
```

The TSL starts from the given `slPrice` and follows the price from there.

---

### Breakeven Adjusted for Costs — Full Formula

When moving the SL to "breakeven", `EntryPrice` alone is not enough: a position closed exactly at `EntryPrice` will result in a net loss due to commissions, swap and spread.

**Correct formula:**

```csharp
private double ComputeBreakevenPrice(Position position)
{
    // PipValue is already per unit (not per lot): multiply by the position's units
    double pipValueForPos = symbol.PipValue * position.VolumeInUnits;

    // Monetary costs to recover:
    //   Commissions: position.Commissions is negative → abs × 2 = open + estimated close
    //   Swap: only if negative (cost paid), not if positive (received)
    double commissionCost = Math.Abs(position.Commissions) * 2.0;
    double swapCost       = Math.Max(0.0, -position.Swap);
    double totalMonetary  = commissionCost + swapCost;

    // Convert to price distance, then add spread as buffer
    double costPrice = (pipValueForPos > 0 ? totalMonetary / pipValueForPos * symbol.PipSize : 0.0)
                       + symbol.Spread;

    return position.TradeType == TradeType.Buy
        ? position.EntryPrice + costPrice    // BUY: BE above entry (spread was paid on open)
        : position.EntryPrice - costPrice;   // SELL: BE below entry (spread is paid on close)
}
```

**Notes:**
- `position.Commissions` is already negative in cTrader (it is a cost) — use `Math.Abs`
- `position.Swap` can be positive (received) or negative (paid) — count only the negative part
- `symbol.PipValue` is **per unit** (not per lot): do not divide by `LotSize`; multiply directly by `VolumeInUnits`
- Add `symbol.Spread` as a buffer for execution at close

---

### Position Label with Timeframe

Including the timeframe in the open position label makes it immediately identifiable which monitor opened the trade in cTrader:

```csharp
// ✅ Example: "ATW_H1", "ATW_M15"
_label = "ATW_" + timeframeName;
_executor.ExecuteMarketOrder(tradeType, symbolName, volumeInUnits, _label);
```

The `timeframeName` is passed to the `WickTradeManager` constructor from the Robot's `OnStart`.

---

### Graphic Drawing — Blocked in Optimisation Mode

`Chart.DrawHorizontalLine()` and other graphic methods block execution during optimisation (silent crash or freeze). ALWAYS protect with:

```csharp
private bool CanDrawThings()
    => EnableVisuals && RunningMode != RunningMode.Optimization;

// In every drawing method:
if (!_canDraw) return;
```

Pass the `canDraw` flag to renderer constructors (e.g. `WickChartRenderer`) so `Draw()` methods become no-ops during optimisation.

---

### Event-Driven Per-Bar Cooldown — Pattern to Prevent Immediate Re-entries

After a position is closed, prevent new entries on the same candle via event:

```csharp
// On IPositionTracker
event Action? PositionCleared;

// In ClearPosition():
PositionCleared?.Invoke();

// In TimeframeMonitor:
_positionTracker.PositionCleared += () => _blockedThisBar = true;
// In OnBarOpened: _blockedThisBar = false;
// In OnTick: if (_blockedThisBar) return;
```

This approach is superior to polling or shared flags because each monitor manages its state independently.

---

## References

- [cAlgo API Reference](https://help.ctrader.com/ctrader-algo/api-reference/)
- [cTrader API Documentation](https://help.ctrader.com/ctrader-algo/)
- [SOLID Principles](https://en.wikipedia.org/wiki/SOLID)
- [C# Coding Conventions](https://docs.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions)

---