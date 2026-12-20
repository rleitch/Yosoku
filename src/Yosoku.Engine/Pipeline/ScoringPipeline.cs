using Yosoku.Engine.Gates;
using Yosoku.Engine.Models;

namespace Yosoku.Engine.Pipeline;

/// <summary>
/// Scoring pipeline implementation.
/// </summary>
public class ScoringPipeline : IScoringPipeline
{
    private readonly ScoringOptions _options;

    public ScoringPipeline(ScoringOptions? options = null)
    {
        _options = options ?? new ScoringOptions();
    }

    public IReadOnlyList<GateResult> Gate(IReadOnlyList<CompanyDataset> companies)
    {
        return companies.Select(c => GateEvaluator.Evaluate(c, _options)).ToList();
    }

    public IReadOnlyList<FactorSet> ComputeFactors(IReadOnlyList<CompanyDataset> companies)
    {
        throw new NotImplementedException();
    }

    public IReadOnlyList<RankedCompany> Rank(IReadOnlyList<CompanyDataset> companies)
    {
        throw new NotImplementedException();
    }
}
