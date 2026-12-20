### 1. Metric Definitions

All formulas utilize the property mappings defined in the `MASTER_SPECIFICATION.md`.

#### A. 5-Year Average ROIC (Return on Invested Capital)
Measures the average efficiency of capital deployment over a 5-year horizon.
*   **Annual ROIC Formula ($ROIC_t$):**
    $$ROIC_t = \frac{EBIT_t}{TotalAssets_t - TotalCurrentLiabilities_t}$$
*   **5-Year Average Formula ($\overline{ROIC}$):**
    $$\overline{ROIC} = \frac{1}{5} \sum_{t=1}^{5} ROIC_t$$
*   **Data Handling:**
    *   **Nulls:** If any of the 5 years of data for $EBIT$, $TotalAssets$, or $TotalCurrentLiabilities$ are `null`, the security is excluded from the universe.
    *   **Zero/Negative Denominator:** If $(TotalAssets_t - TotalCurrentLiabilities_t) \le 0$, $ROIC_t$ is set to $0$ to prevent division by zero and to avoid skewing the mean with extreme values.

#### B. 3-Year EPS CAGR (Earnings Per Share Compound Annual Growth Rate)
Measures the compounded growth rate of Net Income over a 3-year period.
*   **Formula:**
    $$EPS\_CAGR = \left( \frac{NetIncome_{t}}{NetIncome_{t-3}} \right)^{\frac{1}{3}} - 1$$
*   **Data Handling:**
    *   **Nulls:** If $NetIncome_t$ or $NetIncome_{t-3}$ is `null`, the security is excluded.
    *   **Negative/Zero Base:** If $NetIncome_{t-3} \le 0$, the CAGR is mathematically undefined. In this case, the metric is assigned the **Growth Floor** value (see Section 2).

#### C. 3-Year Revenue CAGR (Revenue Compound Annual Growth Rate)
Measures the compounded growth rate of Total Revenue over a 3-year period.
*   **Formula:**
    $$Rev\_CAGR = \left( \frac{TotalRevenue_{t}}{TotalRevenue_{t-3}} \right)^{\frac{1}{3}} - 1$$
*   **Data Handling:**
    *   **Nulls:** If $TotalRevenue_t$ or $TotalRevenue_{t-3}$ is `null`, the security is excluded.
    *   **Negative/Zero Base:** If $TotalRevenue_{t-3} \le 0$, the CAGR is assigned the **Growth Floor** value.

#### D. FCF/Net Income Ratio (Cash Conversion)
Measures the quality of earnings by comparing Free Cash Flow to Net Income.
*   **Formula:**
    $$FCF\_Ratio = \frac{OperatingCashflow_t - CapitalExpenditures_t}{NetIncome_t}$$
*   **Data Handling:**
    *   **Nulls:** If any component is `null`, the security is excluded.
    *   **Zero/Negative Net Income:** If $NetIncome_t \le 0$, the ratio is set to $0$ to prevent extreme positive/negative outliers from skewing the sector distribution.

---

### 2. Statistical Normalization (Z-Score & Floor Logic)

The `IScoreCalculator` must transform raw values into Z-scores using the **Sector Median** to ensure sector-neutrality.

#### A. Z-Score Calculation
For a security $i$ in sector $S$, the Z-score for metric $m$ is:
$$Z_{i,m} = \frac{x_{i,m} - \text{Median}(x_{S,m})}{\text{StdDev}(x_{S,m})}$$

#### B. Growth Floor Logic
To prevent extreme negative growth outliers from disproportionately penalizing a security's Z-score, we implement a **Growth Floor** ($\text{Floor}_{growth}$).
*   **Definition:** $\text{Floor}_{growth}$ is defined as the 5th percentile of the sector's growth distribution for that metric.
*   **Application:** If $x_{i,m} < \text{Floor}_{growth}$, then $x_{i,m}$ is replaced by $\text{Floor}_{growth}$ before calculating the Z-score.

---

### 3. Sector-Neutralization

Normalization must be performed within each sector to identify leaders relative to their industry peers.
*   **Method:** For every metric $m$, the population used to calculate $\text{Median}(x_{S,m})$ and $\text{StdDev}(x_{S,m})$ must be restricted to the subset of securities where `CompanyOverview.Sector` matches the target security's sector.

---

### 4. Aggregation (Total Score)

The `IScoringStrategy` will aggregate the individual `FactorResult` Z-scores into a single `TotalScore` using the assigned weights $w_j$. This process must account for the directionality of each metric.

#### A. Directionality Adjustment
Before summation, each Z-score must be adjusted based on whether the underlying metric is "Higher is Better" or "Lower is Better." We define a directionality coefficient $d_j$ for each factor $j$:

*   **$d_j = 1$ (Direct):** For metrics where a higher value is preferred (e.g., ROIC, EPS CAGR, Revenue CAGR, FCF/NI).
*   **$d_j = -1$ (Inverse):** For metrics where a lower value is preferred (e.g., PEG Ratio).

The adjusted Z-score ($Z'_{j}$) is calculated as:
$$Z'_{j} = d_j \cdot Z_j$$

#### B. Weighted Z-Score Summation
The engine calculates the weighted sum of the adjusted Z-scores:
$$Z_{weighted} = \sum_{j=1}^{n} (w_j \cdot Z'_{j})$$
*Where $w_j$ is the weight assigned to factor $j$, and $\sum w_j = 1$.*

#### C. Final Score Mapping (0-100)
To convert the weighted Z-score into a human-readable score between 0 and 100, we use a Sigmoid-based scaling function. This handles the unbounded nature of Z-scores and maps the distribution to a standard 0-100 range:
$$\text{TotalScore} = \frac{100}{1 + e^{-Z_{weighted}}}$$

*   **Interpretation:**
    *   A $Z_{weighted}$ of $0$ (average performance) results in a `TotalScore` of $50$.
    *   A high positive $Z_{weighted}$ (outperforming the sector) asymptotically approaches $100$.
    *   A high negative $Z_{weighted}$ (underperforming the sector) asymptotically approaches $0$.

---