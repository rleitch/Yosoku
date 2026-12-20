using Yosoku.Engine.Factors;
using Xunit;

namespace Yosoku.Engine.Tests.Helpers;

public class TtmAndTimeHelpersTests
{
    [Fact]
    public void TtmSum_SumOfFourQuarters_ReturnsCorrectSum()
    {
        var values = new List<decimal?> { 20, 25, 30, 35 };
        var result = FactorEngine.TtmSum(values);
        Assert.Equal(110m, result);
    }

    [Fact]
    public void TtmSum_LessThanFourQuarters_ReturnsNull()
    {
        var values = new List<decimal?> { 20, 25, 30 };
        var result = FactorEngine.TtmSum(values);
        Assert.Null(result);
    }

    [Fact]
    public void TtmSum_NullInAnyQuarter_ReturnsNull()
    {
        var values = new List<decimal?> { 20, null, 30, 35 };
        var result = FactorEngine.TtmSum(values);
        Assert.Null(result);
    }

    [Fact]
    public void TtmSum_MoreThanFourQuarters_SumsLastFour()
    {
        var values = new List<decimal?> { 10, 15, 20, 25, 30, 35, 40, 45 };
        var result = FactorEngine.TtmSum(values);
        Assert.Equal(150m, result); // 30 + 35 + 40 + 45
    }

    [Fact]
    public void AverageLast2_TwoValues_ReturnsAverage()
    {
        var values = new List<decimal?> { 200, 300 };
        var result = FactorEngine.AverageLast2(values);
        Assert.Equal(250m, result);
    }

    [Fact]
    public void AverageLast2_FewerThanTwo_ReturnsNull()
    {
        var values = new List<decimal?> { 200 };
        var result = FactorEngine.AverageLast2(values);
        Assert.Null(result);
    }

    [Fact]
    public void AverageLast2_NullInEitherValue_ReturnsNull()
    {
        var values = new List<decimal?> { 200, null };
        var result = FactorEngine.AverageLast2(values);
        Assert.Null(result);
    }

    [Fact]
    public void AverageLast2_MoreThanTwo_UsesLastTwo()
    {
        var values = new List<decimal?> { 100, 200, 300, 400 };
        var result = FactorEngine.AverageLast2(values);
        Assert.Equal(350m, result); // (300 + 400) / 2
    }

    [Fact]
    public void Latest_ReturnsFirstNonNullValue()
    {
        var items = new[] { (decimal?)null, 50m, 30m };
        var result = FactorEngine.Latest(items, v => v);
        Assert.Equal(50m, result);
    }

    [Fact]
    public void Latest_AllNull_ReturnsNull()
    {
        var items = new[] { (decimal?)null, null, null };
        var result = FactorEngine.Latest(items, v => v);
        Assert.Null(result);
    }
}
