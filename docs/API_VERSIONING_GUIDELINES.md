# ASP.NET Core Web API Versioning Guidelines & Scenario Decision Matrix

## 1. Executive Summary & Overview

API Versioning is a critical governance pattern for web APIs. It enables API evolution, allowing new features, refactoring, and breaking changes to be introduced without breaking existing clients.

In **taskmanager API**, versioning is implemented using Microsoft's modern `Asp.Versioning.Http` and `Asp.Versioning.Mvc.ApiExplorer` libraries.

---

## 2. API Versioning Strategies Comparison

There are four primary strategies for passing the API version in HTTP requests:

### 2.1 URI Path Segment Versioning

- **Syntax**: `GET /api/v1/users` or `GET /api/v2/users`
- **Pros**: Explicit, visible in the URL, highly cacheable by CDNs and browsers, widely recognized by public developers.
- **Cons**: Modifies resource URIs (violates pure REST URI immutability theory).

### 2.2 Header Versioning

- **Syntax**: `GET /api/users` with HTTP Header `x-api-version: 2.0`
- **Pros**: Preserves clean URIs, transparent URL structure across versions, easy to route at API Gateway layer.
- **Cons**: Not directly bookmarkable or visible in standard web browser address bars.

### 2.3 Query Parameter Versioning

- **Syntax**: `GET /api/users?api-version=2.0`
- **Pros**: Easy to test in browser or Postman without modifying headers, default fallback friendly.
- **Cons**: Query strings can be stripped or altered by certain proxy setups; clutters URL parameters.

### 2.4 Media Type / Accept Header Versioning (Content Negotiation)

- **Syntax**: `GET /api/users` with HTTP Header `Accept: application/json;v=2.0`
- **Pros**: Pure RESTful implementation (versioning the representation, not the resource).
- **Cons**: Increased client complexity, harder for third-party consumers to discover.

---

## 3. Scenario-Based Decision Matrix

Use the matrix below to determine **which versioning rule and strategy to follow** based on your project scenario:

| Scenario / Use Case                                                   | Recommended Strategy                    | Primary Reason & Governance Rule                                                                                                                 | Implementation Example                              |
| :-------------------------------------------------------------------- | :-------------------------------------- | :----------------------------------------------------------------------------------------------------------------------------------------------- | :-------------------------------------------------- |
| **Scenario A: Public / External REST APIs & SDK Generation**          | **URI Path Segment**                    | Ensures high visibility, clear documentation, reliable CDN caching, and seamless OpenAPI/Swagger SDK code generation for external developers.    | `[Route("api/v{version:apiVersion}/[controller]")]` |
| **Scenario B: Internal Single Page Apps (SPA) & Mobile Clients**      | **Header Versioning (`x-api-version`)** | Allows front-end apps to upgrade API versions via global HTTP interceptors without changing any route constants or API endpoints in client code. | Client Header: `x-api-version: 2.0`                 |
| **Scenario C: Enterprise Microservices & Content Negotiation**        | **Media Type / Accept Header**          | Ideal for fine-grained resource representation versioning between internal services without route duplication.                                   | Header: `Accept: application/json;v=2.0`            |
| **Scenario D: Developer Testing & Ad-Hoc Parameter Overrides**        | **Query Parameter (`?api-version=X`)**  | Allows rapid manual testing in web browsers and cURL without editing HTTP request headers.                                                       | `GET /api/azure/upload?api-version=1.0`             |
| **Scenario E: Enterprise Multi-Client Backend (taskmanager Default)** | **Combined Multi-Reader Strategy**      | Provides maximum flexibility by accepting versions via URL Segment, Header, OR Query String simultaneously.                                      | `ApiVersionReader.Combine(...)` in `MvcSetup.cs`    |

---

## 4. ASP.NET Core Configuration in taskmanager

### 4.1 Dependency Injection Configuration (`MvcSetup.cs`)

```csharp
services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true; // Returns api-supported-versions & api-deprecated-versions headers
    options.ApiVersionReader = ApiVersionReader.Combine(
        new UrlSegmentApiVersionReader(),
        new HeaderApiVersionReader("x-api-version"),
        new QueryStringApiVersionReader("api-version")
    );
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV"; // Formats version as 'v1.0', 'v2.0'
    options.SubstituteApiVersionInUrl = true;
});
```

---

## 5. Controller Implementation Rules & Patterns

### Rule 1: Single Version Controller

Decorate the controller with `[ApiVersion("1.0")]` and the versioned route attribute.

```csharp
[ApiVersion("1.0")]
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
public class UsersController : ControllerBase
{
    [HttpGet]
    public IActionResult GetV1() => Ok("User V1 Response");
}
```

### Rule 2: Multi-Version Controller with Action Mapping

Decorate the controller with multiple versions and map specific actions using `[MapToApiVersion]`.

```csharp
[ApiVersion("1.0")]
[ApiVersion("2.0")]
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
public class ProductsController : ControllerBase
{
    [HttpGet]
    [MapToApiVersion("1.0")]
    public IActionResult GetV1() => Ok(new { name = "Product", price = 100 });

    [HttpGet]
    [MapToApiVersion("2.0")]
    public IActionResult GetV2() => Ok(new { name = "Product", price = 100, currency = "USD" });
}
```

### Rule 3: Separate Controller Per Version (Recommended for Large Refactors)

Keep controllers isolated in versioned namespaces for maintainability.

- `taskmanager.Controllers.V1.AuthController`
- `taskmanager.Controllers.V2.AuthController`

```csharp
namespace taskmanager.Controllers.V2
{
    [ApiVersion("2.0")]
    [ApiController]
    [Route("api/v{version:apiVersion}/[controller]")]
    public class AuthController : BaseController
    {
        // V2 auth logic with breaking changes (e.g., mandatory MFA token)
    }
}
```

### Rule 4: Version-Neutral Endpoints

For endpoints that never change across API versions (such as `/health` or `/ping`), use `[ApiVersionNeutral]`.

```csharp
[ApiVersionNeutral]
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult GetStatus() => Ok(new { status = "Healthy" });
}
```

### Rule 5: Deprecating an API Version

When an old API version is scheduled for retirement, mark it as deprecated:

```csharp
[ApiVersion("1.0", Deprecated = true)]
[ApiVersion("2.0")]
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
public class OrdersController : ControllerBase
{
    // ...
}
```

When `ReportApiVersions = true` is enabled, the HTTP response header will include:

```http
api-deprecated-versions: 1.0
api-supported-versions: 2.0
```

---

## 6. Breaking vs Non-Breaking Change Rules

| Change Type                                  | Impact Level | Versioning Requirement                   | Rule                                                    |
| :------------------------------------------- | :----------- | :--------------------------------------- | :------------------------------------------------------ |
| **Removing an endpoint or DTO property**     | **Breaking** | **Major Version Bump** (`v1.0` â†’ `v2.0`) | Create new version. NEVER delete from existing version. |
| **Renaming an existing field**               | **Breaking** | **Major Version Bump** (`v1.0` â†’ `v2.0`) | Create new version.                                     |
| **Adding a required input parameter**        | **Breaking** | **Major Version Bump** (`v1.0` â†’ `v2.0`) | Create new version.                                     |
| **Changing data type of existing property**  | **Breaking** | **Major Version Bump** (`v1.0` â†’ `v2.0`) | Create new version.                                     |
| **Adding an optional field to response DTO** | Non-Breaking | Minor Version / In-Place                 | Permitted in current version.                           |
| **Adding a new endpoint to controller**      | Non-Breaking | Minor Version / In-Place                 | Permitted in current version.                           |
