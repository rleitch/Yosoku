namespace Yosoku.Engine.Models;

/// <summary>
/// Final ranked output after all scoring stages.
/// </summary>
public sealed record RankedCompany(
    int Rank,
    string Symbol,
    string? Name,
    decimal Score,
    IReadOnlyDictionary<string, decimal> PillarPercentiles,
    GateResult? Gate,
    IReadOnlyList<string> Flags);
