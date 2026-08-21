# Project Rules & Standards for taskmanager

## ASP.NET Core Web API Versioning Rule

### 1. Mandatory Versioning Annotations

- Every API controller must be decorated with `[ApiVersion("X.Y")]` (or `[ApiVersionNeutral]` for endpoints like health checks).
- Route attributes for versioned controllers MUST follow the standard pattern:
  `[Route("api/v{version:apiVersion}/[controller]")]`

### 2. Multi-Reader Strategy

- Application setup MUST register combined version readers (`UrlSegmentApiVersionReader`, `HeaderApiVersionReader("x-api-version")`, `QueryStringApiVersionReader("api-version")`) in `MvcSetup.cs`.

### 3. Versioning Decision Scenarios

- **Public / External APIs**: Use URI Path Segment (`/api/v1/resource`) for clear routing, caching, and SDK generation.
- **SPA & Mobile Clients**: Support Header Versioning (`x-api-version: 1.0`) so clients can update API version in centralized interceptors without altering route endpoints.
- **Internal Testing**: Support Query Parameter (`?api-version=1.0`) for quick manual browser and cURL testing.

### 4. Breaking vs Non-Breaking Change Rules

- **Breaking Changes** (field removal, property rename, changing data types, new mandatory params): **MUST** introduce a new Major Version (e.g. `v1.0` -> `v2.0`). Do not modify or delete existing contract attributes in supported versions.
- **Non-Breaking Changes** (adding optional DTO fields, adding new endpoints): Can be added to the active minor version without breaking existing consumers.

### 5. Deprecation Policy

- When phasing out old versions, add `[ApiVersion("1.0", Deprecated = true)]` to signal deprecation via `api-deprecated-versions` response headers before eventual sunset.

## Method Ordering Rule

All methods inside files of the codebase (e.g. Controllers, Services, Repositories, Interfaces) must be organized in the following order:

1. Constructors / Initialization
2. Creation / Registration methods (e.g., `CreateAsync`, `Register...`, `Invite...`)
3. Retrieval / Get methods (e.g., `Get...`)
4. Update / Save methods (e.g., `Update...`, `Verify...`, `AcceptInvite...`)
5. Deletion / Remove methods (e.g., `Delete...`)

## AutoMapper Usage Rule

- Whenever mapping between DTOs and Domain Entities (or vice-versa), AutoMapper (`IMapper`) **MUST** be used in a proper, clean way instead of manually mapping property by property.
- Configure all map profiles inside `MappingProfile.cs` (`src/taskmanager.Application/Mapper/MappingProfile.cs`).
- Mappings inside `MappingProfile.cs` **MUST** be organized into clean, dedicated feature/domain sections (e.g. `// User Mappings`, `// Company Mappings`, `// Task Mappings`).
- Inject `IMapper` into application services and use `_mapper.Map<TDestination>(src)` for new instances or `_mapper.Map(src, dest)` for updating existing entities.

## Logging & Exception Handling Rule (Try-Catch-Finally)

- All primary business and data methods inside Services and Repositories MUST follow the standardized `try-catch-finally` pattern with execution timing:
  - Start `Stopwatch` at entry and log method execution start using `LogMessages.MethodExecutionStart`.
  - `catch (Exception ex)`: Enrich logger with `LoggingProperties`, log `LogMessages.ErrorOccurred`, and re-throw exception.
  - `finally`: Log method execution completion and elapsed milliseconds using `LogMessages.MethodExecutionEnd`.

## Repository Filter Encapsulation Rule

- For query and filtering methods (e.g. `GetTasksAsync`, `GetUsersAsync`, `GetCompaniesAsync`), MongoDB filter construction logic MUST NOT be written inline in repositories.
- Filter logic MUST be encapsulated in static filter helper classes located inside `src/taskmanager.Infrastructure/Filter/` (e.g., `User.cs`, `Company.cs`, `Task.cs`).

## Data Abstraction & DTO Response Rule (Entity Isolation)

- Domain Entities (e.g. `Users`, `Company`, `TaskItem`) **MUST NEVER** be returned directly to the API responses or UI clients.
- Entities are strictly internal to the database and domain layers.
- Always map Domain Entities to dedicated Response DTOs (e.g. `UserListDto`, `CompanyListDto`, `TaskResponseDto`) using AutoMapper before returning values from Application Services to Controllers.
