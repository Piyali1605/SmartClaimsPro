# SmartClaimsPython — System Architecture & Learning Blueprint

## 1. Project Vision
**SmartClaims** is a clean, production-style health insurance policy advisor and claims platform built to demonstrate full-stack microservices, enterprise design patterns, event-driven messaging, and live URL-based Retrieval-Augmented Generation (RAG).

### Core Real-World Problem Solved
Insurance buyers struggle to compare dense policy terms across providers, and standard LLMs suffer from stale policy data. SmartClaims allows users to:
1. Explore dummy health insurance plans, clauses, and 5-year claim settlement ratios (charts/graphs).
2. Calculate premiums with dynamic discounts and simulate policy purchases.
3. Paste a **live competitor policy URL** so the AI fetches fresh market terms, compares them against SmartClaims policies, and explains our advantages with exact source URLs.

---

## 2. Clean 4-Container Architecture (100% Free / Open-Source)
To avoid unnecessary complexity while still demonstrating senior-level architecture, the system runs cleanly in **GitHub Codespaces** via `docker-compose`:

1. **API Gateway (`gateway-yarp` — .NET 8 YARP):**
   - Single entry point (`:5000`) for the frontend.
   - Handles reverse proxy routing (`/gateway/claims/*` -> .NET, `/gateway/ai/*` -> Python), CORS, and JWT token validation at the edge.
2. **Core Claims & Billing Service (`backend-dotnet` — ASP.NET Core 8):**
   - Owns `claims_schema` in PostgreSQL (member claims, settlement ratios, policy purchases).
   - Implements **Strategy Pattern** (discount calculation: Senior Citizen, Family Floater, No-Claim Bonus).
   - Implements **Factory Pattern** (payment processing: UPI, Credit Card, NetBanking).
   - Publishes `PolicyPurchasedEvent` to **RabbitMQ**.
3. **AI, RAG & Policy Advisor Service (`backend-python` — Python FastAPI + Ollama):**
   - Owns `ai_schema` in PostgreSQL (`pgvector` for policy embeddings).
   - Consumes `PolicyPurchasedEvent` asynchronously from **RabbitMQ**.
   - **Live URL RAG Pipeline:** Scrapes user-provided competitor policy URLs, chunks text, generates embeddings via Ollama (`nomic-embed-text`), stores vectors in `pgvector`, and uses `llama3.2` + **MCP (Model Context Protocol)** tools to compare competitor clauses against SmartClaims plans with source citations.
4. **Frontend (`frontend` — React + React Router v7 + Redux Toolkit):**
   - Clean UI with Redux slices (`authSlice`, `policySlice`, `chatSlice`), protected routes, Recharts settlement analytics, and AI Policy Comparator chat.

*(Infrastructure Containers: **PostgreSQL 16 + pgvector**, **RabbitMQ**, and **Ollama**)*

---

## 3. Data Flow Diagram
```text
[React + Redux UI]
        │  (Bearer JWT)
        ▼
[YARP API Gateway :5000]
   ├── /gateway/claims/* ──► [.NET 8 Claims & Billing API] ──► [PostgreSQL (claims_schema)]
   │                                │
   │                         (Publishes Event)
   │                                ▼
   │                           [RabbitMQ]
   │                                │
   │                         (Consumes Event)
   │                                ▼
   └── /gateway/ai/*     ──► [Python FastAPI + MCP + RAG] ──► [PostgreSQL (ai_schema + pgvector)]
                                    │
                                    ├──► [Ollama (Llama 3.2 + Embeddings)]
                                    └──► [Live Competitor Policy URLs]
```

---

## 4. 12–15 Day Incremental Build Plan (3–4 Hours/Day)
- **Days 1–2:** Docker Compose setup (`postgres+pgvector`, `rabbitmq`, `ollama`) + `.NET 8 Claims API` + `YARP Gateway`.
- **Days 3–4:** Implement **Strategy Pattern** (discounts) & **Factory Pattern** (payments) in .NET + **xUnit** unit tests.
- **Days 5–6:** Wire **RabbitMQ** producer (.NET) & consumer (Python FastAPI) for asynchronous policy purchase events.
- **Days 7–8:** Implement **OpenID/OAuth2 JWT** login & RBAC validation across YARP, .NET, and FastAPI.
- **Days 9–11:** Build **FastAPI RAG + MCP Server** (fetch live competitor policy URLs -> embed in `pgvector` -> compare clauses with citations) + **Pytest** tests.
- **Days 12–13:** Build **React + Redux Toolkit + React Router** dashboard (Settlement Charts + URL Policy Comparator Chat) + **Vitest** tests.
- **Days 14–15:** Cloud deployment (free tier) + Interview Defense & Challenges Log.
