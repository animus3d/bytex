using Bytex.Indicators.Tests.Support;

namespace Bytex.Indicators.Tests;

public class VortexIndicatorTests
{
    [Fact]
    public void The_first_window_and_its_successor_share_exactly_one_transition()
    {
        VortexIndicator vi = new(2);
        vi.Update(Make.Bar(10m, 8m, 9m));
        vi.Update(Make.Bar(12m, 9m, 11m));
        Assert.False(vi.IsInitialized);
        Assert.Equal((0m, 0m), (vi.Positive, vi.Negative));

        vi.Update(Make.Bar(13m, 10m, 12m));
        Assert.True(vi.IsInitialized);
        // (+4, -1, TR 3), (+4, -2, TR 3). Ratios are not bounded by one.
        Assert.Equal((8m / 6m, 3m / 6m), (vi.Positive, vi.Negative));

        vi.Update(Make.Bar(7m, 5m, 6m));
        // The gap down adds (+3, -8, TR 7), not a range of just 7 - 5.
        Assert.Equal((7m / 10m, 10m / 10m), (vi.Positive, vi.Negative));
    }

    [Fact]
    public void A_flat_window_clears_both_lines_then_recovers_across_a_gap()
    {
        VortexIndicator vi = new(1);
        vi.Update(Make.Bar(8m, 5m, 7m));
        vi.Update(Make.Bar(7m, 7m, 7m));
        Assert.True(vi.IsInitialized);
        Assert.Equal((0m, 0m), (vi.Positive, vi.Negative));
        vi.Update(Make.Bar(12m, 11m, 12m));
        Assert.Equal((1m, 4m / 5m), (vi.Positive, vi.Negative));
    }

    [Fact]
    public void Every_transition_matches_a_fresh_window_including_the_previous_close()
    {
        const int period = 5;
        VortexIndicator vi = new(period);
        for (int i = 0; i < Series.Bars.Length; i++)
        {
            vi.Update(Make.Bar(Series.Bars[i]));
            if (i < period)
            {
                continue;
            }

            decimal up = 0m, down = 0m, tr = 0m;
            for (int j = i - period + 1; j <= i; j++)
            {
                var a = Series.Bars[j - 1];
                var b = Series.Bars[j];
                up += Math.Abs(b.High - a.Low);
                down += Math.Abs(b.Low - a.High);
                tr += Math.Max(b.High - b.Low, Math.Max(Math.Abs(b.High - a.Close), Math.Abs(b.Low - a.Close)));
            }

            Assert.Equal((up / tr, down / tr), (vi.Positive, vi.Negative));
        }
    }

    [Fact]
    public void An_invalid_period_or_non_bar_input_cannot_seed_a_window()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new VortexIndicator(0));
        VortexIndicator vi = new();
        Assert.Throws<NotSupportedException>(() => vi.UpdateRaw(42m));
        Assert.Throws<NotSupportedException>(() => vi.Update(Make.Quote(42m, 43m)));
        Assert.Throws<NotSupportedException>(() => vi.Update(Make.Trade(42m)));
        Assert.False(vi.HasInputs);
    }
}
