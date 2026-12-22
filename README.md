# 🛡️ University Cybersecurity Awareness Portal
### بوابة التوعية بالأمن السيبراني وقوائم الحماية الرقمية لطلبة الجامعات

**Graduation Project — Computer Science Department**
- **Team:** Ghaith Ibrahim Al-Qurashi (`32320001009`) • Leen Ahmad Al-Zoghoul (`32220001010`) • Mahmoud Badr Al-Freihat (`32320001061`)
- **Supervisor:** Dr. Ahmed Al-Jarrah
- **Academic Year:** 2026/2027

---

## 🏗️ Architecture Highlights

A **Full-Stack, Zero-Knowledge Hybrid Architecture** combining the privacy guarantee of the graduation proposal with enterprise-grade backend security:

- **Frontend:** Vanilla HTML5, CSS3, ES6+ JavaScript — bilingual (**English LTR / Arabic RTL**), Obsidian Dark / Light / System themes, unified [api-client.js](api-client.js) with automatic single-flight JWT refresh and strict XSS escaping (`escapeHtml`).
- **Backend:** **ASP.NET Core 8 Web API** following **Clean Architecture** (`Domain` → `Application` → `Infrastructure` → `Api`) — **63 REST endpoints** + **SignalR WebSocket Hub** (`/hubs/chat`).
- **Database:** **PostgreSQL (Supabase)** — **26 normalized tables**, UUID primary keys, composite keys, CHECK constraints, indexes, and **Row Level Security (RLS)** enabled on **26/26 tables**.
- **Zero-Knowledge Password Lab:** Raw passwords **never leave the browser**. Users can optionally save *only* anonymized strength metrics (`length`, `entropyBits`, `strengthLevel`, character flags).

```text
ghaith2004/
├── index.html, *.css, *.js, api-client.js   # Bilingual Frontend (XSS-hardened)
├── docs/DEMO_SCRIPT.md                      # Live Graduation Defense Demo Guide
└── backend/
    ├── CyberPortal.sln                      # Clean Architecture Solution
    ├── Directory.Build.props / Directory.Packages.props
    ├── scripts/
    │   ├── 001_schema_supabase.sql          # 26 normalized PostgreSQL tables
    │   ├── 002_enable_rls_and_seed_supabase.sql # RLS hardening + bilingual seed
    │   └── setup-secrets.ps1                # Interactive dotnet user-secrets setup
    ├── postman/CyberPortal.postman_collection.json
    └── src/
        ├── CyberPortal.Domain/              # 26 Entities, Enums, SecurityConstants
        ├── CyberPortal.Application/         # DTOs, Interfaces, FluentValidation
        ├── CyberPortal.Infrastructure/      # EF Core DbContext, BCrypt, JWT, Services
        └── CyberPortal.Api/                 # 10 Controllers, SignalR ChatHub, RBAC, Rate Limiter
```

---

## 🔐 Security Architecture

| Control | Implementation |
| :--- | :--- |
| **Password Hashing** | `BCrypt.Net-Next` (Work Factor 12) |
| **Authentication** | Short-lived **JWT Access Token (15m)** + **Rotating Refresh Token (7d, SHA-256 hashed)** |
| **Token Theft Protection** | **Reuse Detection** revokes all active sessions if a revoked refresh token is replayed |
| **Authorization (RBAC)** | 3 Roles (`SuperAdmin`, `Moderator`, `Student`) + **12 Fine-Grained Permission Claims** |
| **Brute-Force Defense** | Rate Limiting (`10 req/min` on Auth endpoints) + Account Lockout (5 fails → 15 min) |
| **Database Hardening** | **RLS enabled on all 26 `public` tables** + `anon`/`authenticated` revoked |
| **XSS / IDOR Prevention** | `escapeHtml()` everywhere, server-side participant/ownership checks, UUID IDs |
| **Zero-Knowledge Privacy** | Password analyzer runs 100% client-side; API has no raw password field |
| **Audit Trail** | All auth, RBAC, CMS, owner monitoring, and export actions recorded in `audit_logs` |

---

## 📡 API Surface (63 REST Endpoints + SignalR)

| Module | Base Route | Endpoints | Access |
| :--- | :--- | :---: | :--- |
| Health | `/api/v1/health` | 2 | Public |
| Auth (JWT + OTP + Refresh) | `/api/v1/auth` | 9 | Public (Rate-limited) / JWT |
| Users Profile & Lookup | `/api/v1/users` | 3 | JWT |
| Security Checklists | `/api/v1/checklists` | 7 | Public Read / JWT / `checklists.write` |
| Scams & FAQ CMS | `/api/v1/scams` | 6 | Public Read / `scams.write` |
| Quizzes & Attempts | `/api/v1/quizzes` | 8 | Public Read & Grade / JWT / `quizzes.write` |
| Password Stats (Zero-Knowledge) | `/api/v1/password-stats` | 2 | Anonymized POST / JWT Summary |
| Direct Chat (`@username`) | `/api/v1/conversations` | 7 | Participant-only JWT + **SignalR `/hubs/chat`** |
| Cyber AI Assistant & KB | `/api/v1/ai` | 9 | Public/JWT Chat / `ai.knowledge.write` |
| SuperAdmin Governance | `/api/v1/admin` | 10 | Fine-grained Admin Permissions |

---

## 🚀 Quick Start (Local Development)

### 1. Prerequisites
- Install **.NET 8 SDK**:
  ```powershell
  winget install Microsoft.DotNet.SDK.8
  ```
- Reopen your terminal and verify with `dotnet --list-sdks`.

### 2. Database Setup (Already Live on Supabase!)
The 26 tables, RLS policies, and bilingual seed data are already applied via:
- `backend/scripts/001_schema_supabase.sql`
- `backend/scripts/002_enable_rls_and_seed_supabase.sql`

> **Security Reminder:** Rotate your Supabase DB password after sharing/testing and never commit it to Git.

### 3. Configure Secrets & Run Backend
```powershell
cd backend
powershell -ExecutionPolicy Bypass -File .\scripts\setup-secrets.ps1
dotnet restore
dotnet build
dotnet run --project .\src\CyberPortal.Api\CyberPortal.Api.csproj
```
- **Swagger UI:** `http://localhost:5080/swagger`
- **Health Check:** `http://localhost:5080/api/v1/health/db`

### 4. Run Frontend
Serve the root folder via **VS Code Live Server** (port `5500`) or any static server (origins `http://localhost:5500` and `http://127.0.0.1:5500` are already whitelisted in CORS).

### 5. Import Postman Collection
Import `backend/postman/CyberPortal.postman_collection.json` into Postman to test all modules end-to-end with automatic JWT saving.
