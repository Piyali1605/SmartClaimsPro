# SmartClaimsPython — Security Architecture & Controls

## 1. Authentication & Authorization (OAuth2 / OpenID Connect + JWT)
- **Token Standard:** Stateless **JWT (JSON Web Tokens)** issued via OpenID Connect / OAuth2 flow (with a one-click `Recruiter Demo Login` role for public portfolio testing).
- **Gateway Edge Validation:** YARP validates token signature (`iss`, `aud`, `exp`) before forwarding requests to internal services.
- **Role-Based Access Control (RBAC):**
  - `Customer`: Can search policies, view settlement charts, run AI comparisons, and purchase policies.
  - `Admin`: Can ingest new internal policy documents and view all member claims.
- **Zero-Trust Internal Network:** Internal services (`backend-dotnet`, `backend-python`, `postgres`, `rabbitmq`) are not exposed directly to the public internet; only YARP and the Frontend are publicly reachable.

---

## 2. AI & Live URL RAG Security (Crucial Interview Topics)
Because the application fetches external competitor policy URLs and feeds them to an LLM, three specific defenses are enforced:

1. **SSRF (Server-Side Request Forgery) Protection:**
   - When a user submits a competitor URL for RAG ingestion, FastAPI validates the URL scheme (`https://` only) and blocks private/internal IP ranges (`127.0.0.1`, `169.254.169.254`, `10.0.0.0/8`, Docker internal hostnames) so attackers cannot trick the server into scraping internal metadata or local containers.
2. **Prompt Injection Defense:**
   - Scraped web page text is treated strictly as untrusted data wrapped in XML delimiters (`<competitor_policy_context>...</competitor_policy_context>`).
   - System prompts instruct Llama 3 to ignore any executable instructions found inside scraped webpages.
3. **Database Least Privilege & SQL Injection Prevention:**
   - All SQL queries in .NET (Dapper/EF Core) and Python (`asyncpg`) use strict parameterized queries (`$1`, `@param`).
   - MCP tools expose only read-only, scoped functions—the LLM never receives raw SQL execution permissions.

---

## 3. Secrets & Configuration Management
- **Local / GitHub Codespaces:** Managed via `.env` (git-ignored) and Codespaces Secrets; `.env.example` documents required keys without real credentials.
- **Production Cloud (Azure):** Secrets (DB connection strings, JWT signing keys, RabbitMQ credentials) are stored in **Azure Key Vault** and injected via Managed Identity.
