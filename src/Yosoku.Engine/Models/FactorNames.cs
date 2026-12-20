namespace Yosoku.Engine.Models;

/// <summary>
/// Canonical factor names used in FactorSet dictionaries.
/// </summary>
public static class FactorNames
{
    // Capital Efficiency (pillar 1)
    public const string Roic = "roic";
    public const string RoE = "roe";

    // Margin Profile (pillar 2)
    public const string OperatingMargin = "operating_margin";
    public const string GrossMargin = "gross_margin";
    public const string FcfMargin = "fcf_margin";

    // Earnings Quality (pillar 3)
    public const string AccrualRatio = "accrual_ratio";
    public const string CashConversion = "cash_conversion";

    // Durability (pillar 4)
    public const string RevenueCagr = "revenue_cagr";
    public const string MarginStability = "margin_stability";
    public const string RoicStability = "roic_stability";

    // Capital Allocation & Price (pillar 5)
    public const string FcfYield = "fcf_yield";
    public const string NetShareholderYield = "net_shareholder_yield";
    public const string Dilution = "dilution";

    // Diagnostic flags
    public const string UnderInvestment = "under_investment";
}
