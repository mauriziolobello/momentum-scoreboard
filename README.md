# Momentum Scoreboard

A cTrader overlay indicator that measures and visualises the **aggregated momentum** of the last N candles by decomposing each bar into its three structural components — lower wick, body, and upper wick — and classifying every pip as either bullish or bearish.

---

## Preview

```
┌────────────────────────────────────────┐
│ ▲ Momentum Scoreboard                  │  ← click to collapse
├────────────────────────────────────────┤
│  76%  BULLS        BEARS  24%          │
│  [████████████████████░░░░░░░░░░░░░░]  │
├────────────────────────────────────────┤
│ High                                   │
│ ┌──────────────────────────────────┐   │
│ │      /\       /\                 │   │
│ │     /  \     /  \                │   │
│ │    /    \___/    \___            │   │
│ └──────────────────────────────────┘   │
│ Low                                    │
├────────────────────────────────────────┤
│ Lookback Window  [−]  20 bars  [+]     │
└────────────────────────────────────────┘
```

---

## How It Works

### Bar Decomposition

Each candle is split into three parts, each assigned a direction:

| Part        | Direction        | Length                        |
|-------------|------------------|-------------------------------|
| Lower wick  | ↑ Bullish        | `Min(Open, Close) − Low`      |
| Bull body   | ↑ Bullish        | `Max(0, Close − Open)`        |
| Bear body   | ↓ Bearish        | `Max(0, Open − Close)`        |
| Upper wick  | ↓ Bearish        | `High − Max(Open, Close)`     |

### Aggregate Score

Over the selected lookback window of N bars:

```
bullish_pct = (Σ lower_wicks + Σ bull_bodies) / Σ ranges × 100
bearish_pct = 100 − bullish_pct
```

Bars with zero range (flat doji) are excluded from the calculation.

### Zigzag Chart

The indicator draws a cumulative zigzag inside the Canvas panel. For each candle, three waypoints are added:

1. **+lower_wick** (always bullish, green)
2. **+body_net** (green if Close > Open, red if Open > Close)
3. **−upper_wick** (always bearish, red)

The zigzag is normalised to fit the chart area and redrawn on every tick.

---

## Features

- **Floating Canvas panel** — overlay on the main chart, no sub-pane
- **Collapsible** — toggle button to expand or collapse the panel
- **Real-time** — updates on every tick, including the forming bar
- **Adjustable lookback** — `[−]` / `[+]` buttons to change the bar count from 1 to 500
- **Fully configurable** — colours, font size, Canvas position, opacity, and more
- **8 Canvas positions** — TopLeft, TopCenter, TopRight, LeftCenter, RightCenter, BottomLeft, BottomCenter, BottomRight

---

## Parameters

### General

| Parameter     | Default | Range  | Description                    |
|---------------|---------|--------|--------------------------------|
| Initial Bars  | 20      | 1–500  | Starting lookback window size  |

### Canvas

| Parameter          | Default  | Range   | Description                         |
|--------------------|----------|---------|-------------------------------------|
| Canvas Position    | TopRight | —       | Panel position on the chart         |
| Canvas Width       | 300      | 200–600 | Panel width in pixels               |
| Canvas Margin      | 10       | 0–50    | Distance from the chart edge (px)   |
| Background Color   | Black    | —       | Panel background colour             |
| Background Opacity | 85       | 0–100   | 0 = transparent, 100 = opaque       |
| Text Color         | White    | —       | Text colour                         |
| Font Size          | 11       | 8–16    | Font size for all panel text        |

### Chart

| Parameter         | Default | Range | Description                    |
|-------------------|---------|-------|--------------------------------|
| Bullish Color     | Lime    | —     | Colour of bullish zigzag lines |
| Bearish Color     | Red     | —     | Colour of bearish zigzag lines |
| Segment Thickness | 1       | 1–5   | Zigzag line thickness (px)     |

---

## Installation

1. Copy all `.cs` files into your cTrader algo sources folder, or open the `.csproj` in [cTrader Automate](https://help.ctrader.com/ctrader-algo/).
2. Build the project.
3. Add the indicator to any chart from the Indicators panel.

**Requirements:**
- cTrader with Algo (Automate) support
- .NET 6

---

## Project Structure

```
Momentum Scoreboard/
├── Momentum Scoreboard.cs            # Main indicator class (partial)
├── MomentumScoreboard.Parameters.cs  # All [Parameter] declarations (partial)
├── MomentumScoreboard.Canvas.cs      # Canvas layout, toggle, scoreboard, zigzag rendering
├── MomentumData.cs                   # MomentumResult and ZigzagPoint data models
└── MomentumCalculator.cs             # Momentum and zigzag calculation logic
```

---

## License

This project is released under the [MIT License](LICENSE).

---

## Disclaimer

**This software is provided for educational and informational purposes only.**

The Momentum Scoreboard indicator is a technical analysis tool. It does not constitute financial advice, investment advice, trading advice, or any other type of advice. The author makes no representations or warranties of any kind, express or implied, about the completeness, accuracy, reliability, suitability, or availability of this software for any purpose.

**Trading financial instruments involves substantial risk of loss and is not suitable for every investor.** Past performance is not indicative of future results. You should never trade with money you cannot afford to lose.

The author shall not be held liable for any losses, damages, or consequences — direct, indirect, incidental, or otherwise — arising from the use or misuse of this indicator or from reliance on any information provided herein.

**Use this software entirely at your own risk.**
