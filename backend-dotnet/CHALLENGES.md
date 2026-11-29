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
## 3. Docker BuildKit PyPI `ReadTimeoutError` & Python `cp312` Wheelhouse Fix
- **Symptom:** `docker compose up --build` failed on `python-api` with `ReadTimeoutError` connecting to `pypi.org`, and an initial offline wheel download failed on `asyncpg` (`No matching distribution found`).
- **Root Cause:** Docker's BuildKit bridge network inside Codespaces hit an MTU/TLS handshake timeout reaching `pypi.org`, and a generic `pip download` fetched `asyncpg` C-extension wheels compiled for the host's Python version rather than the container's `python:3.12-slim` (`cp312`).
- **Resolution:** Pre-downloaded target-platform binary wheels on the host using `pip download --only-binary=:all: --platform manylinux2014_x86_64 --python-version 3.12 -d backend-python/wheels -r backend-python/requirements.txt` and configured `Dockerfile` to install offline via `pip install --no-index --find-links=/wheels`.
- **Takeaway:** Always specify `--platform` and `--python-version` when building cross-environment wheelhouses for C-extension packages like `asyncpg`.
## 4. Duplicate Event Processing Under RabbitMQ At-Least-Once Delivery
- **Symptom:** In distributed messaging, network blips or consumer restarts before `ACK` cause RabbitMQ to redeliver the same `PolicyPurchasedEvent`, risking duplicate rows in `ai_schema.policy_audit_logs`.
- **Root Cause:** Message brokers guarantee **At-Least-Once Delivery**, meaning consumers must be explicitly designed to handle duplicate deliveries safely.
- **Resolution:** Added a `UNIQUE` constraint on `policy_number` in `ai_schema.policy_audit_logs` (acting as our natural **Idempotency Key**) and updated the Python consumer's SQL insert to use `INSERT INTO ... ON CONFLICT (policy_number) DO NOTHING`.
- **Takeaway:** Always pair async message consumers with database-level uniqueness constraints and idempotent upserts so retries never corrupt state.
