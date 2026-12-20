### 1. Data Models

To ensure high performance and a clean domain model, we will decouple the raw API responses from the processing models.

#### `SecurityProfile`
This is the "Aggregate Root" for a single security. It provides a unified view of the company's financial health by flattening the hierarchical API responses into a single, easy-to-query object.

```csharp
public record SecurityProfile(
    string Symbol,
    string Name,
    string Sector,
    string Industry,
    decimal MarketCapitalization,
    IncomeStatement LatestIncomeStatement,
    BalanceSheet LatestBalanceSheet,
    CashFlow LatestCashFlow,
    CompanyOverview Overview
);
```

#### `FactorResult`
A granular object representing the outcome of a single metric calculation. This allows the UI to show not just the final score, but *why* a company scored highly (e.g., "High ROE").

```csharp
public record FactorResult(
    string MetricName,
    decimal RawValue,
    double ZScore
);
```

#### `RankedResult`
The final output of the engine, representing a single entry in the final leaderboard.

```csharp
public record RankedResult(
    string Symbol,
    string Name,
    double TotalScore,
    IReadOnlyList<FactorResult> FactorBreakdown
);
```

---

### 2. Interface Contracts

We will use interface-driven design to ensure the engine is "Open-Closed": open for new scoring models (strategies), but closed to modification of the core engine.

#### `IDataProvider`
An abstraction over `IAlphaVantageClient`. This prevents the scoring engine from being tightly coupled to the AlphaVantage API structure and handles the complexity of aggregating multiple asynchronous calls.

```csharp
public interface IDataProvider
{
    /// <summary>
    /// Aggregates all required financial statements and overview data into a single profile.
    /// </summary>
    Task<SecurityProfile> GetSecurityProfileAsync(string symbol, CancellationToken ct = default);
    
    /// <summary>
    /// Fetches a collection of profiles for a given universe of symbols.
    /// </summary>
    Task<IEnumerable<SecurityProfile>> GetSecurityProfilesAsync(IEnumerable<string> symbols, CancellationToken ct = default);
}
```

#### `IScoringStrategy`
The core of the Strategy Pattern. To add "Momentum" or "Value" later, you simply implement this interface and register it in the DI container.

```csharp
public interface IScoringStrategy
{
    string Name { get; }
    
    /// <summary>
    /// Defines which metrics this strategy cares about (e.g., "ReturnOnEquity", "DebtToEquity").
    /// </summary>
    IEnumerable<string> RequiredMetrics { get; }

    /// <summary>
    /// Calculates the weighted score for a single security based on its profile.
    /// </summary>
    double CalculateTotalScore(SecurityProfile profile, IEnumerable<FactorResult> factorResults);
}
```

#### `IScoreCalculator`
A utility interface dedicated to the statistical normalization (Z-Score) logic. This allows us to swap out Z-Score for other normalization methods (like Percentile Ranking) without touching the scoring logic.

```csharp
public interface IScoreCalculator
{
    /// <summary>
    /// Normalizes a value based on the distribution of a population.
    /// </summary>
    /// <param name="value">The raw value for the current security.</param>
    /// <param name="population">The collection of all values in the universe for this metric.</param>
    double CalculateZScore(decimal value, IEnumerable<decimal> population);
}
```

---

### 3. Component Workflow

The data flows through a pipeline designed for efficiency and mathematical integrity:

1.  **Ingestion Phase (`IDataProvider`)**:
    *   The `DataProvider` calls `IAlphaVantageClient` for `IncomeStatement`, `BalanceSheet`, `CashFlow`, and `CompanyOverview` in parallel.
    *   It handles "Null/Zero" logic here: if a critical metric is missing, it can decide whether to throw an exception or return a `SecurityProfile` with a "DataIncomplete" flag.
    *   The results are mapped into a `SecurityProfile`.

2.  **Normalization Phase (`IScoreCalculator`)**:
    *   The `ScoringEngine` first collects the raw values for all required metrics across the *entire* universe of securities.
    *   It passes these collections to the `IScoreCalculator` to establish the population mean and standard deviation for each metric.

3.  **Scoring Phase (`ScoringEngine` & `IScoringStrategy`)**:
    *   For each `SecurityProfile`, the engine iterates through the active `IScoringStrategy` implementations.
    *   The strategy extracts the raw values, the `IScoreCalculator` computes the `ZScore`, and the results are wrapped in `FactorResult` objects.
    *   The strategy then applies its internal weights to these Z-scores to produce a single `TotalScore`.

4.  **Presentation Phase (Console UI)**:
    *   The `ScoringEngine` returns a `List<RankedResult>`.
    *   The Console UI iterates through the list, sorting by `TotalScore` descending, and prints a formatted table to the user.

---