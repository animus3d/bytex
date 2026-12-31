#!/bin/sh
set -eu
from=examples/community/animus3d-flow-gap
catalog=flow-gap-data/catalog
test -f "$from/strategy.json" || { echo "Run from the Bytex repository root." >&2; exit 1; }
if [ -e "$catalog" ]; then
  echo "Move the existing flow-gap-data/catalog aside before importing a fresh copy." >&2
  exit 1
fi
python3 "$from/archive.py"
dotnet build src/Bytex.Cli --verbosity quiet
bytex() { dotnet run --no-build --project src/Bytex.Cli -- "$@"; }
bytex catalog add-instrument --path "$catalog" --file "$from/instrument.json"
bytex catalog import-csv --path "$catalog" --file flow-gap-data/bars.csv \
  --kind bars --instrument bx-market:v2/SIM/BTCUSDT \
  --candle-series bx-candle:v2/SIM/BTCUSDT/hour/1/last/provider \
  --timestamp-format unix_ms
bytex catalog check --path "$catalog"
bytex documents validate --document "$from/strategy.json" --catalog "$catalog"
bytex backtest --config "$from/backtest.json"
python3 "$from/scenarios.py"
bytex backtest --config flow-gap-data/scenarios.json
