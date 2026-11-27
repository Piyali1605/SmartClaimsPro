# SmartClaimsPython — Engineering Challenges & Troubleshooting Log

## 1. Docker Multi-Stage Build Failures & .NET 10 `.slnx` Format
- **Symptom:** `docker compose up --build` failed during `dotnet restore` and base image resolution.
- **Root Cause:** Rich-text copy-paste stripped `://microsoft.com` into a markdown URL, and .NET 10 generates `.slnx` solution files instead of legacy `.sln`, requiring `sdk:10.0` / `aspnet:10.0` images.
- **Resolution:** Used plain-text multi-stage `Dockerfile` targeting `10.0` and `SmartClaims.slnx`.
- **Takeaway:** Always align container SDK/runtime tags with `<TargetFramework>` and verify solution file extensions on newer .NET releases.

## 2. `KeyNotFoundException` on Policy Purchase (`Plan 'SC-SENIOR' not found`)
- **Symptom:** Unit tests passed, but `POST /api/policies/purchase` returned `400 Bad Request` (`Plan 'SC-SENIOR' not found`) when running against PostgreSQL.
- **Root Cause:** Unit tests mocked `IClaimsRepository`, masking a SQL predicate bug in `PostgresClaimsRepository.SearchPoliciesAsync`—the `WHERE` clause searched `plan_name`, `benefits`, and `category`, omitting the `plan_code` column.
- **Resolution:** Added `plan_code ILIKE @Pattern` to the SQL filter.
- **Better Production Alternative:** Add a dedicated `GetByPlanCodeAsync` method querying `WHERE plan_code = @PlanCode` to leverage the `UNIQUE` index instead of a wildcard `ILIKE` scan, plus add integration tests alongside unit tests.
