using Yosoku.Engine.Models;

namespace Yosoku.Engine.Pipeline;

/// <summary>
/// Three-step scoring pipeline (gates → factors → rank).
/// Rank is intentionally unimplemented in this milestone.
/// </summary>
public interface IScoringPipeline
{
    /// <summary>
    /// Stage 1: run non-compensatory gates on each company.
    /// </summary>
    IReadOnlyList<GateResult> Gate(IReadOnlyList<CompanyDataset> companies);

    /// <summary>
    /// Stage 2: compute factors for companies that passed the gate.
    /// </summary>
    IReadOnlyList<FactorSet> ComputeFactors(IReadOnlyList<CompanyDataset> companies);

    /// <summary>
    /// Stages 1–4: full scoring and ranking.
    /// </summary>
    IReadOnlyList<RankedCompany> Rank(IReadOnlyList<CompanyDataset> companies);
}
