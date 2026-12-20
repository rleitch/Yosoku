using Yosoku.Engine.Factors;
using Xunit;

namespace Yosoku.Engine.Tests.BuildingBlocks;

public class TaxRateTests
{
    [Fact]
    public void TaxRate_NormalRate_ReturnsRate()
    {
        var result = FactorEngine.TaxRate(100m, 25m);
        Assert.Equal(0.25m, result);
    }

    [Fact]
    public void TaxRate_RateExceeds35Pct_ClipsTo35()
    {
        var result = FactorEngine.TaxRate(100m, 40m);
        Assert.Equal(0.35m, result);
    }

    [Fact]
    public void TaxRate_NegativeRate_ClipsToZero()
    {
        var result = FactorEngine.TaxRate(100m, -10m);
        Assert.Equal(0m, result);
    }

    [Fact]
    public void TaxRate_ZeroDenominator_ReturnsStatutoryRate()
    {
        var result = FactorEngine.TaxRate(0m, 25m);
        Assert.Equal(0.21m, result);
    }

    [Fact]
    public void TaxRate_NegativeDenominator_ReturnsStatutoryRate()
    {
        var result = FactorEngine.TaxRate(-50m, 25m);
        Assert.Equal(0.21m, result);
    }

    [Fact]
    public void TaxRate_NullInputs_ReturnsStatutoryRate()
    {
        var result = FactorEngine.TaxRate(null, 25m);
        Assert.Equal(0.21m, result);
    }
}

public class NopatTests
{
    [Fact]
    public void Nopat_NormalCase_ReturnsCorrect()
    {
        var result = FactorEngine.Nopat(100m, 0.25m);
        Assert.Equal(75m, result);
    }

    [Fact]
    public void Nopat_ZeroTaxRate_ReturnsEbit()
    {
        var result = FactorEngine.Nopat(100m, 0m);
        Assert.Equal(100m, result);
    }

    [Fact]
    public void Nopat_NullEbit_ReturnsNull()
    {
        var result = FactorEngine.Nopat(null, 0.25m);
        Assert.Null(result);
    }
}

public class InvestedCapitalTests
{
    [Fact]
    public void InvestedCapital_NormalCase_ReturnsCorrect()
    {
        var result = FactorEngine.InvestedCapital(
            totalShareholderEquity: 200m,
            shortLongTermDebtTotal: 100m,
            shortTermDebt: null,
            longTermDebt: null,
            capitalLeaseObligations: null,
            cashAndShortTermInvestments: 150m,
            totalAssets: 1000m);
        // 200 + 100 - 150 = 150, floor = 50, max(150, 50) = 150
        Assert.Equal(150m, result);
    }

    [Fact]
    public void InvestedCapital_CashReducesIcBelowFloor_UsesFloor()
    {
        var result = FactorEngine.InvestedCapital(
            totalShareholderEquity: 200m,
            shortLongTermDebtTotal: 100m,
            shortTermDebt: null,
            longTermDebt: null,
            capitalLeaseObligations: null,
            cashAndShortTermInvestments: 190m,
            totalAssets: 1000m);
        // 200 + 100 - 190 = 110, floor = 50, max(110, 50) = 110
        Assert.Equal(110m, result);
    }

    [Fact]
    public void InvestedCapital_DebtFallback_UsesIndividualComponents()
    {
        var result = FactorEngine.InvestedCapital(
            totalShareholderEquity: 200m,
            shortLongTermDebtTotal: null,
            shortTermDebt: 30m,
            longTermDebt: 70m,
            capitalLeaseObligations: 10m,
            cashAndShortTermInvestments: 150m,
            totalAssets: 1000m);
        // debt = 30 + 70 + 10 = 110; ic = 200 + 110 - 150 = 160; floor = 50; max(160, 50) = 160
        Assert.Equal(160m, result);
    }

    [Fact]
    public void InvestedCapital_ZeroTotalAssets_NoFloor()
    {
        var result = FactorEngine.InvestedCapital(
            totalShareholderEquity: 100m,
            shortLongTermDebtTotal: 50m,
            shortTermDebt: null,
            longTermDebt: null,
            capitalLeaseObligations: null,
            cashAndShortTermInvestments: 180m,
            totalAssets: 0m);
        // 100 + 50 - 180 = -30; no floor applied (assets == 0)
        Assert.Equal(-30m, result);
    }
}

public class FcfTests
{
    [Fact]
    public void Fcf_NormalCase_ReturnsCorrect()
    {
        var result = FactorEngine.Fcf(150m, 50m);
        Assert.Equal(100m, result);
    }

    [Fact]
    public void Fcf_NegativeCapex_AbsValueUsed()
    {
        var result = FactorEngine.Fcf(150m, -50m);
        Assert.Equal(100m, result);
    }

    [Fact]
    public void Fcf_NullInputs_ReturnsNull()
    {
        Assert.Null(FactorEngine.Fcf(null, 50m));
        Assert.Null(FactorEngine.Fcf(150m, null));
    }

    [Fact]
    public void FcfAdjusted_SbcDeduction()
    {
        var result = FactorEngine.FcfAdjusted(100m, 20m);
        Assert.Equal(80m, result);
    }

    [Fact]
    public void FcfAdjusted_NullInputs_ReturnsNull()
    {
        Assert.Null(FactorEngine.FcfAdjusted(null, 20m));
        Assert.Null(FactorEngine.FcfAdjusted(100m, null));
    }
}

public class EnterpriseValueTests
{
    [Fact]
    public void EnterpriseValue_NormalCase_ReturnsCorrect()
    {
        var result = FactorEngine.EnterpriseValue(
            marketCap: 500m,
            shortLongTermDebtTotal: 100m,
            shortTermDebt: null,
            longTermDebt: null,
            capitalLeaseObligations: null,
            cashAndShortTermInvestments: 150m);
        // 500 + 100 - 150 = 450
        Assert.Equal(450m, result);
    }

    [Fact]
    public void EnterpriseValue_NullMarketCap_ReturnsNull()
    {
        Assert.Null(FactorEngine.EnterpriseValue(null, 100m, null, null, null, 150m));
    }
}
