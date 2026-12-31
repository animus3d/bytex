# 0014 - Bar-based Vortex ratios

Status: proposed

## Problem

The Vortex ratios compare movement **between** bars to true range over the same transitions. Treating the first bar as a transition from zero invents directional movement and gives different results when the same prices are shifted by a constant.

## Decision

Add a sealed `VortexIndicator` under the `VORTEX` factory key without changing existing indicator contracts. The first bar sets the previous high, low and close. The following `Period` bars supply the first full window. Until then both decimal outputs are zero and `IsInitialized` is false. The factory defaults to 14 transitions. A period of one is meaningful; a zero or negative period is not.

Keep three rolling sums with the same capacity. Inserting one transition evicts the matching movement and range together in constant time. Divide only after summing, never average the per-bar ratios. When the entire range sum is zero, report two zeroes without returning to warm-up. Otherwise the ratios may exceed one.

## Consequences

Each instance needs O(period) memory and one previous bar's price fields. Quotes, trades and scalar updates do not define bar extrema and are rejected rather than silently inventing them. A reset clears both the windows and the predecessor. Factory users can use `HasInputs` for the seed and `IsInitialized` to distinguish a valid zero reading from warm-up.
