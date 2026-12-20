namespace Yosoku.Engine.Models;

/// <summary>
/// Computed factors for a company that passed the gate stage.
/// </summary>
public sealed record FactorSet(
    string Symbol,
    IReadOnlyDictionary<string, decimal?> Factors,
    IReadOnlyList<string> DataQualityFlags);
