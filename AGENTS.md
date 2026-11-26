# AGENTS.md — Engineering Standards & Mentor Guidelines for SmartClaimsPython

## 1. Core Philosophy
- **Keep It Clean & Explainable:** Avoid over-engineering. Every class, pattern, and microservice must have a clear, defensible architectural reason for technical interviews.
- **No Blind Copy-Paste:** Explain *why* a pattern or library is chosen, trade-offs considered, and potential failure modes before writing code.
- **100% Free & Open-Source Tooling:** Rely exclusively on free/open-source tools (.NET 8, Python FastAPI, PostgreSQL + pgvector, RabbitMQ, YARP, Ollama, React + Redux Toolkit).

---

## 2. Repository Structure
```text
SmartClaimsPython/
├── AGENTS.md
├── ARCHITECTURE.md
├── SECURITY.md
├── docker-compose.yml
├── db/
│   └── init.sql               # Schemas (claims_schema, ai_schema) + seed data
├── gateway-yarp/              # .NET 8 YARP API Gateway
├── backend-dotnet/            # ASP.NET Core 8 Claims, Discounts (Strategy) & Payments (Factory)
├── backend-python/            # FastAPI, RabbitMQ Consumer, Live URL RAG & MCP Server
└── frontend/                  # React, React Router v7, Redux Toolkit, Recharts, Vitest
```

---

## 3. Coding & Design Pattern Standards
- **.NET (`backend-dotnet`):**
  - Follow Clean Architecture principles (Controllers/Endpoints -> Services -> Repositories).
  - Use **Strategy Pattern** (`IDiscountStrategy`) for premium discount rules.
  - Use **Factory Pattern** (`IPaymentProcessorFactory`) for payment method instantiation.
  - Write unit tests in `backend-dotnet.Tests` using **xUnit** and **Moq**.
- **Python (`backend-python`):**
  - Use async/await (`asyncpg`, `httpx`) across all FastAPI routes and MCP tools.
  - Validate all request/response payloads with **Pydantic v2**.
  - Write unit tests in `backend-python/tests` using **Pytest**.
- **Frontend (`frontend`):**
  - Use **Redux Toolkit** (`createSlice`, `createAsyncThunk`) for auth, policies, and chat state.
  - Use **React Router** for navigation and protected routes.
  - Write component and slice tests using **Vitest** and **React Testing Library**.

---

## 4. Interview & Learning Log Requirement
Whenever a non-trivial bug, Docker networking issue, or architectural trade-off occurs during development, document it in `CHALLENGES.md` using the format:
- **Problem / Symptom**
- **Root Cause**
- **Solution & Trade-off**
