"""Create one-factor stress tests and independent calendar windows for the CLI."""
from copy import deepcopy
import json
from pathlib import Path

folder = Path(__file__).resolve().parent
reference = json.loads((folder / "backtest.json").read_text())
runs = []


def scenario(name, **venue):
    run = deepcopy(reference)
    run["engine"]["runId"] = name
    run["venues"][0].update(venue)
    runs.append(run)
    return run


scenario("high-first", barExecution="highFirst")
scenario("low-first", barExecution="lowFirst")
scenario("close-only", barExecution="closeOnly")
for name, changes in [("no-flow-test", {"minGap": -100}), ("no-fit-test", {"minFit": 0})]:
    scenario(name)["strategies"][0]["payload"]["parameterOverrides"] = changes
for year in (2024, 2025, 2026):
    run = scenario(f"jan-nov-{year}")
    run["start"] = f"{year}-01-01T01:00:00Z"
    run["end"] = f"{year}-12-01T00:00:00Z"

Path("flow-gap-data/scenarios.json").write_text(json.dumps(runs, indent=2))
