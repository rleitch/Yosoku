## **QUALITY-GROWTH MODEL: MATHEMATICAL SPECIFICATION**

### **Document Version:** 1.0  
**Author:** Quantitative Researcher (Copilot)  
**Date:** December 19, 2026  
**Status:** Ready for Implementation

---

## **1. EXECUTIVE SUMMARY**

This document defines the precise mathematical formulas, normalization procedures, and aggregation logic for the **Quality-Growth Scoring Model**. The model evaluates securities using four pillars:

1. **Capital Efficiency (45%)** - ROIC and Cash Conversion metrics
2. **Earnings Growth (20%)** - EPS CAGR
3. **Revenue Scalability (15%)** - Revenue CAGR  
4. **Valuation Sanity (20%)** - PEG Ratio

All calculations use sector-neutral Z-score normalization to ensure fair comparison across different industries.

---

## **2. DATA SOURCE MAPPING**

### **2.1 Property Mapping Table**

| Concept | C# Property Path | Source Class | Data Type |
|---------|------------------|---------------|-----------|
| **Sector** | `Overview.Sector` | `CompanyOverview` | `string` |
| **Industry** | `Overview.Industry` | `CompanyOverview` | `string` |
| **Net Income** | `IncomeStatement.NetIncome` | `IncomeStatement` | `decimal?` |
| **EBIT** | `IncomeStatement.Ebit` | `IncomeStatement` | `decimal?` |
| **Total Revenue** | `IncomeStatement.TotalRevenue` | `IncomeStatement` | `decimal?` |
| **Total Assets** | `BalanceSheet.TotalAssets` | `BalanceSheet` | `decimal?` |
| **Total Liabilities** | `BalanceSheet.TotalLiabilities` | `BalanceSheet` | `decimal?` |
| **Total Equity** | `BalanceSheet.TotalShareholderEquity` | `BalanceSheet` | `decimal?` |
| **Current Liabilities** | `BalanceSheet.TotalCurrentLiabilities` | `BalanceSheet` | `decimal?` |
| **Op. Cash Flow** | `CashFlow.OperatingCashflow` | `CashFlow` | `decimal?` |
| **CapEx** | `CashFlow.CapitalExpenditures` | `CashFlow` | `decimal?` |
| **PEG Ratio** | `Overview.PEGRatio` | `CompanyOverview` | `decimal?` |

---

## **3. MATHEMATICAL FORMULAS (PILLAR MATRIX)**

### **3.1 Pillar I: Capital Efficiency (Weight: 45%)**

#### **Metric 1.1: 5-Year Average ROIC**

**Formula:**
$$ROIC_t = \frac{EBIT_t}{(TotalAssets_t - TotalCurrentLiabilities_t)}$$

**Annual ROIC Calculation:**
```csharp
// For each annual report in the last 5 years:
decimal ebit = incomeStatement.Ebit;
decimal totalAssets = balanceSheet.TotalAssets;
decimal totalCurrentLiabilities = balanceSheet.TotalCurrentLiabilities;
decimal investedCapital = totalAssets - totalCurrentLiabilities;

// Guard against division by zero
if (investedCapital <= 0) 
    return null; // Invalid data

decimal roic = ebit / investedCapital;
```

**Aggregation:**
- Collect ROIC values from the last 5 `AnnualReports` in `IncomeStatement`
- Calculate arithmetic mean:
$$\text{AvgROIC} = \frac{1}{n} \sum_{i=1}^{n} ROIC_i$$
- Where $n = \min(5, \text{available reports})$

**Data Cleaning Requirements:**
- **Null Handling:** If any annual report is missing, exclude that year from the average
- **Negative EBIT:** Treat as invalid (ROIC cannot be negative for quality companies)
- **Division by Zero:** If `investedCapital <= 0`, mark as invalid and exclude from ranking

#### **Metric 1.2: Cash Conversion Ratio**

**Formula:**
$$\text{CashConversion}_t = \frac{\text{OperatingCashflow}_t}{\text{NetIncome}_t}$$

**Implementation:**
```csharp
decimal operatingCashflow = cashFlow.OperatingCashflow;
decimal netIncome = incomeStatement.NetIncome;

// Ideal ratio is 1.0 (all earnings converted to cash)
// Values > 1.0 indicate high quality earnings
// Values < 1.0 may indicate earnings quality concerns

if (netIncome == 0 || operatingCashflow == null || netIncome == null)
    return null; // Invalid data
```

**Aggregation:**
- Use trailing twelve months (TTM) or average of last 4 quarters
- Calculate: $\text{AvgCashConversion} = \frac{1}{n} \sum_{i=1}^{n} \text{CashConversion}_i$

---

### **3.2 Pillar II: Earnings Growth (Weight: 20%)**

#### **Metric 2.1: 3-Year EPS CAGR**

**Formula:**
$$\text{EPS CAGR} = \left( \frac{\text{NetIncome}_{\text{current}}}{\text{NetIncome}_{\text{3 years ago}}} \right)^{\frac{1}{3}} - 1$$

**Implementation:**
```csharp
// Get NetIncome from AnnualReports list
var annualReports = incomeStatement.AnnualReports;

if (annualReports.Count < 2)
    return null; // Insufficient data

// Current year net income
decimal currentNetIncome = annualReports[annualReports.Count - 1].NetIncome;

// Net income from 3 years ago
int yearsAgo = 3;
int index3YearsAgo = annualReports.Count - 1 - yearsAgo;

if (index3YearsAgo < 0)
    return null; // Cannot calculate 3-year CAGR

decimal netIncome3YearsAgo = annualReports[index3YearsAgo].NetIncome;

// Guard against division by zero and negative base
if (currentNetIncome == 0 || netIncome3YearsAgo == 0 || 
    netIncome3YearsAgo < 0)
    return null; // Invalid data

decimal epsCAGR = Math.Pow(currentNetIncome / netIncome3YearsAgo, 1.0 / 3.0) - 1;
```

**Data Cleaning Requirements:**
- **Negative Values:** If `netIncome3YearsAgo < 0`, CAGR is undefined → mark as invalid
- **Zero Values:** If either value is 0, cannot calculate CAGR → mark as invalid
- **Null Handling:** If any annual report is missing, use available data or exclude

---

### **3.3 Pillar III: Revenue Scalability (Weight: 15%)**

#### **Metric 3.1: 3-Year Revenue CAGR**

**Formula:**
$$\text{Revenue CAGR} = \left( \frac{\text{TotalRevenue}_{\text{current}}}{\text{TotalRevenue}_{\text{3 years ago}}} \right)^{\frac{1}{3}} - 1$$

**Implementation:**
```csharp
// Similar to EPS CAGR but using TotalRevenue
decimal currentRevenue = annualReports[annualReports.Count - 1].TotalRevenue;
decimal revenue3YearsAgo = annualReports[index3YearsAgo].TotalRevenue;

if (currentRevenue == 0 || revenue3YearsAgo == 0 || 
    revenue3YearsAgo < 0)
    return null; // Invalid data

decimal revenueCAGR = Math.Pow(currentRevenue / revenue3YearsAgo, 1.0 / 3.0) - 1;
```

**Data Cleaning Requirements:**
- **Negative Values:** Revenue should never be negative; if so, mark as invalid
- **Zero Values:** If either value is 0, cannot calculate CAGR → mark as invalid

---

### **3.4 Pillar IV: Valuation Sanity (Weight: 20%)**

#### **Metric 4.1: PEG Ratio**

**Formula:**
$$\text{PEG} = \frac{\text{PE Ratio}}{\text{EPS Growth Rate}}$$

**Implementation:**
```csharp
// Use the PEG Ratio provided by Alpha Vantage API
decimal pegRatio = overview.PEGRatio;

if (pegRatio == null)
    return null; // Missing data
```

**Note:** The PEG ratio is already calculated by Alpha Vantage, so we use it directly.

**Data Cleaning Requirements:**
- **Null Handling:** If PEG is missing, exclude from this pillar's scoring
- **Negative Values:** PEG should be positive; if negative, mark as invalid

---

## **4. SECTOR-NEUTRAL Z-SCORE PROCEDURE**

### **4.1 Grouping by Sector**

**Procedure:**
1. Extract `Sector` property from each `CompanyOverview`
2. Group all securities by their sector value
3. For each sector, calculate statistics independently

**Implementation:**
```csharp
// Group securities by sector
var groupedBySector = profiles
    .GroupBy(p => p.Sector)
    .ToDictionary(g => g.Key, g => g.Select(p => p));
```

### **4.2 Z-Score Calculation**

**Formula:**
$$Z_i = \frac{x_i - \text{Median}(x_{\text{sector}})}{\text{StdDev}(x_{\text{sector}})}$$

**Where:**
- $x_i$ = Raw metric value for security $i$
- $\text{Median}(x_{\text{sector}})$ = Median of the metric across all securities in the same sector
- $\text{StdDev}(x_{\text{sector}})$ = Standard deviation of the metric within the sector

**Implementation:**
```csharp
public async Task<double> CalculateZScoreAsync(decimal value, List<decimal> sectorValues)
{
    // Filter out null values
    var validValues = sectorValues.Where(v => v.HasValue).Select(v => v.Value).ToList();
    
    if (validValues.Count < 3)
        return 0.0; // Not enough data for meaningful Z-score

    // Calculate median
    decimal median = validValues.OrderBy(v => v).Median();
    
    // Calculate standard deviation
    double mean = validValues.Average();
    double variance = validValues.Select(v => Math.Pow(v - mean, 2)).Average();
    double stdDev = Math.Sqrt(variance);
    
    // Guard against division by zero
    if (stdDev == 0)
        return 0.0; // All values are the same

    // Calculate Z-score
    double zScore = (value - median) / stdDev;
    
    return zScore;
}
```

### **4.3 Sector Median vs Index Mean**

**Critical Design Decision:** We use **sector median** instead of index mean because:
1. Financial metrics are highly sector-dependent (e.g., tech companies have different P/E ratios than utilities)
2. Median is more robust to outliers than mean
3. Ensures fair comparison within each sector

---

## **5. ANOMALIES LOGIC**

### **5.1 Negative Values for Growth Metrics**

**Rule:** Growth metrics (EPS CAGR, Revenue CAGR) should only be positive for quality companies.

**Handling:**
```csharp
public bool IsValidGrowthMetric(decimal growthRate)
{
    // Negative growth indicates declining company
    return growthRate >= 0;
}
```

**Action:** If growth metric is negative:
- Mark the security as **invalid** for that pillar
- Exclude from ranking (or use sector median as fallback if configured)

### **5.2 Null/Missing Values**

**Critical vs Optional Metrics:**

| Category | Metrics | Action on Null |
|----------|---------|----------------|
| **Critical** | NetIncome, TotalRevenue, EBIT | Exclude security from ranking |
| **Optional** | PEG Ratio, Cash Conversion | Use sector median or exclude from pillar only |

**Implementation:**
```csharp
public bool IsValidValue(decimal? value)
{
    return value.HasValue && value.Value != 0;
}
```

**Null Coalescence Strategy:**
1. If critical metric is null → **exclude security entirely**
2. If optional metric is null → **exclude from that pillar only**
3. For pillars with multiple metrics, if one is missing but others are valid:
   - Calculate pillar score using available metrics
   - Weight proportionally

### **5.3 Outliers (Winsorization Rules)**

**Purpose:** Prevent extreme values from dominating the ranking.

**Procedure:**
1. Calculate Z-score for each metric
2. Clip Z-scores to the 95th percentile (approximately ±1.645 standard deviations)
3. Use clipped Z-scores for normalization

**Implementation:**
```csharp
public double ClipZScore(double zScore, double clipPercentile = 95.0)
{
    // 95th percentile corresponds to approximately 1.645 standard deviations
    double clipThreshold = 1.645;
    
    if (zScore > clipThreshold)
        return clipThreshold;
    else if (zScore < -clipThreshold)
        return -clipThreshold;
    
    return zScore;
}
```

**Alternative:** Use percentile-based clipping:
```csharp
public double ClipByPercentile(double value, List<double> values, double percentile = 95.0)
{
    var sorted = values.OrderBy(v => v).ToList();
    int index = (int)(percentile / 100.0 * sorted.Count);
    index = Math.Min(index, sorted.Count - 1);
    
    return value > sorted[index] ? sorted[index] : value;
}
```

---

## **6. AGGREGATION LOGIC**

### **6.1 Step-by-Step Pseudo-Code**

```csharp
/// <summary>
/// Converts raw numbers → Z-scores → Normalized Score → Total Weighted Score
/// </summary>
public async Task<FactorResult> CalculateSecurityScoreAsync(
    SecurityProfile profile, 
    IScoreCalculator calculator,
    List<SecurityProfile> allProfiles)
{
    // STEP 1: Calculate Raw Metrics
    var rawMetrics = new Dictionary<string, decimal?>();
    
    // Pillar I: Capital Efficiency (45%)
    var avgROIC = CalculateAvgROIC(profile.IncomeStatement, profile.BalanceSheet);
    var cashConversion = CalculateCashConversion(profile.CashFlow, profile.IncomeStatement);
    
    rawMetrics.Add("AvgROIC", avgROIC);
    rawMetrics.Add("CashConversion", cashConversion);
    
    // Pillar II: Earnings Growth (20%)
    var epsCAGR = CalculateEPSCAGR(profile.IncomeStatement);
    rawMetrics.Add("EPSCAGR", epsCAGR);
    
    // Pillar III: Revenue Scalability (15%)
    var revenueCAGR = CalculateRevenueCAGR(profile.IncomeStatement);
    rawMetrics.Add("RevenueCAGR", revenueCAGR);
    
    // Pillar IV: Valuation Sanity (20%)
    var pegRatio = profile.Overview.PEGRatio;
    rawMetrics.Add("PEGRatio", pegRatio);
    
    // STEP 2: Calculate Z-Scores (Sector-Neutral)
    var zScores = new Dictionary<string, double>();
    
    foreach (var metric in rawMetrics)
    {
        if (metric.Value.HasValue)
        {
            var sectorPeers = allProfiles
                .Where(p => p.Sector == profile.Sector && p.Symbol != profile.Symbol)
                .ToList();
            
            var sectorValues = sectorPeers
                .Select(p => GetMetricValue(p, metric.Key))
                .Where(v => v.HasValue)
                .Select(v => v.Value)
                .ToList();
            
            var zScore = await calculator.CalculateZScoresAsync(metric.Key, sectorValues, useSectorNeutral: true);
            zScores.Add(metric.Key, zScore);
        }
    }
    
    // STEP 3: Convert Z-Scores to Normalized Scores (0-100)
    var normalizedScores = new Dictionary<string, decimal>();
    
    foreach (var metric in rawMetrics)
    {
        if (zScores.ContainsKey(metric.Key))
        {
            // Higher is better for all metrics
            // Transform Z-score to 0-100 range
            // Assuming Z-scores typically range from -3 to +3
            double minZ = -2.0;
            double maxZ = +2.0;
            
            decimal normalizedScore = Math.Max(0, Math.Min(100, 
                (zScores[metric.Key] - minZ) / (maxZ - minZ) * 100));
            
            normalizedScores.Add(metric.Key, normalizedScore);
        }
    }
    
    // STEP 4: Apply Weights and Calculate Total Score
    decimal totalWeightedScore = 0;
    
    // Pillar I: Capital Efficiency (45%) - weighted average of its metrics
    if (normalizedScores.ContainsKey("AvgROIC") && normalizedScores.ContainsKey("CashConversion"))
    {
        decimal pillarIScore = (normalizedScores["AvgROIC"] * 0.6 + 
                               normalizedScores["CashConversion"] * 0.4);
        totalWeightedScore += pillarIScore * 0.45; // 45% weight
    }
    
    // Pillar II: Earnings Growth (20%)
    if (normalizedScores.ContainsKey("EPSCAGR"))
    {
        totalWeightedScore += normalizedScores["EPSCAGR"] * 0.20;
    }
    
    // Pillar III: Revenue Scalability (15%)
    if (normalizedScores.ContainsKey("RevenueCAGR"))
    {
        totalWeightedScore += normalizedScores["RevenueCAGR"] * 0.15;
    }
    
    // Pillar IV: Valuation Sanity (20%)
    if (normalizedScores.ContainsKey("PEGRatio"))
    {
        totalWeightedScore += normalizedScores["PEGRatio"] * 0.20;
    }
    
    return new FactorResult
    {
        FactorName = "Quality-Growth",
        RawValue = totalWeightedScore,
        ZScore = zScores.Values.Average(), // Average of all Z-scores
        NormalizedScore = totalWeightedScore,
        Weight = 1.0m, // This is the total pillar weight
        IsExcluded = rawMetrics.Any(m => !m.Value.HasValue)
    };
}
```

### **6.2 Final Score Aggregation**

**Total Score Formula:**
$$\text{TotalScore} = \sum_{i=1}^{4} (\text{Pillar}_i\text{Score} \times \text{Weight}_i)$$

**Where:**
- $\text{Pillar}_i\text{Score}$ = Weighted average of metrics within the pillar (normalized to 0-100)
- $\text{Weight}_i$ = Pillar weight (45%, 20%, 15%, 20%)

**Maximum Possible Score:** 100 points  
**Minimum Possible Score:** 0 points

---

## **7. SENSITIVITY ASSESSMENT**

### **7.1 Weight Impact Analysis**

| Pillar | Current Weight | If Increased To | Impact on Ranking |
|--------|----------------|-----------------|-------------------|
| Capital Efficiency | 45% | 50% | Favors companies with strong ROIC and cash conversion |
| Earnings Growth | 20% | 25% | Favors high-growth companies |
| Revenue Scalability | 15% | 10% | Reduces emphasis on revenue growth |
| Valuation Sanity | 20% | 15% | Reduces emphasis on PEG ratio |

### **7.2 Metric Weight Within Pillars**

**Pillar I (Capital Efficiency - 45%):**
- AvgROIC: 60% weight
- Cash Conversion: 40% weight

**Rationale:** ROIC is the primary measure of capital efficiency, while cash conversion validates earnings quality.

---

## **8. IMPLEMENTATION CHECKLIST**

### **8.1 Pre-Implementation**
- [ ] Verify all C# property mappings match the Master Specification
- [ ] Confirm sector grouping logic works correctly
- [ ] Test null handling with sample data

### **8.2 During Implementation**
- [ ] Implement `CalculateAvgROIC()` method
- [ ] Implement `CalculateEPSCAGR()` method
- [ ] Implement `CalculateRevenueCAGR()` method
- [ ] Implement sector-neutral Z-score calculation
- [ ] Implement winsorization/clipping logic
- [ ] Implement normalization to 0-100 scale

### **8.3 Post-Implementation**
- [ ] Run unit tests with known inputs/outputs
- [ ] Verify sector grouping produces expected results
- [ ] Check that null handling excludes securities correctly
- [ ] Validate final scores are in 0-100 range

---

## **9. SUMMARY**

This specification provides:

✅ **Precise Formulas** for all four pillars (ROIC, EPS CAGR, Revenue CAGR, PEG)  
✅ **Sector-Neutral Z-Score Procedure** using median-based normalization  
✅ **Anomalies Logic** for negative values, nulls, and outliers  
✅ **Aggregation Logic** with step-by-step pseudo-code  

The model is ready for implementation in the C# codebase, using the property mappings defined in the Master Specification.

---