# Dotnet DDD Scaffold

This is a .NET Core solution implemented using **Domain-Driven Design (DDD)** and **Clean Architecture**, following **Test-Driven Development (TDD)** principles. The project includes multiple layers (API, Application, Domain, Infrastructure) and is accompanied by various test suites (Unit, Integration, and Acceptance Tests) to ensure robustness and maintainability. It demonstrates best practices for structuring scalable and maintainable applications with a focus on separation of concerns and testability.

## Prerequisites
- .NET 6 SDK or later
- SQLite (for local development) or your preferred database provider
- IDE (e.g., Visual Studio, Rider, or VS Code)

## Setup
1. Clone the repository.
2. Restore dependencies: `dotnet restore`.
3. Run the API: `dotnet run --project API`.
4. Execute tests: `dotnet test`.

## Configuration and Secrets

We commit only safe defaults. Developer-specific settings and secrets are not committed.

### App settings
- Committed: `API/appsettings.json`, `Identity/appsettings.json` contain non-secret placeholders.
- Ignored: `appsettings.Development.json` and other local variants.

Use the provided examples and copy them locally:
```bash
cp API/appsettings.Development.example.json API/appsettings.Development.json
cp Identity/appsettings.Development.example.json Identity/appsettings.Development.json
```
Then edit values as needed.

Alternatively, use environment variables or .NET User Secrets:
```bash
# API
cd API
dotnet user-secrets init
dotnet user-secrets set "POSTGRES_CONNECTION_STRING" "Host=localhost;Port=5432;Database=arta;Username=arta;Password=..."

# Identity
cd ../Identity
dotnet user-secrets init
dotnet user-secrets set "IDENTITY_POSTGRES_CONNECTION_STRING" "Host=localhost;Port=5433;Database=identity;Username=identity;Password=..."
```

When running via Docker Compose, these env vars are already provided in `docker-compose.yml`.

### Docker
- Committed: `API/Dockerfile`, `Identity/Dockerfile`, `docker-compose/docker-compose.yml`, and `docker-compose/docker-compose.override.yml` (no secrets).
- Ignored: local overrides and tooling files (see `.gitignore`).

#### Compose environment variables (.env)
Create your own `.env` in the repo root based on the example below. This file is ignored by Git.

`.env` example:
```env
# API database
API_DB_NAME=arta
API_DB_USER=arta
API_DB_PASSWORD=changeme
API_CONNECTION_STRING=Host=postgres;Port=5432;Database=${API_DB_NAME};Username=${API_DB_USER};Password=${API_DB_PASSWORD}

# Identity database
IDENTITY_DB_NAME=identity
IDENTITY_DB_USER=identity
IDENTITY_DB_PASSWORD=changeme
IDENTITY_CONNECTION_STRING=Host=identity-postgres;Port=5432;Database=${IDENTITY_DB_NAME};Username=${IDENTITY_DB_USER};Password=${IDENTITY_DB_PASSWORD}
```

Run the stack:
```bash
docker compose -f docker-compose/docker-compose.yml -f docker-compose/docker-compose.override.yml up -d --build
```
Stop and clean:
```bash
docker compose -f docker-compose/docker-compose.yml -f docker-compose/docker-compose.override.yml down -v
```

## Usage
- The API exposes endpoints for managing `Flow` entities, adhering to RESTful conventions.
- The `Domain` layer contains core business logic, while the `Application` layer orchestrates use cases.
- Tests are organized by layer (Unit, Integration, Acceptance) for granular validation.

## Features
- **DDD**: Clear separation of domain logic.
- **Clean Architecture**: Dependency inversion and modularity.
- **TDD**: Comprehensive test coverage for reliability.

### Client-side caching (ETag + Last-Modified)
The API supports client-side caching via ETag and Last-Modified headers to reduce bandwidth and improve perceived performance. This is implemented for the `Level` context and should be reused for new contexts.

- **Entity versioning**: Domain entities expose a `VersionId` (opaque token) and `UpdatedAt` timestamp. Any mutation bumps these values.
- **Collection ETag (weak)**: For list endpoints, the API computes a deterministic, aggregate weak ETag over the set of `(Id, VersionId)` pairs.
- **Item ETag (strong)**: For single-item GET endpoints, the ETag is the entity's `VersionId` (strong).
- **Conditional GET**: If the request includes `If-None-Match` that matches the current ETag, the API returns `304 Not Modified` and includes current `ETag` and `Last-Modified` headers.

Example (from `LevelController`):

```csharp
// Collection ETag (weak)
var levelEntities = _service.ListLevels().ToList();
var etag = ComputeAggregateETag(levelEntities.Select(l => $"{l.Id}:{l.VersionId}").OrderBy(s => s));
var lastModified = levelEntities.Any() ? levelEntities.Max(l => l.UpdatedAt) : (DateTime?)null;
var reqHeaders = Request.GetTypedHeaders();
var currentTag = new EntityTagHeaderValue(new StringSegment(etag.TrimStart('W','/')), true); // weak
if (reqHeaders.IfNoneMatch != null && reqHeaders.IfNoneMatch.Any(m => m.Tag == currentTag.Tag))
{
    var h = Response.GetTypedHeaders();
    h.ETag = currentTag;
    if (lastModified.HasValue) h.LastModified = lastModified.Value.ToUniversalTime();
    return StatusCode(StatusCodes.Status304NotModified);
}
// Always set response headers
{
    var h = Response.GetTypedHeaders();
    h.ETag = currentTag;
    if (lastModified.HasValue) h.LastModified = lastModified.Value.ToUniversalTime();
}

// Single item ETag (strong)
var etagSingle = $"\"{level.VersionId}\""; // strong
var currentSingle = new EntityTagHeaderValue(new StringSegment(etagSingle), false);
```

How clients should use it:
- Cache the `ETag` returned by GET responses. On subsequent refresh, send `If-None-Match: <etag>`.
- If the API returns `304 Not Modified`, reuse your cached payload; otherwise update cache with the fresh `200 OK` response and its new `ETag`.
- `Last-Modified` is provided for additional diagnostics; the server logic currently keys on ETag.

Adopting this pattern for a new context:
1. Domain: add `VersionId` (string) and `UpdatedAt` (DateTime) to the entity; bump both on any mutation.
2. Application: ensure update methods trigger the domain bump and that repositories persist these fields.
3. API Controller:
   - For list endpoints: compute a weak ETag from sorted `(Id:VersionId)` pairs; set `ETag` and `Last-Modified`; short-circuit to `304` when `If-None-Match` matches.
   - For item endpoints: set a strong ETag to the entity's `VersionId`; handle `If-None-Match` and return `304` when applicable.
4. Tests: add an API test that captures `ETag` from a GET, then re-sends with `If-None-Match` and asserts `304`.
5. Optional: consider `Cache-Control: no-cache` to enforce revalidation on intermediaries if needed.

### Versioned Snapshot History (Chronicle integration)
This service integrates with `arta-chronicle-service` to record draft snapshots (immutable history) of domain entities. It is implemented for `Level` and `Lesson`, and you can follow the same pattern for new contexts.

Configuration:
- `CHRONICLE_BASE_URL` environment variable or `API/appsettings*.json` under `Chronicle:BaseUrl`.
- `DISABLE_CHRONICLE` can be set to `true`/`1` to inject a no-op client for tests/local runs.

Registration (see `API/Program.cs`): a named HttpClient is configured and an `IChronicleClient` implementation is injected. When disabled, a `NoOpChronicleClient` is used.

Application usage:
- Services inject `IChronicleClient` and call `DraftAsync(domainName, entityId, dataJson)` after create/update/delete/order changes.
- Each context defines a lightweight serializer for its snapshot payload (JSON) including the important public fields and an optional `deleted` flag.

Example (Level):

```csharp
// In Application/LevelService.cs
var json = SerializeLevelSnapshot(level);
_ = _chronicleClient.DraftAsync(EntityNames.Level, level.Id, json);

private static string SerializeLevelSnapshot(Level level, bool deleted = false)
{
    var payload = new Dictionary<string, object?>
    {
        ["id"] = level.Id,
        ["name"] = level.Name,
        ["description"] = level.Description,
        ["imageName"] = level.ImageName,
        ["priority"] = level.Priority
    };
    if (deleted) payload["deleted"] = true;
    return JsonSerializer.Serialize(payload);
}
```

API endpoints for drafts:
- Level
  - `GET /api/v1/levels/{id}/drafts` → list draft snapshots (maps to Chronicle `ListDraftsAsync`)
  - `DELETE /api/v1/levels/{id}/drafts/{draftId}` → delete a single draft (maps to `DeleteDraftAsync`)
  - `DELETE /api/v1/levels/{id}/drafts` → delete all drafts for the entity (maps to `DeleteDraftsAsync`)
- Lesson
  - `GET /api/v1/levels/{levelId}/lessons/{id}/drafts`
  - `DELETE /api/v1/levels/{levelId}/lessons/{id}/drafts/{draftId}`
  - `DELETE /api/v1/levels/{levelId}/lessons/{id}/drafts`

DTO for listing (see `API/Controllers/DTOs/ChronicleDraftDto.cs`): includes `Id`, raw `DataJson`, `CreatedAt`, `CreatedBy`, and `IconUrl` convenience.

How to add Chronicle to a new context:
1. Domain: ensure you have stable identifiers and include any fields you want captured in history.
2. Application service: inject `IChronicleClient` and call `DraftAsync` on all mutating operations. Serialize a compact snapshot including key public fields and `deleted` when applicable.
3. API: optionally expose drafts management endpoints mirroring Level/Lesson patterns; pass the correct `domainName` (add it to `Domain/EntityNames.cs`).
4. Configuration: set `CHRONICLE_BASE_URL` in your environment or `appsettings`. Use `DISABLE_CHRONICLE=true` for tests where remote calls are undesirable.
5. Tests: prefer the in-repo fake client or replace `IChronicleClient` with a test double to assert draft calls or to provide predictable draft lists.

Environment variables (Docker Compose examples): see `docker-compose/docker-compose.yml` under the `api` service for `DISABLE_CHRONICLE` and `CHRONICLE_BASE_URL`.

## Architecture Diagram
```mermaid
graph TD
    A[API] --> B[Application]
    B --> C[Domain]
    B --> D[Infrastructure]
    C --> D
```

## Deployment
1. Build the project: `dotnet publish -c Release`.
2. Deploy the published output to your hosting environment (e.g., Azure, AWS, or Docker).

### Migrations and schema updates (EF Core)
- The domain is the source of truth for schema limits (see `Domain/Validation/DomainConstraints.cs`). When these constants change (e.g., name/description lengths), the EF Core model changes too.

- Development
  - Recommended: create and apply a migration whenever you change `DomainConstraints`.
    - Create: `dotnet ef migrations add UpdateConstraints -p ./Infrastructure.PostgreSQL/Infrastructure.PostgreSQL.csproj -s ./API/API.csproj -c Infrastructure.PostgreSQL.Data.ServiceDBContext`
    - Apply: `dotnet ef database update -p ./Infrastructure.PostgreSQL/Infrastructure.PostgreSQL.csproj -s ./API/API.csproj -c Infrastructure.PostgreSQL.Data.ServiceDBContext`
  - Convenience: in Development, the app can auto-sync the DB if model and DB drift (guarded by `AUTO_RESET_DB=true`).
    - Local run profiles set `AUTO_RESET_DB=true`.
    - Docker dev override (`docker-compose/docker-compose.override.yml`) sets `ASPNETCORE_ENVIRONMENT=Development` and `AUTO_RESET_DB=true` for the `api` service.
    - Note: This may DROP and recreate the DB to match the model if no migration exists. Use for local/dev only.

- Production
  - Never auto-reset. Always create a migration and let the app apply it on startup via `Database.Migrate()` or run the migration in your deployment pipeline:
    - `dotnet ef database update -p ./Infrastructure.PostgreSQL/Infrastructure.PostgreSQL.csproj -s ./API/API.csproj -c Infrastructure.PostgreSQL.Data.ServiceDBContext`
  - Increasing lengths is typically safe. Decreasing lengths requires data remediation in the migration (truncate or reject long rows) before `ALTER COLUMN`.
  - Do not use `EnsureCreated()` in production; the app uses `Migrate()` only.

If you see "PendingModelChangesWarning", it means the model differs from the last applied migration. In dev, either create a migration or rely on `AUTO_RESET_DB=true`. In prod, create and deploy a migration.

## Contributing
1. Fork the repository.
2. Create a feature branch: `git checkout -b feature/your-feature`.
3. Commit changes: `git commit -m "Add your feature"`.
4. Push to the branch: `git push origin feature/your-feature`.
5. Open a pull request with a clear description of changes. 