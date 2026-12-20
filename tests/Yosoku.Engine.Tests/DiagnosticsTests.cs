using Yosoku.Engine.Factors;
using Yosoku.Engine.Models;
using Xunit;

namespace Yosoku.Engine.Tests.Diagnostics;

public class UnderInvestmentDiagnosticTests
{
    [Fact]
    public void UnderInvestment_RatioBelow07_TriggerHaircut()
    {
        // Last 3 years capex: 50, 55, 50; D&A: 100, 100, 100 => ratios 0.5, 0.55, 0.5
        var capex = new List<decimal?> { 100, 90, 80, 50, 55, 50 };
        var da = new List<decimal?> { 200, 150, 120, 100, 100, 100 };
        var (haircut, flag) = FactorEngine.UnderInvestmentDiagnostic(capex, da);
        Assert.Equal(0.9m, haircut);
        Assert.NotNull(flag);
        Assert.Contains("haircut", flag!.ToLowerInvariant());
    }

    [Fact]
    public void UnderInvestment_RatioAbove07_NoHaircut()
    {
        var capex = new List<decimal?> { 100, 100, 100, 100, 100, 100 };
        var da = new List<decimal?> { 100, 100, 100, 100, 100, 100 };
        var (haircut, flag) = FactorEngine.UnderInvestmentDiagnostic(capex, da);
        Assert.Equal(1.0m, haircut);
        Assert.Null(flag);
    }

    [Fact]
    public void UnderInvestment_FewerThan3Years_ReturnsNoHaircut()
    {
        var capex = new List<decimal?> { 50, 50 };
        var da = new List<decimal?> { 100, 100 };
        var (haircut, flag) = FactorEngine.UnderInvestmentDiagnostic(capex, da);
        Assert.Equal(1.0m, haircut);
        Assert.Null(flag);
    }

    [Fact]
    public void UnderInvestment_MixedRatio_OneBelow_TriggerHaircut()
    {
        // Ratios: 0.8, 0.9, 0.6 => one below 0.7 triggers
        var capex = new List<decimal?> { 100, 90, 80, 80, 90, 60 };
        var da = new List<decimal?> { 100, 100, 100, 100, 100, 100 };
        var (haircut, flag) = FactorEngine.UnderInvestmentDiagnostic(capex, da);
        Assert.Equal(0.9m, haircut);
        Assert.NotNull(flag);
    }
}

public class TimeBlendTests
{
    [Fact]
    public void TimeBlend_FiveYears_BlendsCorrectly()
    {
        // TTM = 0.25, 5-year avg = (0.2 + 0.2 + 0.2 + 0.2 + 0.2) / 5 = 0.2
        // Blend = 0.5 * 0.25 + 0.5 * 0.2 = 0.225
        var annualValues = new List<decimal?> { 0.2m, 0.2m, 0.2m, 0.2m, 0.2m };
        var result = FactorEngine.TimeBlend(0.25m, annualValues);
        Assert.Equal(0.225m, result);
    }

    [Fact]
    public void TimeBlend_FewerThanFiveYears_ReturnsTtm()
    {
        var annualValues = new List<decimal?> { 0.2m, 0.2m, 0.2m };
        var result = FactorEngine.TimeBlend(0.25m, annualValues);
        Assert.Equal(0.25m, result);
    }

    [Fact]
    public void TimeBlend_NullTtm_ReturnsNull()
    {
        var annualValues = new List<decimal?> { 0.2m, 0.2m, 0.2m, 0.2m, 0.2m };
        var result = FactorEngine.TimeBlend(null, annualValues);
        Assert.Null(result);
    }

    [Fact]
    public void TimeBlend_OperatingMarginBlend()
    {
        // TTM op margin = 0.22, 5-year avg = (0.15 + 0.16 + 0.17 + 0.18 + 0.20) / 5 = 0.172
        // Blend = 0.5 * 0.22 + 0.5 * 0.172 = 0.196
        var annualValues = new List<decimal?> { 0.15m, 0.16m, 0.17m, 0.18m, 0.20m };
        var result = FactorEngine.TimeBlend(0.22m, annualValues);
        Assert.Equal(0.196m, result);
    }
}
