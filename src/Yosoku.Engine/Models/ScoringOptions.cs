namespace Yosoku.Engine.Models;

/// <summary>
/// Configurable options for the scoring pipeline.
/// </summary>
public sealed record ScoringOptions(
    decimal MinMarketCap,
    decimal MaxMarketCap,
    bool SizeNeutralize,
    IReadOnlySet<string> ExcludedSectors,
    int? TopN)
{
    public ScoringOptions()
        : this(
              MinMarketCap: 2_000_000_000m,
              MaxMarketCap: 10_000_000_000m,
              SizeNeutralize: true,
              ExcludedSectors: new HashSet<string> { "Financials", "Real Estate" },
              TopN: null)
    {
    }
}
