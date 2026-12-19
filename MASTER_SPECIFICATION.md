# MASTER SPECIFICATION: Compounding Champion Scoring Model (v2.1)
**Status:** Implementation-Aware (Validated against `Yosoku.AlphaVantage` models)

## 1. Project Overview
**Target Universe:** Russell MidCap Index Constituents.
**Objective:** Identify "Compounding Champions" using a Quality-Growth factor model via the Alpha Vantage API.

## 2. Implementation Dependencies (The "Source of Truth")
All agents must use the following existing C# types and methods.

### 2.1 Core Interface
*   **Source:** `IAlphaVantageClient`
*   **Methods to use:**
    *   `GetCompanyOverview(string ticker, ...)` $\rightarrow$ Returns `CompanyOverview`
    *   `GetIncomeStatements(string symbol, ...)` $\rightarrow$ Returns `CompanyStatements<IncomeStatement>`
    *   `GetBalanceSheets(string symbol, ...)` $\rightarrow$ Returns `CompanyStatements<BalanceSheet>`
    *   `GetCashFlows(string symbol, ...)` $\rightarrow$ Returns `CompanyStatements<CashFlow>`

### 2.2 Property Mapping Table
The following mappings must be used for all calculations.

| Concept | C# Property Path | Source Class | Data Type |
| :--- | :--- | :--- | :--- |
| **Sector** | `Overview.Sector` | `CompanyOverview` | `string` |
| **Industry** | `Overview.Industry` | `CompanyOverview` | `string` |
| **Net Income** | `IncomeStatement.NetIncome` | `IncomeStatement` | `decimal?` |
| **EBIT** | `IncomeStatement.Ebit` | `IncomeStatement` | `decimal?` |
| **Total Revenue** | `IncomeStatement.TotalRevenue` | `IncomeStatement` | `decimal?` |
| **Total Assets** | `BalanceSheet.TotalAssets` | `BalanceSheet` | `decimal?` |
| **Total Liabilities**| `BalanceSheet.TotalLiabilities` | `BalanceSheet` | `decimal?` |
| **Total Equity** | `BalanceSheet.TotalShareholderEquity`| `BalanceSheet` | `decimal?` |
| **Current Liab.** | `BalanceSheet.TotalCurrentLiabilities`| `BalanceSheet` | `decimal?` |
| **Op. Cash Flow** | `CashFlow.OperatingCashflow` | `CashFlow` | `decimal?` |
| **CapEx** | `CashFlow.CapitalExpenditures` | `CashFlow` | `decimal?` |
| **PEG Ratio** | `Overview.PEGRatio` | `CompanyOverview` | `decimal?` |

---

## 3. Mathematical Methodology (For the Quantitative Researcher)

### 3.1. The Pillars & Formulas
All metrics must be calculated using the properties mapped in Section 2.2.

**Pillar I: Capital Efficiency (45%)**
1.  **5-Year Avg ROIC:** 
    *   Calculate Annual $ROIC = \frac{Ebit}{(TotalAssets - TotalCurrentLiabilities)}$
    *   Take the mean of the last 5 `AnnualReports`.
2.  **Cash Conversion (Quality):** $\frac{OperatingCashflow}{NetIncome}$

**Pillar II: Earnings Growth (20%)**
*   **3-Year EPS CAGR:** $\left( \frac{NetIncome_{Current}}{NetIncome_{3YearsAgo}} \right)^{\frac{1}{3}} - 1$
    *   *Note:* Use the `AnnualReports` list from `GetIncomeStatements`.

**Pillar III: Revenue Scalability (15%)**
*   **3-Year Revenue CAGR:** $\left( \frac{TotalRevenue_{Current}}{TotalRevenue_{3YearsAgo}} \right)^{\frac{1}{3}} - 1$

**Pillar IV: Valuation Sanity (20%)**
*   **PEG Factor:** Use the `PEGRatio` provided in `CompanyOverview`.

### 3.2. Normalization (Sector-Neutral Z-Score)
Each score must be transformed using the **Sector Median** (derived from the `Sector` property in `CompanyOverview`).
$$Z_i = \frac{x_i - \text{Median}(x_{sector})}{\text{StdDev}(x_{sector})}$$

---

## 4. Implementation Requirements (For the Software Developer)

### 4.1. Handling Nullables & Errors
*   **Null Coalescence:** Since all financial properties are `decimal?`, you must implement a safety wrapper. If a required property for a pillar is `null`, the entire `Security` object must be flagged as `Invalid` and excluded from the ranking.
*   **Division by Zero:** Implement checks for all denominators (e.g., if `TotalAssets - TotalCurrentLiabilities == 0`).

### 4.2. API Orchestration
*   **Sequence:** `GetCompanyOverview` $\rightarrow$ (Identify Sector) $\rightarrow$ `GetIncomeStatements` $\rightarrow$ `GetBalanceSheets` $\rightarrow$ `GetCashFlows`.
*   **Throttling:** Implement a `Task.Delay` between calls to respect Alpha Vantage rate limits.

### 4.3. Precision
*   All calculations must use the `decimal` type to prevent floating-point errors in financial compounding.

***

**Final Instruction to All Agents:**
*You are strictly forbidden from using property names not defined in the mapping table above. Use the mapped properties to ensure compatibility with the existing codebase.*