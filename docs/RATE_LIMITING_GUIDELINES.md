# ðŸ›¡ï¸ ASP.NET Core Web API Rate Limiting Guidelines & Architecture

## 1. Executive Summary & Overview

Production-grade **Rate Limiting** is fully integrated into the API using Microsoft's modern, built-in rate limiting middleware (`Microsoft.AspNetCore.RateLimiting` & `System.Threading.RateLimiting`).

Rate limiting protects application availability, guards against Distributed Denial of Service (DDoS) attempts, prevents brute-force login and 2FA OTP attacks, and ensures fair resource distribution across clients.

---

## 2. ðŸ›¡ï¸ Rate Limiting Architecture & Policy Strategies

The rate limiting middleware is configured using a **Partitioned Multi-Policy Strategy** in `RateLimitingSetup.cs`:

### 2.1 Policy Breakdown

| Policy Name                          | Strategy Type      | Default Limits                | Target Endpoints & Purpose                                                                                                                              |
| :----------------------------------- | :----------------- | :---------------------------- | :------------------------------------------------------------------------------------------------------------------------------------------------------ |
| **Global Limiter (`global-policy`)** | **Sliding Window** | `100` req / `60`s per IP/User | Applied to all general API controllers and endpoints by default. Partitioned by Client IP or Authenticated User ID.                                     |
| **Auth Policy (`auth-policy`)**      | **Fixed Window**   | `10` req / `60`s per IP       | Applied via `[EnableRateLimiting("auth-policy")]` on sensitive authentication routes (`AuthController.cs`) to prevent credential stuffing and OTP spam. |
| **Health Policy (`health-policy`)**  | **Fixed Window**   | `50` req / `60`s per IP       | Applied via `.RequireRateLimiting("health-policy")` on the `/health` check endpoint.                                                                    |

---

## 3. ðŸš¨ Custom `429 OnRejected` Callback & Headers

When a client exceeds their permitted request threshold, the `OnRejected` delegate executes:

1. **HTTP Status Code**: Sets **`429 Too Many Requests`**.
2. **RFC Standard Header**: Returns **`Retry-After: 60`** (seconds until window reset).
3. **Structured JSON Response**:
   ```json
   {
     "message": "Too many requests. Please try again after 60 seconds.",
     "isError": true,
     "statusCode": 429
   }
   ```
4. **Diagnostic Logging**: Logs rate limit violations via Serilog (`Log.Warning`) with client IP, target endpoint, and correlation properties.

---

## 4. âš™ï¸ Environment Configuration

Rate limit thresholds are fully configurable per environment in `appsettings.json` and `appsettings.Development.json` without requiring code recompilation:

```json
"RateLimiting": {
  "PermitLimit": 100,
  "WindowInSeconds": 60,
  "AuthPermitLimit": 10,
  "AuthWindowInSeconds": 60,
  "HealthPermitLimit": 50,
  "HealthWindowInSeconds": 60
}
```

---

## 5. ðŸ“ Key Source Files

- **`src/taskmanager.Api/Startup/RateLimitingSetup.cs`** `[NEW]`: Configures partitioned sliding & fixed window policies and the custom 429 `OnRejected` handler.
- **`src/taskmanager.Api/Program.cs`**: Registers `builder.Services.AddRateLimitingConfiguration(...)` and pipeline middleware `app.UseRateLimiter()`.
- **`src/taskmanager.Api/Startup/HealthCheckSetup.cs`**: Added `.RequireRateLimiting("health-policy")` to `/health`.
- **`src/taskmanager.Api/Controllers/AuthController.cs`**: Decorated class with `[EnableRateLimiting("auth-policy")]`.

---

## 6. ðŸ§ª Testing Rate Limits with `k6.js`

To run the load testing and rate limit verification script:

```powershell
# Run k6 load test script against local API
.\k6-v0.54.0-windows-amd64\k6.exe run -e TARGET_ENV=local C:\Users\ayush.singh\Music\Ayush\k6.js
```

### Expected `k6.js` Summary Output

```text
========================================================================================
                          ðŸ“Š RATE LIMIT TEST SUMMARY REPORT
========================================================================================
  Target Environment  : LOCAL
  Total Requests Sent : 300
  Avg Response Time   : 4.12 ms
  P95 Response Time   : 12.50 ms
----------------------------------------------------------------------------------------
  STATUS CHECKS BREAKDOWN:
  * [LOCAL API] Status 200 OK (Allowed)       : 50 Passed (100%) | 0 Failed
  * [LOCAL API] Status 429 Rate Limited       : 250 Passed | 0 Failed
========================================================================================
```
