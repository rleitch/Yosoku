| Pillar | Weight | Factors (source fields) | Direction |
|---|---|---|---|
| **1. Capital Efficiency** | **30%** | ROIC (70%) and ROE (30%), built from `Ebit`, `IncomeTaxExpense`, `IncomeBeforeTax`, `NetIncome`, `TotalShareholderEquity`, `ShortLongTermDebtTotal`, `CashAndShortTermInvestments` | Higher is better |
| **2. Margin Profile** | **25%** | Operating margin, gross margin, FCF margin (`OperatingIncome`, `GrossProfit`, `OperatingCashflow`, `CapitalExpenditures`, `TotalRevenue`) | Higher is better |
| **3. Earnings Quality** | **15%** | Accrual ratio, FCF/Net Income conversion (`NetIncome`, `OperatingCashflow`, `TotalAssets`) | Lower accruals, higher conversion |
| **4. Durability** | **15%** | 5-year revenue CAGR, operating-margin volatility, ROIC volatility | Higher growth, lower volatility |
| **5. Capital Allocation & Price** | **15%** | FCF yield, net shareholder yield, share dilution (`PaymentsForRepurchaseOfCommonStock`, `DividendPayout`, `CommonStockSharesOutstanding`, `Close`) | Higher yield, lower dilution |

The model has four stages: a hard-filter gate, factor engineering, sector-aware robust normalization, and a weighted geometric aggregation. Every factor is a ratio, so absolute company size does not enter the score directly.

---

## 1. Universe Definition and Gating (Stage 1)

A company must pass every gate below to be scored. The gates are non-compensatory.

- **Mid-cap band:** $2\text{B} \le \text{MarketCapitalization} \le 10\text{B}$ (parameterized; `CompanyOverview`).
- **Asset type:** `AssetType = "Common Stock"`. ETFs are excluded.
- **Sector exclusion:** Financials and Real Estate are excluded or scored in a separate model. Gross profit, capex, and invested capital are not comparable for them.
- **Currency consistency:** `ReportedCurrency` is identical across all statements used.
- **History:** at least 5 annual reports and 4 consecutive quarterly reports, with no gaps.
- **Solvency screen:** $\text{TotalShareholderEquity} > 0$ and $\text{Ebit}/\text{InterestExpense} \ge 2$ (interest coverage). Companies with zero interest expense pass automatically.
- **Profitability floor:** TTM operating income > 0 and TTM `OperatingCashflow` > 0.

---

## 2. Feature Engineering (Stage 2)

### 2.1 Conventions

- **TTM values:** for flow items, $X_{TTM} = \sum_{i=1}^{4} X_{Q_i}$ over the latest four `QuarterlyReports`. Balance-sheet items use the latest quarter.
- **Averages:** balance-sheet denominators use $\bar{B} = \tfrac{1}{2}(B_{t} + B_{t-1})$ to reduce timing distortion.
- **Capex sign:** Alpha Vantage typically reports `CapitalExpenditures` as a positive outflow. Use $|\text{CapitalExpenditures}|$ to remain sign-agnostic.
- **Missing values:** a null is treated as missing, never as zero, except for optional items (for example, `InterestExpense`).

### 2.2 Core Building Blocks

**Effective tax rate**, clipped to avoid distortions:

$$t = \text{clip}\left(\frac{\text{IncomeTaxExpense}}{\text{IncomeBeforeTax}},\ 0,\ 0.35\right)$$

If the denominator is non-positive, use the statutory rate of $t = 0.21$.

**NOPAT:**
$$\text{NOPAT} = \text{Ebit}\times(1-t)$$

**Invested capital**, using the financing approach with excess cash removed:

$$IC = \text{TotalShareholderEquity} + \text{DebtTotal} - \text{CashAndShortTermInvestments}$$

where $\text{DebtTotal} = \text{ShortLongTermDebtTotal}$. If that field is null, use $\text{ShortTermDebt} + \text{LongTermDebt} + \text{CapitalLeaseObligations}$. Floor $IC$ at 5% of `TotalAssets` to prevent denominator collapse in companies with large cash balances.

**Free cash flow:**
$$FCF = \text{OperatingCashflow} - |\text{CapitalExpenditures}|$$

**SBC-adjusted FCF**, so that dilutive pay is treated as a real cost:
$$FCF^{adj} = FCF - \text{StockBasedCompensation}$$

**Enterprise value:**
$$EV = \text{MarketCap} + \text{DebtTotal} - \text{CashAndShortTermInvestments}$$

Historical market cap is $\text{Close}\times\text{CommonStockSharesOutstanding}$, using `Close` from the daily series.

### 2.3 Factor Formulas

| Factor | Formula |
|---|---|
| **ROIC** | $\dfrac{NOPAT_{TTM}}{\overline{IC}}$ |
| **ROE** | $\dfrac{\text{NetIncome}_{TTM}}{\overline{\text{TotalShareholderEquity}}}$ |
| **Operating margin** | $\dfrac{\text{OperatingIncome}_{TTM}}{\text{TotalRevenue}_{TTM}}$ |
| **Gross margin** | $\dfrac{\text{GrossProfit}_{TTM}}{\text{TotalRevenue}_{TTM}}$ |
| **FCF margin** | $\dfrac{FCF^{adj}_{TTM}}{\text{TotalRevenue}_{TTM}}$ |
| **Accrual ratio** (lower is better) | $\dfrac{\text{NetIncome} - \text{OperatingCashflow}}{\overline{\text{TotalAssets}}}$ |
| **Cash conversion** | $\text{clip}\left(\dfrac{FCF_{TTM}}{\text{NetIncome}_{TTM}},\ 0,\ 2\right)$ |
| **Revenue CAGR** | $\left(\dfrac{Rev_{t}}{Rev_{t-5}}\right)^{1/5}-1$ |
| **Margin stability** | $-\sigma\left(\text{OpMargin}_{t-9..t}\right)$ across annual reports |
| **ROIC stability** | $-\sigma\left(\text{ROIC}_{t-9..t}\right)$ |
| **FCF yield** | $\dfrac{FCF^{adj}_{TTM}}{EV}$ |
| **Net shareholder yield** | $\dfrac{|\text{DividendPayout}| + |\text{PaymentsForRepurchaseOfCommonStock}| - \text{ProceedsFromIssuanceOfCommonStock}}{\text{MarketCap}}$ |
| **Dilution** (lower is better) | $\dfrac{\text{CommonStockSharesOutstanding}_t}{\text{CommonStockSharesOutstanding}_{t-3}}^{1/3}-1$ |

### 2.4 Treatment of Depreciation and Capex

- **Reconciliation check:** verify $\text{Ebitda} \approx \text{Ebit} + \text{DepreciationAndAmortization}$. Flag companies deviating by more than 5% as data-quality failures.
- **Reinvestment intensity:** $\text{Capex}/\text{DepreciationDepletionAndAmortization}$ is used as a diagnostic. A multi-year ratio persistently below 0.7 suggests under-investment that inflates FCF, so apply a 10% score haircut to the FCF-based factors.
- **Maintenance capex proxy:** $\min(|\text{Capex}|, \text{D\&A})$. It is used only in a robustness variant (owner earnings), not in the base score.

---

## 3. Normalization (Stage 3)

Because every factor is a ratio, a $1B-revenue company and a $500M-revenue company are measured per dollar of revenue, assets, or capital. The remaining distortions are handled as follows.

1. **Winsorize** each factor cross-sectionally at the 1st and 99th percentiles.
2. **Sector-relative robust z-score**, grouped by `Sector` from `CompanyOverview`:
$$z_{i} = \frac{x_{i} - \text{median}(x)}{1.4826\cdot \text{MAD}(x)},\quad z_i \in [-3, 3]$$
Median and MAD are used instead of mean and standard deviation because financial ratios are heavy-tailed. If a sector has fewer than 15 members, blend 50/50 with the full-universe z-score.
3. **Size neutralization (optional but recommended):** regress each $z$ on $\ln(\text{TotalRevenue}_{TTM})$ and retain the residual. This removes any residual scale effect, such as a structural margin advantage for larger firms.
4. **Percentile mapping:** convert each pillar composite to a percentile $p_k \in [0.01, 1]$. Flooring at 0.01 prevents a single zero from collapsing the geometric score.
5. **Time blending:** for level factors (ROIC, margins), use $0.5\times\text{TTM} + 0.5\times\text{5-year average}$ to reduce cyclical noise.
6. **Missing data:** require at least 70% factor coverage per pillar. Otherwise impute the sector median and subtract 0.25 from that factor's z-score as a penalty.
7. **Negative denominators:** for example, negative equity or negative EV. Assign the worst percentile instead of computing a meaningless ratio.

---

## 4. Aggregation Logic (Stage 4)

### 4.1 Within a Pillar: Weighted Sum of Z-Scores

Factors inside a pillar measure the same underlying trait, so they can compensate for each other. For example, ROIC and ROE are both measures of capital returns. Pillar $k$ is:

$$Z_k = \sum_{j} w_{kj}\, z_{kj},\qquad \sum_j w_{kj}=1$$

Use equal weights unless stated in the table above (ROIC 0.7, ROE 0.3).

### 4.2 Across Pillars: Weighted Geometric Mean

$$S_i = \prod_{k=1}^{5} p_{ik}^{\,w_k},\quad w = (0.30,\ 0.25,\ 0.15,\ 0.15,\ 0.15)$$

**Rationale:**

- **Non-compensatory by design.** A firm with exceptional margins but a poor cash conversion record is penalized multiplicatively. An arithmetic sum would allow one pillar to mask a structural weakness.
- **Fits the long-term objective.** Long-term compounding requires all of these attributes at once: high returns, cash backing, durability, and disciplined allocation.
- **Pillar weights reflect hierarchy.** Capital efficiency and margins (55% combined) are the primary definition of "profitable." Valuation and allocation carry only 15% so the model remains a profitability ranking rather than a value screen.
- **Alternative considered:** a pure multi-stage filter (for example, top quartile on every pillar) is more transparent but discards rank information and is brittle at thresholds. The hybrid of gates plus geometric scoring keeps the strengths of both.

### 4.3 Final Ranking

Rank companies by $S_i$ in descending order. Select the top decile or top 30 names. Apply a rank-buffer rule for turnover control: an incumbent is retained until its rank falls below the top 20%.

---

## 5. Validation and Implementation Safeguards

- **Look-ahead bias:** the data lacks filing dates. In backtests, make statements available only **90 days after** `FiscalDateEnding` for annual and **45 days** for quarterly reports.
- **Survivorship bias:** `CompanyOverview` is a current snapshot. Reconstruct historical market cap from price and shares, and acknowledge that delisted names are absent.
- **Performance metrics:** monthly rank information coefficient (Spearman) against forward 12-month returns from `AdjustedClose`, decile return spreads, and turnover.
- **Robustness:** perturb pillar weights by ±5 points and confirm the top-quintile overlap stays above 80%. Compare the geometric score against an arithmetic variant.
- **Anomaly checks:** flag negative revenue, fiscal-date gaps over 120 days, and amended restatements that shift prior-year ratios by more than 50%.

This is a quantitative framework and not personalized investment advice. I am not a financial advisor, so validate it independently before committing capital.