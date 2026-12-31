# Flow Gap · BTC/USDT · hourly

**Question.** When the close reclaims its short regression line in an established uptrend, does it help to require volume-weighted money flow to be stronger than price momentum? The gap is `MFI(14) − RSI(14)` in oscillator points. It is a filter, not an estimate of order flow. The control runs below remove the gap or the trend-quality filter, one at a time.

## Rules

* Load hourly last-trade bars. Require the 72-close least-squares slope to be positive and R² ≥ 0.40. At a **bar-close cross above** the 12-close regression endpoint, require a gap of at least five points. Staying above the line is not a second entry signal.
* Buy 0.01 BTC at market only when flat. No shorting or pyramiding. The sizing is a fixed quantity, **not** a constant percentage of equity. Entry price, ATR and gaps change the amount at risk.
* The initial stop is 2.5 × ATR(14) below entry. The target is three times the initial risk above entry. No trailing stop. Time out at 96 bars. Cool down for 12 bars after a losing close. Repeat while the document runs; close any remaining position at the end of each backtest.

## Replay from the BYTEX root

Tested on Ubuntu 22.04 x64, SDK 10.0.405, Python 3.12 and BYTEX commit `0cc833dadc17d5e616a2109f1c7f184541184ab8`. Use a clean checkout with this entry present. The importer requires standard-library Python 3, network access to Binance Vision and a fresh `flow-gap-data/catalog` path. No exchange account, API key or external plugins.

```sh
entry=examples/community/animus3d-flow-gap
sh "$entry/replay.sh"
cat flow-gap-data/reports/flow-gap/summary.txt
```

The [script](replay.sh) acquires data, builds the CLI, registers [the simulated pair](instrument.json), imports the catalog, checks coverage, validates the document and runs the baseline plus eight variations. To repeat **only the baseline** on the catalog it just made:

```sh
entry=examples/community/animus3d-flow-gap
dotnet run --project src/Bytex.Cli -- documents validate \
  --document "$entry/strategy.json" --catalog flow-gap-data/catalog
dotnet run --project src/Bytex.Cli -- backtest \
  --config "$entry/backtest.json" --output flow-gap-data/repeat
for f in fills.csv positions.csv; do
  cmp "flow-gap-data/reports/flow-gap/$f" "flow-gap-data/repeat/flow-gap/$f"
done
```

Both comparisons returned identical bytes on the tested build. Wall-clock timestamps and elapsed time in the [original Engine output](result.json) vary between runs; compare trades and balances, not the file hash across runs.

**Data.** [Binance Vision BTCUSDT spot 1h](https://data.binance.vision/?prefix=data/spot/monthly/klines/BTCUSDT/1h/), January 2024 through November 2026, inclusive. `python3 "$entry/archive.py"` retrieves 35 monthly archives and checks each archive against the publisher's `.CHECKSUM`. It verifies contiguous opens, close boundaries, OHLC and volume, handling the 2025 switch from milliseconds to microseconds. Each of the 25,560 completed bars is timestamped at the next hour boundary, from `2024-01-01T01:00Z` to `2026-12-01T00:00Z`. Normalized CSV SHA-256: `11084ff0c1cb8db32628f95fc09a47aee185e74fd86ce6b6b7402f6bdf9b8e92`. No market-data archive is bundled.

**Execution.** SIM cash account: 10,000 USDT and 0 BTC. Maker and taker both 0.10% per fill; no random generator, seed or baseline parameter overrides. Default `OhlcPath` visits the nearer extreme first. Candle-priced market orders use the engine's adverse price estimate; a historical candle is not an order book. The 10% bar participation bound did not clip a fill. See [execution assumptions](../../../docs/concepts/backtesting.md).

## What happened

The continuous baseline had 375 orders, **242 fills, 121 closed positions, 39 winners, 82 losers** and no open position. Ending cash was **10,108.0570968 USDT**, net P&L **108.0570968 USDT** after **200.9501032 USDT** of fees. Maximum drawdown was **240.3077123 USDT (2.32%)**. No strategy faults.

| Scenario | Closed positions | Net USDT | Max drawdown |
|---|---:|---:|---:|
| Baseline | 121 | +108.06 | 2.32% |
| High first | 121 | +108.06 | 2.32% |
| Low first | 121 | +108.06 | 2.32% |
| Close only | 115 | +20.25 | 2.77% |
| No flow threshold (`minGap=-100`) | 217 | −222.23 | 5.26% |
| No fit threshold (`minFit=0`) | 190 | −225.17 | 4.27% |
| Jan–Nov 2024 | 41 | +143.38 | 0.87% |
| Jan–Nov 2025 | 41 | +139.38 | 1.24% |
| Jan–Nov 2026 | 35 | −150.66 | 1.95% |

The three equal-calendar slices each restart with fresh capital and warm-up; they omit December and are **not** additive. See [scenario generation](scenarios.py). Removing either filter increased turnover and fees. That is not evidence of independent predictive power. Close-only execution gave up most of the small gain; 2026 lost money. No inference about future returns or live execution follows from these retrospective checks. Research example only.
