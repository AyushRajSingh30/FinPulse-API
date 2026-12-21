# FinPulse API Documentation

> **Live OpenAPI / Swagger Specification**  
> - Swagger UI (Development or `Swagger:Enabled=true`): `/swagger`  
> - OpenAPI JSON (for Postman / Scalar / Redoc import): `/swagger/v1/swagger.json`

---

## 1. Versioning & Base URL

All endpoints are versioned using URL segments (and optionally `x-api-version` header or `api-version` query parameter):

```text
/api/v1/{Controller}
```

---

## 2. Authentication & Session Lifecycle

- **Bearer JWT**: Protected endpoints require `Authorization: Bearer <accessToken>`.
- **Refresh Cookie**: `POST /api/v1/ReferenceToken/refresh` reads the HttpOnly `refreshToken` cookie and issues a fresh access token.
- **Logout**: `POST /api/v1/Auth/logout` revokes the refresh token and clears the cookie.
- **MCP Access Tokens**: External AI/MCP clients authenticate via scoped tokens managed under `/api/v1/McpToken`.

---

## 3. Standard Response Envelope & Status Codes

Every JSON endpoint (via `BaseController.ExecuteAsync`) returns:

```json
{
  "message": "Overview dashboard fetched successfully.",
  "isError": false,
  "data": { ... }
}
```

| Status Code | Meaning |
| :--- | :--- |
| `200 OK` | Request succeeded |
| `201 Created` | Resource created |
| `400 Bad Request` | Validation failure or business rule violation (e.g., overpayment without adjustment confirmation) |
| `401 Unauthorized` | Missing, expired, or invalid JWT |
| `403 Forbidden` | Insufficient role or permission |
| `404 Not Found` | Resource ID not found for the authenticated user |
| `429 Too Many Requests` | Rate limit exceeded |

---

## 4. Enum Serialization

`MvcSetup` enables `JsonStringEnumConverter` globally:
- **Responses**: Enums always serialize as string names (e.g., `"Expense"`, `"UPI"`, `"Monthly"`, `"FixedDeposit"`, `"FamilyLoan"`, `"Active"`).
- **Requests**: Both string names and underlying integer enum values are accepted.

---

## 5. Module Endpoints & Financial Rules

### A. Overview (`/api/v1/Overview`)
- `GET /api/v1/Overview/dashboard` — Executive Net Worth, verified vs. estimated assets, loan + credit card liabilities, monthly cashflow, emergency runway, upcoming loan payments, upcoming maturities, and goal progress.
- `POST /api/v1/Overview/snapshots/capture` — Upserts the current month's Net Worth snapshot.
- **Formula**: `Net Worth = Total Assets - (Loan Outstanding + Credit Card Outstanding)`. Expenses are never counted as assets or liabilities.

### B. Expense Tracker (`/api/v1/Finance`)
- **Transactions**: `GET/POST /api/v1/Finance/transactions`, `GET/PUT/DELETE /api/v1/Finance/transactions/{id}`, `GET /api/v1/Finance/export` (CSV)
- **Analytics**: `GET /api/v1/Finance/dashboard`, `monthly-summary`, `yearly-summary`, `category-summary`, `payment-method-summary`
- **Management**: `/api/v1/Finance/credit-cards`, `/api/v1/Finance/categories`, `/api/v1/Finance/budgets`, `/api/v1/Finance/recurring`
- **Formula**: `NetRemaining = TotalIncome - TotalExpenses - TotalInvestments`.

### C. Loans & Liabilities (`/api/v1/Loans`)
- `GET /api/v1/Loans/dashboard`, `POST /api/v1/Loans`, `PUT /api/v1/Loans/{id}`, `PATCH /api/v1/Loans/{id}/close`, `PATCH /api/v1/Loans/{id}/reopen`, `DELETE /api/v1/Loans/{id}`
- `GET /api/v1/Loans/transactions`, `GET /api/v1/Loans/{loanId}/transactions`, `POST /api/v1/Loans/transactions`
- `GET /api/v1/Loans/payoff-plan?extraMonthly=0&strategy=Avalanche` (`Avalanche` or `Snowball`)
- **Rule**: `RemainingBalance = TotalBorrowed - TotalRepaid`. Repayments exceeding `RemainingBalance` are rejected with `400` unless `allowOverpaymentAdjustment: true`.

### D. Wealth, Investments & Goals (`/api/v1/Wealth`)
- `GET /api/v1/Wealth/dashboard`
- **Investments**: `POST /api/v1/Wealth/investments`, `PUT/DELETE /api/v1/Wealth/investments/{id}`, `GET /api/v1/Wealth/investments/{investmentId}/transactions`, `POST /api/v1/Wealth/investments/transactions`
- **Goals & Categories**: `POST /api/v1/Wealth/goals`, `PUT/DELETE /api/v1/Wealth/goals/{id}`, `GET/POST /api/v1/Wealth/goal-categories`, `DELETE /api/v1/Wealth/goal-categories/{id}`
- **Calculations**:
  - **Fixed Deposit**: Quarterly compounding $P \times (1 + r/4)^{4t}$
  - **Recurring Deposit**: Monthly installment compounding estimate
  - **Mutual Funds / Stocks / ETFs**: Tracks invested vs. current market value and XIRR from investment transactions
  - **Goals**: `PercentageFunded = CurrentValuation / TargetAmount * 100` using linked investments without double-counting portfolio totals.

---

## 6. Importing into Postman

1. Start the API locally (`dotnet run --project src/FinPulse.Api/FinPulse.Api.csproj`).
2. Open Postman -> **Import** -> paste `http://localhost:5220/swagger/v1/swagger.json`.
3. Set a Postman environment variable `baseUrl = http://localhost:5220` and `token` from `/api/v1/Auth/login`.
