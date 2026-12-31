using Bytex.Core.Model.Data;

namespace Bytex.Indicators;

/// <summary>
/// Positive and negative Vortex movement divided by true range over the same
/// transitions. The first bar seeds the previous extrema and close only.
/// </summary>
public sealed class VortexIndicator : Indicator
{
    public const int DefaultPeriod = 14;

    private readonly RollingWindow _positive;
    private readonly RollingWindow _negative;
    private readonly RollingWindow _ranges;
    private decimal _previousHigh;
    private decimal _previousLow;
    private decimal _previousClose;

    public VortexIndicator(int period = DefaultPeriod)
        : base($"VORTEX({period})")
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(period, 1);
        _positive = new RollingWindow(period);
        _negative = new RollingWindow(period);
        _ranges = new RollingWindow(period);
    }

    public int Period => _ranges.Capacity;

    public decimal Positive { get; private set; }

    public decimal Negative { get; private set; }

    public override void Update(Bar bar)
    {
        decimal high = bar.High.Value;
        decimal low = bar.Low.Value;
        if (HasInputs)
        {
            decimal range = Math.Max(high, _previousClose) - Math.Min(low, _previousClose);
            _positive.Add(Math.Abs(high - _previousLow));
            _negative.Add(Math.Abs(low - _previousHigh));
            _ranges.Add(range);
            IsInitialized = _ranges.IsFull;
            if (IsInitialized)
            {
                Positive = _ranges.Sum == 0m ? 0m : _positive.Sum / _ranges.Sum;
                Negative = _ranges.Sum == 0m ? 0m : _negative.Sum / _ranges.Sum;
            }
        }

        _previousHigh = high;
        _previousLow = low;
        _previousClose = bar.Close.Value;
        HasInputs = true;
    }

    public override void UpdateRaw(decimal value) =>
        throw new NotSupportedException("Vortex needs the high, low and close of each bar.");

    public override void Reset()
    {
        base.Reset();
        _positive.Clear();
        _negative.Clear();
        _ranges.Clear();
        _previousHigh = _previousLow = _previousClose = 0m;
        Positive = Negative = 0m;
    }
}
