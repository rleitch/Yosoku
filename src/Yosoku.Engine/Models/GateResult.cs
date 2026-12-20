namespace Yosoku.Engine.Models;

/// <summary>
/// Result of running the gate stage on a single company.
/// </summary>
public sealed record GateResult(string Symbol, bool Passed, IReadOnlyList<string> FailedGates);
