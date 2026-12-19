# Yosoku Scoring Engine Architecture

## Executive Summary

This document defines the architectural blueprint for the **Yosoku Quality-Growth Ranking Engine**. The system ingests financial data from Alpha Vantage, normalizes metrics using Z-score calculations, applies configurable scoring strategies, and outputs a ranked list of securities.

---

## 1. Data Models

### 1.1 Unified Security Profile (`SecurityProfile.cs`)

Combines data from all four API calls into a single processing object.

```csharp
using System.Text.Json.Serialization;
using Yosoku.AlphaVantage.Models;

namespace Yosoku.Core.Models;

/// <summary>
/// Unified security profile combining overview and financial statements for processing.
/// </summary>
public class SecurityProfile
{
	// === Company Overview Data ===
	[JsonPropertyName("symbol")]
	public required string Symbol { get; set; }

	[JsonPropertyName("name")]
	public required string Name { get; set; }

	[JsonPropertyName("sector")]
	public required string Sector { get; set; }

	[JsonPropertyName("industry")]
	public required string Industry { get; set; }

	[JsonPropertyName("marketCapitalization")]
	public decimal MarketCapitalization { get; set; }

	// Valuation Metrics
	[JsonPropertyName("peRatio")]
	public decimal? PERatio { get; set; }

	[JsonPropertyName("pegRatio")]
	public decimal? PEGRatio { get; set; }

	[JsonPropertyName("priceToBookRatio")]
	public decimal? PriceToBookRatio { get; set; }

	[JsonPropertyName("priceToSalesRatioTTM")]
	public decimal? PriceToSalesRatioTTM { get; set; }

	[JsonPropertyName("evToRevenue")]
	public decimal? EVToRevenue { get; set; }

	[JsonPropertyName("evToEbitda")]
	public decimal? EVToEBITDA { get; set; }

	[JsonPropertyName("beta")]
	public decimal? Beta { get; set; }

	// Profitability Metrics
	[JsonPropertyName("profitMargin")]
	public decimal ProfitMargin { get; set; }

	[JsonPropertyName("operatingMarginTTM")]
	public decimal OperatingMarginTTM { get; set; }

	[JsonPropertyName("returnOnAssetsTTM")]
	public decimal ReturnOnAssetsTTM { get; set; }

	[JsonPropertyName("returnOnEquityTTM")]
	public decimal ReturnOnEquityTTM { get; set; }

	// Growth Metrics
	[JsonPropertyName("quarterlyEarningsGrowthYOY")]
	public decimal QuarterlyEarningsGrowthYOY { get; set; }

	[JsonPropertyName("quarterlyRevenueGrowthYOY")]
	public decimal QuarterlyRevenueGrowthYOY { get; set; }

	// Revenue & EBITDA
	[JsonPropertyName("revenueTTM")]
	public decimal RevenueTTM { get; set; }

	[JsonPropertyName("ebitda")]
	public decimal? EBITDA { get; set; }

	[JsonPropertyName("grossProfitTTM")]
	public decimal GrossProfitTTM { get; set; }

	// Dividend Metrics
	[JsonPropertyName("dividendYield")]
	public decimal? DividendYield { get; set; }

	[JsonPropertyName("dividendPerShare")]
	public decimal? DividendPerShare { get; set; }

	// Share Data
	[JsonPropertyName("sharesOutstanding")]
	public decimal SharesOutstanding { get; set; }

	// === Financial Statement Aggregates (computed from annual/quarterly data) ===

	/// <summary>
	/// Average annual revenue over the available reporting period.
	/// </summary>
	[JsonIgnore]
	public decimal? AverageAnnualRevenue { get; set; }

	/// <summary>
	/// Average EBITDA over the available reporting period (null if no EBITDA data).
	/// </summary>
	[JsonIgnore]
	public decimal? AverageEBITDA { get; set; }

	/// <summary>
	/// Average ROE over the available reporting period.
	/// </summary>
	[JsonIgnore]
	public decimal? AverageROE { get; set; }

	/// <summary>
	/// Average Profit Margin over the available reporting period.
	/// </summary>
	[JsonIgnore]
	public decimal? AverageProfitMargin { get; set; }

	/// <summary>
	/// Average Operating Margin over the available reporting period.
	/// </summary>
	[JsonIgnore]
	public decimal? AverageOperatingMargin { get; set; }

	/// <summary>
	/// Average Return on Assets over the available reporting period.
	/// </summary>
	[JsonIgnore]
	public decimal? AverageROA { get; set; }

	// === Null Handling Flags ===

	/// <summary>
	/// True if any critical financial metric is null/missing.
	/// </summary>
	[JsonIgnore]
	public bool HasMissingCriticalData { get; set; }

	/// <summary>
	/// List of missing metric names for debugging/logging.
	/// </summary>
	[JsonIgnore]
	public List<string> MissingMetrics { get; set; } = new();
}
```

---

### 1.2 Factor Result (`FactorResult.cs`)

Holds the calculated Z-score and raw value for a specific metric.

```csharp
using System.Text.Json.Serialization;

namespace Yosoku.Core.Models;

/// <summary>
/// Represents a single factor's contribution to a security's total score.
/// </summary>
public class FactorResult
{
	/// <summary>
	/// The name of the factor (e.g., "Quality", "Growth", "Value", "Momentum").
	/// </summary>
	[JsonPropertyName("factorName")]
	public required string FactorName { get; set; }

	/// <summary>
	/// The raw metric value used in the calculation.
	/// </summary>
	[JsonPropertyName("rawValue")]
	public decimal RawValue { get; set; }

	/// <summary>
	/// The Z-score of this metric (normalized to mean=0, std=1).
	/// </summary>
	[JsonPropertyName("zScore")]
	public double ZScore { get; set; }

	/// <summary>
	/// The normalized score (typically scaled to 0-100 range).
	/// </summary>
	[JsonPropertyName("normalizedScore")]
	public decimal NormalizedScore { get; set; }

	/// <summary>
	/// Weight of this factor within its parent dimension (Quality/Growth/etc.).
	/// </summary>
	[JsonPropertyName("weight")]
	public decimal Weight { get; set; }

	/// <summary>
	/// The weighted contribution to the total score.
	/// </summary>
	[JsonIgnore]
	public decimal WeightedContribution => NormalizedScore * Weight;

	/// <summary>
	/// Indicates if this factor was excluded due to missing data.
	/// </summary>
	[JsonPropertyName("isExcluded")]
	public bool IsExcluded { get; set; }

	/// <summary>
	/// Reason for exclusion (if any).
	/// </summary>
	[JsonPropertyName("exclusionReason")]
	public string? ExclusionReason { get; set; }
}
```

---

### 1.3 Ranked Result (`RankedResult.cs`)

The final object containing the ranked list of securities and their total scores.

```csharp
using System.Text.Json.Serialization;

namespace Yosoku.Core.Models;

/// <summary>
/// Represents a single security in the final ranked list.
/// </summary>
public class RankedSecurity
{
	/// <summary>
	/// The security's ticker symbol.
	/// </summary>
	[JsonPropertyName("symbol")]
	public required string Symbol { get; set; }

	/// <summary>
	/// The security's name.
	/// </summary>
	[JsonPropertyName("name")]
	public required string Name { get; set; }

	/// <summary>
	/// The sector for grouping purposes.
	/// </summary>
	[JsonPropertyName("sector")]
	public required string Sector { get; set; }

	/// <summary>
	/// The industry for additional context.
	/// </summary>
	[JsonPropertyName("industry")]
	public required string Industry { get; set; }

	/// <summary>
	/// Total score out of 100 (or maximum possible).
	/// </summary>
	[JsonPropertyName("totalScore")]
	public decimal TotalScore { get; set; }

	/// <summary>
	/// Maximum possible score (for percentage calculations).
	/// </summary>
	[JsonPropertyName("maxScore")]
	public decimal MaxScore { get; set; }

	/// <summary>
	/// Percentage of maximum score achieved.
	/// </summary>
	[JsonIgnore]
	public decimal ScorePercentage => TotalScore / MaxScore * 100;

	/// <summary>
	/// List of factor results contributing to this security's score.
	/// </summary>
	[JsonPropertyName("factors")]
	public required List<FactorResult> Factors { get; set; }

	/// <summary>
	/// The security profile used for scoring.
	/// </summary>
	[JsonIgnore]
	public SecurityProfile Profile { get; set; } = null!;

	/// <summary>
	/// Rank position in the final list (1 = best).
	/// </summary>
	[JsonPropertyName("rank")]
	public int Rank { get; set; }
}

/// <summary>
/// The final ranked result containing all securities sorted by total score.
/// </summary>
public class RankedResult
{
	/// <summary>
	/// The scoring strategy used for this ranking.
	/// </summary>
	[JsonPropertyName("strategy")]
	public required string Strategy { get; set; }

	/// <summary>
	/// List of securities sorted by total score (descending).
	/// </summary>
	[JsonPropertyName("securities")]
	public required List<RankedSecurity> Securities { get; set; }

	/// <summary>
	/// Total number of securities processed.
	/// </summary>
	[JsonPropertyName("totalCount")]
	public int TotalCount { get; set; }

	/// <summary>
	/// Number of securities that were excluded due to missing data.
	/// </summary>
	[JsonPropertyName("excludedCount")]
	public int ExcludedCount { get; set; }

	/// <summary>
	/// The date the ranking was computed.
	/// </summary>
	[JsonPropertyName("computedDate")]
	public DateTime ComputedDate { get; set; }

	/// <summary>
	/// Sector-neutral rankings (optional, for advanced analysis).
	/// </summary>
	[JsonPropertyName("sectorNeutralRankings")]
	public List<RankedSecurity>? SectorNeutralRankings { get; set; }

	/// <summary>
	/// Top N securities (for pagination or summary views).
	/// </summary>
	[JsonIgnore]
	public List<RankedSecurity> Top10 => Securities.Take(10).ToList();

	/// <summary>
	/// Top N securities (for pagination or summary views).
	/// </summary>
	[JsonIgnore]
	public List<RankedSecurity> Top25 => Securities.Take(25).ToList();
}
```

---

## 2. Interface Contracts

### 2.1 Data Provider Interface (`IDataProvider.cs`)

The wrapper/abstraction for `IAlphaVantageClient`.

```csharp
using Yosoku.Core.Models;

namespace Yosoku.Core.Interfaces;

/// <summary>
/// Abstraction for financial data acquisition.
/// Allows swapping between Alpha Vantage, mock data, or other providers.
/// </summary>
public interface IDataProvider
{
	/// <summary>
	/// Retrieves the complete security profile including all financial statements.
	/// </summary>
	/// <param name="symbol">The ticker symbol.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	/// <returns>The unified security profile with aggregated data.</returns>
	Task<SecurityProfile> GetSecurityProfileAsync(string symbol, CancellationToken cancellationToken);

	/// <summary>
	/// Retrieves a list of available ticker symbols.
	/// </summary>
	/// <param name="cancellationToken">Cancellation token.</param>
	/// <returns>List of available symbols.</returns>
	Task<List<string>> GetAvailableSymbolsAsync(CancellationToken cancellationToken);

	/// <summary>
	/// Checks if a symbol is valid and returns its profile (for validation).
	/// </summary>
	Task<SecurityProfile?> ValidateSymbolAsync(string symbol, CancellationToken cancellationToken);
}
```

---

### 2.2 Z-Score Calculator Interface (`IScoreCalculator.cs`)

The logic for Z-score normalization.

```csharp
using Yosoku.Core.Models;

namespace Yosoku.Core.Interfaces;

/// <summary>
/// Calculates Z-scores for normalizing financial metrics across the portfolio.
/// </summary>
public interface IScoreCalculator
{
	/// <summary>
	/// Calculates Z-scores for a single metric across all securities.
	/// </summary>
	/// <param name="metricName">Name of the metric (e.g., "PERatio").</param>
	/// <param name="values">List of raw values for this metric.</param>
	/// <param name="useSectorNeutral">If true, calculate sector-specific Z-scores.</param>
	/// <returns>Z-score for each value in the input list.</returns>
	Task<double[]> CalculateZScoresAsync(string metricName, IEnumerable<decimal> values, bool useSectorNeutral);

	/// <summary>
	/// Calculates Z-scores with optional clipping to prevent outlier dominance.
	/// </summary>
	/// <param name="metricName">Name of the metric.</param>
	/// <param name="values">List of raw values.</param>
	/// <param name="clipToPercentile">Clip Z-scores to this percentile (e.g., 95th).</param>
	/// <returns>Clipped Z-scores.</returns>
	Task<double[]> CalculateClippedZScoresAsync(string metricName, IEnumerable<decimal> values, double clipToPercentile = 95.0);

	/// <summary>
	/// Computes statistics for a metric (mean, std dev, min, max).
	/// </summary>
	Task<MetricStatistics> GetMetricStatisticsAsync(string metricName, IEnumerable<decimal> values);

	/// <summary>
	/// Determines if a metric value is valid for scoring.
	/// </summary>
	bool IsValidValue(decimal? value);
}

/// <summary>
/// Statistics computed for a financial metric.
/// </summary>
public class MetricStatistics
{
	public decimal Mean { get; set; }
	public double StandardDeviation { get; set; }
	public decimal Min { get; set; }
	public decimal Max { get; set; }
	public int Count { get; set; }
}
```

---

### 2.3 Scoring Strategy Interface (`IScoringStrategy.cs`)

The contract for the math logic (Quality-Growth, Value-Momentum, etc.).

```csharp
using Yosoku.Core.Models;

namespace Yosoku.Core.Interfaces;

/// <summary>
/// Defines how to calculate scores for a specific dimension (Quality, Growth, Value, Momentum).
/// </summary>
public interface IScoringStrategy
{
	/// <summary>
	/// Gets the name of this strategy (e.g., "Quality", "Growth").
	/// </summary>
	string StrategyName { get; }

	/// <summary>
	/// Gets the weight of this strategy in the total score.
	/// </summary>
	decimal Weight { get; }

	/// <summary>
	/// Calculates scores for all securities using this strategy's metrics.
	/// </summary>
	/// <param name="securities">List of security profiles.</param>
	/// <param name="calculator">Z-score calculator for normalization.</param>
	/// <returns>List of factor results for each security.</returns>
	Task<List<FactorResult>> CalculateScoresAsync(List<SecurityProfile> securities, IScoreCalculator calculator);

	/// <summary>
	/// Gets the list of metric names this strategy uses.
	/// </summary>
	IEnumerable<string> GetMetricNames();
}

/// <summary>
/// Collection of all scoring strategies.
/// </summary>
public interface IScoringStrategiesCollection
{
	/// <summary>
	/// Gets all registered strategies.
	/// </summary>
	IEnumerable<IScoringStrategy> Strategies { get; }

	/// <summary>
	/// Gets a strategy by name.
	/// </summary>
	IScoringStrategy? GetStrategy(string name);

	/// <summary>
	/// Validates that all required strategies are registered.
	/// </summary>
	void Validate();
}
```

---

### 2.4 Scoring Engine Interface (`IScoringEngine.cs`)

The main orchestration interface.

```csharp
using Yosoku.Core.Models;

namespace Yosoku.Core.Interfaces;

/// <summary>
/// Main scoring engine that orchestrates data acquisition, normalization, and ranking.
/// </summary>
public interface IScoringEngine
{
	/// <summary>
	/// Initializes the engine with providers and strategies.
	/// </summary>
	void Initialize(IDataProvider dataProvider, IEnumerable<IScoringStrategy> strategies);

	/// <summary>
	/// Executes the full scoring pipeline.
	/// </summary>
	/// <param name="symbols">List of ticker symbols to score.</param>
	/// <returns>Ranked result with all securities sorted by total score.</returns>
	Task<RankedResult> ExecuteAsync(IEnumerable<string> symbols);

	/// <summary>
	/// Executes scoring for a single symbol.
	/// </summary>
	Task<RankedSecurity> ScoreSingleSymbolAsync(string symbol);

	/// <summary>
	/// Adds or removes scoring strategies dynamically.
	/// </summary>
	void AddStrategy(IScoringStrategy strategy);
	void RemoveStrategy(string strategyName);
}
```

---

## 3. Component Workflow

### 3.1 Data Flow Diagram

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                           DATA ACQUISITION LAYER                              │
│                                                                              │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                        IDataProvider                                   │   │
│  │  (Wraps IAlphaVantageClient)                                          │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
│                                      │                                        │
│         GetSecurityProfileAsync()    │                                        │
│                                      ▼                                        │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                    SecurityProfile (Unified Model)                     │   │
│  │  - Company Overview Data                                               │   │
│  │  - Financial Statement Aggregates                                      │   │
│  │  - Missing Data Flags                                                  │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
└──────────────────────────────────────────────────────────────────────────────┘
									  │
									  ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│                           NORMALIZATION LAYER                                 │
│                                                                              │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                      IScoreCalculator                                  │   │
│  │  - Calculate Z-scores for each metric                                  │   │
│  │  - Sector-neutral scaling (optional)                                   │   │
│  │  - Outlier clipping                                                    │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
│                                      │                                        │
│         Z-scores for all metrics     │                                        │
│                                      ▼                                        │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                    FactorResult (Per Metric)                           │   │
│  │  - Raw Value                                                           │   │
│  │  - Z-Score                                                             │   │
│  │  - Normalized Score (0-100)                                            │   │
│  │  - Weight                                                              │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
└──────────────────────────────────────────────────────────────────────────────┘
									  │
									  ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│                         SCORING STRATEGY LAYER                               │
│                                                                              │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                    IScoringStrategy (Per Dimension)                    │   │
│  │                                                                        │   │
│  │  ┌─────────────────────────────────────────────────────────────┐     │   │
│  │  │ Quality Strategy                                              │     │   │
│  │  │ - Profit Margin                                               │     │   │
│  │  │ - Return on Equity                                             │     │   │
│  │  │ - Return on Assets                                             │     │   │
│  │  │ - Operating Margin                                             │     │   │
│  │  │ - Gross Margin                                                 │     │   │
│  │  └─────────────────────────────────────────────────────────────┘     │   │
│  │                                                                        │   │
│  │  ┌─────────────────────────────────────────────────────────────┐     │   │
│  │  │ Growth Strategy                                                │     │   │
│  │  │ - Revenue Growth                                               │     │   │
│  │  │ - Earnings Growth                                              │     │   │
│  │  └─────────────────────────────────────────────────────────────┘     │   │
│  │                                                                        │   │
│  │  ┌─────────────────────────────────────────────────────────────┐     │   │
│  │  │ Value Strategy                                                 │     │   │
│  │  │ - P/E Ratio                                                   │     │   │
│  │  │ - P/B Ratio                                                   │     │   │
│  │  │ - EV/EBITDA                                                   │     │   │
│  │  └─────────────────────────────────────────────────────────────┘     │   │
│  │                                                                        │   │
│  │  ┌─────────────────────────────────────────────────────────────┐     │   │
│  │  │ Momentum Strategy                                              │     │   │
│  │  │ - Price Performance                                            │     │   │
│  │  │ - Moving Average Crossover                                     │     │   │
│  │  └─────────────────────────────────────────────────────────────┘     │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
│                                      │                                        │
│         FactorResults (per security) │                                        │
│                                      ▼                                        │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                    RankedSecurity (Per Symbol)                        │   │
│  │  - Total Score (sum of weighted factors)                             │   │
│  │  - Factor breakdown                                                   │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
└──────────────────────────────────────────────────────────────────────────────┘
									  │
									  ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│                           RANKING LAYER                                       │
│                                                                              │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                      RankedResult                                      │   │
│  │  - Sorted list of securities by total score (descending)             │   │
│  │  - Excluded securities count                                          │   │
│  │  - Sector-neutral rankings (optional)                                 │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
│                                      │                                        │
│                                      ▼                                        │
│  ┌──────────────────────────────────────────────────────────────────────┐   │
│  │                        Console Output                                  │   │
│  │  - Ranked table                                                       │   │
│  │  - Factor breakdowns                                                  │   │
│  │  - Excluded securities report                                         │   │
│  └──────────────────────────────────────────────────────────────────────┘   │
└──────────────────────────────────────────────────────────────────────────────┘
```

---

### 3.2 Step-by-Step Workflow

#### **Phase 1: Initialization**

1. **Create Scoring Engine Instance**
   ```csharp
   var engine = new ScoringEngine();
   ```

2. **Initialize with Data Provider**
   ```csharp
   var alphaVantageClient = new AlphaVantageClient(apiKey);
   var dataProvider = new AlphaVantageDataProvider(alphaVantageClient);
   engine.Initialize(dataProvider, strategies);
   ```

3. **Register Scoring Strategies**
   ```csharp
   engine.AddStrategy(new QualityStrategy());
   engine.AddStrategy(new GrowthStrategy());
   engine.AddStrategy(new ValueStrategy());
   engine.AddStrategy(new MomentumStrategy());
   ```

#### **Phase 2: Data Acquisition**

4. **Fetch All Security Profiles**
   ```csharp
   var symbols = await dataProvider.GetAvailableSymbolsAsync(ct);
   var profiles = new List<SecurityProfile>();

   foreach (var symbol in symbols)
   {
	   var profile = await dataProvider.GetSecurityProfileAsync(symbol, ct);

	   // Aggregate financial statement data
	   profile.AverageAnnualRevenue = CalculateAverage(profile.AnnualReports, 
		   s => s.TotalRevenue);

	   profiles.Add(profile);
   }
   ```

5. **Handle Missing Data**
   ```csharp
   if (profile.HasMissingCriticalData)
   {
	   profile.MissingMetrics.Add("PERatio");
	   // Mark for exclusion or use sector median imputation
   }
   ```

#### **Phase 3: Normalization**

6. **Collect All Metric Values**
   ```csharp
   var peRatios = profiles.Select(p => p.PERatio).Where(v => v.HasValue).ToList();
   var roeValues = profiles.Select(p => p.ReturnOnEquityTTM).ToList();
   ```

7. **Calculate Z-Scores**
   ```csharp
   var calculator = new ZScoreCalculator(sectorNeutral: true);

   var peZScores = await calculator.CalculateZScoresAsync("PERatio", peRatios, useSectorNeutral: true);
   var roeZScores = await calculator.CalculateZScoresAsync("ReturnOnEquityTTM", roeValues);
   ```

8. **Convert to Normalized Scores (0-100)**
   ```csharp
   // Higher is better for most metrics
   decimal normalizedScore = Math.Max(0, Math.Min(100, (zScore - minZ) / (maxZ - minZ) * 100));
   ```

#### **Phase 4: Scoring**

9. **Apply Each Strategy**
   ```csharp
   var qualityFactors = await qualityStrategy.CalculateScoresAsync(profiles, calculator);
   var growthFactors = await growthStrategy.CalculateScoresAsync(profiles, calculator);
   var valueFactors = await valueStrategy.CalculateScoresAsync(profiles, calculator);
   var momentumFactors = await momentumStrategy.CalculateScoresAsync(profiles, calculator);
   ```

10. **Aggregate Total Scores**
	```csharp
	foreach (var profile in profiles)
	{
		var qualityScore = qualityFactors.Average(f => f.NormalizedScore * f.Weight);
		var growthScore = growthFactors.Average(f => f.NormalizedScore * f.Weight);
		var valueScore = valueFactors.Average(f => f.NormalizedScore * f.Weight);
		var momentumScore = momentumFactors.Average(f => f.NormalizedScore * f.Weight);

		profile.TotalScore = qualityScore + growthScore + valueScore + momentumScore;
	}
	```

#### **Phase 5: Ranking and Output**

11. **Sort and Create Ranked Result**
	```csharp
	var rankedSecurities = profiles
		.OrderByDescending(p => p.TotalScore)
		.Select((p, index) => new RankedSecurity
		{
			Symbol = p.Symbol,
			Name = p.Name,
			Sector = p.Sector,
			TotalScore = p.TotalScore,
			Factors = [...],
			Rank = index + 1
		})
		.ToList();

	var result = new RankedResult
	{
		Strategy = "Quality-Growth",
		Securities = rankedSecurities,
		TotalCount = profiles.Count,
		ExcludedCount = excludedCount,
		ComputedDate = DateTime.UtcNow
	};
	```

12. **Console Output**
	```csharp
	Console.WriteLine($"=== Yosoku {strategy} Ranking ===");
	Console.WriteLine($"Total Securities: {result.TotalCount}");
	Console.WriteLine($"Excluded: {result.ExcludedCount}");
	Console.WriteLine();

	foreach (var sec in result.Securities.Take(25))
	{
		Console.WriteLine($"{sec.Rank}. {sec.Symbol} ({sec.Name}) - Score: {sec.TotalScore:F2}");
	}
	```

---

## 4. Null Handling Strategy

### 4.1 Critical vs. Non-Critical Metrics

```csharp
/// <summary>
/// Critical metrics required for scoring. If missing, security is excluded.
/// </summary>
private static readonly HashSet<string> CriticalMetrics = new()
{
	"TotalRevenue",      // Must have revenue data
	"NetIncome",         // Must have income data
};

/// <summary>
/// Non-critical metrics. If missing, use sector median or exclude from that factor only.
/// </summary>
private static readonly HashSet<string> OptionalMetrics = new()
{
	"PERatio",
	"DividendYield",
	"Beta",
};
```

### 4.2 Imputation Strategy

```csharp
public class NullHandlingService
{
	/// <summary>
	/// Imputes missing values using sector medians.
	/// </summary>
	public async Task<decimal> ImputeMissingValueAsync(
		SecurityProfile profile, 
		string metricName,
		List<SecurityProfile> allProfiles)
	{
		// Find sector peers
		var sectorPeers = allProfiles
			.Where(p => p.Sector == profile.Sector && p.Symbol != profile.Symbol)
			.ToList();

		if (sectorPeers.Count < 3)
		{
			// Not enough peers, exclude security from this factor
			return default;
		}

		// Calculate sector median
		var values = sectorPeers.Select(p => p.GetMetricValue(metricName))
			.Where(v => v.HasValue)
			.ToList();

		if (!values.Any())
		{
			return default;
		}

		return values.OrderBy(v => v.Value).Median();
	}
}
```

---

## 5. File Structure

```
Yosoku/
├── src/
│   └── Yosoku.Core/
│       ├── Models/
│       │   ├── SecurityProfile.cs          # Unified data model
│       │   ├── FactorResult.cs             # Z-score container
│       │   └── RankedResult.cs             # Final ranking output
│       ├── Interfaces/
│       │   ├── IDataProvider.cs            # Data abstraction
│       │   ├── IScoreCalculator.cs         # Z-score logic
│       │   ├── IScoringStrategy.cs         # Strategy contract
│       │   └── IScoringEngine.cs           # Engine orchestration
│       ├── Strategies/
│       │   ├── BaseScoringStrategy.cs      # Abstract base strategy
│       │   ├── QualityStrategy.cs          # Quality factor implementation
│       │   ├── GrowthStrategy.cs           # Growth factor implementation
│       │   ├── ValueStrategy.cs            # Value factor implementation
│       │   └── MomentumStrategy.cs         # Momentum factor implementation
│       ├── Calculators/
│       │   ├── ZScoreCalculator.cs         # Z-score normalization
│       │   └── SectorNeutralCalculator.cs  # Sector-specific scaling
│       └── Engine/
│           └── ScoringEngine.cs            # Main orchestration logic
├── src/Yosoku.AlphaVantage/
│   ├── Models/                             # Existing Alpha Vantage models
│   │   ├── IncomeStatement.cs
│   │   ├── BalanceSheet.cs
│   │   ├── CashFlow.cs
│   │   └── CompanyOverview.cs
│   └── IAlphaVantageClient.cs             # Existing API client interface
└── tests/
	└── Yosoku.Core.Tests/
		└── Strategies/                     # Strategy unit tests
```

---

## 6. Extension Points for Future Factors

### Adding a New Factor (e.g., "Momentum")

1. **Define the metrics** in `MomentumStrategy.GetMetricNames()`
2. **Implement scoring logic** in `CalculateScoresAsync()`
3. **Register the strategy** with the engine:
   ```csharp
   engine.AddStrategy(new MomentumStrategy());
   ```

### Adding a New Scoring Dimension

1. Create new strategy implementing `IScoringStrategy`
2. Define weight in strategy constructor
3. Include in total score calculation in `ScoringEngine.ExecuteAsync()`

---

## 7. Summary

This architecture provides:

✅ **Separation of Concerns** - Clear boundaries between data, normalization, scoring, and output  
✅ **Strategy Pattern** - Dynamic swapping between Quality-Growth, Value-Momentum models  
✅ **Robust Null Handling** - Exclusion or imputation strategies for missing data  
✅ **Dependency Injection** - Testable, decoupled components  
✅ **Extensibility** - Easy to add new factors without rewriting core engine  

The design is ready for implementation and testing.
