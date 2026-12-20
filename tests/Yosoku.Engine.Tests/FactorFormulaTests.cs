using Yosoku.Engine.Factors;
using Yosoku.Engine.Models;
using Xunit;

namespace Yosoku.Engine.Tests.Factors;

public class FactorFormulaTests
{
    [Fact]
    public void Roic_NormalCase_ReturnsCorrect()
    {
        // NOPAT = 75, avg(IC) = 150 => ROIC = 0.5
        var result = FactorEngine.Roic(75m, 150m);
        Assert.Equal(0.5m, result);
    }

    [Fact]
    public void Roic_ZeroDenominator_ReturnsNull()
    {
        Assert.Null(FactorEngine.Roic(75m, 0m));
    }

    [Fact]
    public void RoE_NormalCase_ReturnsCorrect()
    {
        // NetIncome = 50, avg(equity) = 250 => ROE = 0.2
        var result = FactorEngine.RoE(50m, 250m);
        Assert.Equal(0.2m, result);
    }

    [Fact]
    public void OperatingMargin_NormalCase_ReturnsCorrect()
    {
        // OpIncome = 100, Revenue = 500 => margin = 0.2
        var result = FactorEngine.OperatingMargin(100m, 500m);
        Assert.Equal(0.2m, result);
    }

    [Fact]
    public void GrossMargin_NormalCase_ReturnsCorrect()
    {
        // GrossProfit = 200, Revenue = 500 => margin = 0.4
        var result = FactorEngine.GrossMargin(200m, 500m);
        Assert.Equal(0.4m, result);
    }

    [Fact]
    public void FcfMargin_NormalCase_ReturnsCorrect()
    {
        // FCF_adj = 80, Revenue = 500 => margin = 0.16
        var result = FactorEngine.FcfMargin(80m, 500m);
        Assert.Equal(0.16m, result);
    }

    [Fact]
    public void AccrualRatio_NormalCase_ReturnsCorrect()
    {
        // (NetIncome - OCF) / avg(assets) = (50 - 100) / 1000 = -0.05
        var result = FactorEngine.AccrualRatio(50m, 100m, 1000m);
        Assert.Equal(-0.05m, result);
    }

    [Fact]
    public void CashConversion_BelowUpperClip_ReturnsRatio()
    {
        // FCF = 150, NetIncome = 100 => 1.5 (within [0,2])
        var result = FactorEngine.CashConversion(150m, 100m);
        Assert.Equal(1.5m, result);
    }

    [Fact]
    public void CashConversion_AboveUpperClip_ClipsToTwo()
    {
        // FCF = 300, NetIncome = 100 => 3.0 clamped to 2.0
        var result = FactorEngine.CashConversion(300m, 100m);
        Assert.Equal(2m, result);
    }

    [Fact]
    public void CashConversion_NegativeNetIncome_ReturnsNull()
    {
        Assert.Null(FactorEngine.CashConversion(150m, -100m));
    }

    [Fact]
    public void RevenueCagr_Growth_ReturnsCorrectCagr()
    {
        // (150/100)^(1/5) - 1 ≈ 0.08447
        var result = FactorEngine.RevenueCagr(150m, 100m);
        Assert.NotNull(result);
        Assert.Equal(0.08447078m, result.Value, precision: 5);
    }

    [Fact]
    public void RevenueCagr_Decrease_ReturnsNegativeCagr()
    {
        // (80/100)^(1/5) - 1 ≈ -0.04365
        var result = FactorEngine.RevenueCagr(80m, 100m);
        Assert.NotNull(result);
        Assert.Equal(-0.0436475m, result.Value, precision: 5);
    }

    [Fact]
    public void RevenueCagr_ZeroDenominator_ReturnsNull()
    {
        Assert.Null(FactorEngine.RevenueCagr(150m, 0m));
    }

    [Fact]
    public void MarginStability_ComputesNegativeStdDev()
    {
        // 10 annual margins: 0.10, 0.15, 0.12, 0.18, 0.20, 0.22, 0.19, 0.21, 0.23, 0.25
        var margins = new List<decimal?>
        { 0.10m, 0.15m, 0.12m, 0.18m, 0.20m, 0.22m, 0.19m, 0.21m, 0.23m, 0.25m };
        var result = FactorEngine.MarginStability(margins);
        // stdDev ≈ 0.04564, so result ≈ -0.04564
        Assert.NotNull(result);
        Assert.True(result.Value < 0);
        Assert.True(result.Value > -0.1m);
    }

    [Fact]
    public void MarginStability_FewerThanTwo_ReturnsNull()
    {
        Assert.Null(FactorEngine.MarginStability(new List<decimal?> { 0.2m }));
    }

    [Fact]
    public void RoicStability_ComputesNegativeStdDev()
    {
        var roics = new List<decimal?>
        { 0.30m, 0.28m, 0.25m, 0.22m, 0.20m, 0.18m, 0.16m, 0.15m, 0.14m, 0.13m };
        var result = FactorEngine.RoicStability(roics);
        Assert.True(result < 0);
    }

    [Fact]
    public void FcfYield_NormalCase_ReturnsCorrect()
    {
        // FCF_adj = 80, EV = 500 => yield = 0.16
        var result = FactorEngine.FcfYield(80m, 500m);
        Assert.Equal(0.16m, result);
    }

    [Fact]
    public void FcfYield_ZeroEV_ReturnsNull()
    {
        Assert.Null(FactorEngine.FcfYield(80m, 0m));
    }

    [Fact]
    public void NetShareholderYield_NormalCase_ReturnsCorrect()
    {
        // (|50| + |50| - 20) / 1000 = 80/1000 = 0.08
        var result = FactorEngine.NetShareholderYield(50m, 50m, 20m, 1000m);
        Assert.Equal(0.08m, result);
    }

    [Fact]
    public void NetShareholderYield_NegativeProceeds_AddsToNumerator()
    {
        // (|50| + |50| - (-20)) / 1000 = 120/1000 = 0.12
        var result = FactorEngine.NetShareholderYield(50m, 50m, -20m, 1000m);
        Assert.Equal(0.12m, result);
    }

    [Fact]
    public void NetShareholderYield_ZeroMarketCap_ReturnsNull()
    {
        Assert.Null(FactorEngine.NetShareholderYield(50m, 50m, 20m, 0m));
    }

    [Fact]
    public void Dilution_NormalCase_ReturnsCorrect()
    {
        // (110/100)^(1/3) - 1 ≈ 0.03228
        var result = FactorEngine.Dilution(110m, 100m);
        Assert.NotNull(result);
        Assert.Equal(0.0322801m, result.Value, precision: 5);
    }

    [Fact]
    public void Dilution_ShareDecrease_ReturnsNegative()
    {
        // (90/100)^(1/3) - 1 ≈ -0.0349
        var result = FactorEngine.Dilution(90m, 100m);
        Assert.True(result < 0);
    }

    [Fact]
    public void Dilution_ZeroDenominator_ReturnsNull()
    {
        Assert.Null(FactorEngine.Dilution(100m, 0m));
    }
}
