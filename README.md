# Finance Tracker

A predictive personal-finance system: track income and expenses, budget by category, and forecast the next 6 months using time-series analysis.

- **Backend** — ASP.NET Core 9 Clean Architecture (Domain / Application / Infrastructure / API), EF Core + PostgreSQL, JWT + refresh tokens, Serilog, ML.NET (forecast engine)
- **Frontend** — Angular 20 (standalone components + signals), Angular Material, Chart.js
- **Theme** — Emerald Vault — money-green primary, deep navy shell, gold micro-accents. Light + dark mode.

## Features

- **Auth**
  - Register with email + username
  - Sign in by **username or email**
  - JWT access + refresh token flow
  - Server-enforced **single-session** with **Force login** override (409 on second login, snackbar to take over)
  - Per-tab isolation (auth stored in `sessionStorage`)
- **Money tracking**
  - Transactions (income + expense) with categories
  - Monthly + 6-month trend charts
  - Budgets per category with usage bars and alerts
  - Category auto-classification (seeded defaults + custom)
- **Forecast**
  - `blend-v1` engine: weighted moving average + linear regression
  - Confidence intervals (low/medium/high)
  - Backtest MAPE against actuals
  - Per-category drill-down with sparkline + trend badges
- **Insights**
  - Rising / falling / volatile category tags
  - Budget risk projections vs current spend
- **UX**
  - Dark / light toggle in the top bar (persists in `localStorage`)
  - India-locale currency formatting

---

## Prerequisites

| Tool | Version |
|---|---|
| .NET SDK | 9.0+ |
| Node.js | 20+ |
| Angular CLI | 20+ (`npm i -g @angular/cli`) |
| PostgreSQL | 14+ running on `localhost:5432` |
| dotnet-ef (global tool) | `dotnet tool install --global dotnet-ef` |

No Docker required — the app talks to your local Postgres directly.

---

## First-time setup

### 1. Create local secrets

`backend/FinanceTracker.API/appsettings.Development.json` is **gitignored**. After cloning, create it from the template below with your real DB credentials:

```jsonc
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=financetracker;Username=YOUR_PG_USER;Password=YOUR_PG_PASSWORD"
  },
  "Jwt": {
    "Secret": "REPLACE_WITH_A_LONG_RANDOM_STRING_AT_LEAST_32_CHARS",
    "Issuer": "FinanceTrackerAPI",
    "Audience": "FinanceTrackerClient",
    "ExpiryMinutes": "60"
  },
  "AllowedOrigins": ["http://localhost:4200"],
  "Serilog": {
    "MinimumLevel": {
      "Default": "Debug",
      "Override": { "Microsoft.EntityFrameworkCore": "Information" }
    }
  }
}
```

### 2. Create the database

```sql
CREATE DATABASE financetracker;
```

EF migrations will be applied automatically on the first API start.

### 3. Install frontend deps

```powershell
cd frontend/finance-tracker-ui
npm install
```

---

## Run

Two terminals:

```powershell
# Terminal 1 — backend
cd backend/FinanceTracker.API
dotnet run
# → http://localhost:5000 (see console for exact port)
# Swagger UI: http://localhost:5000/swagger
```

```powershell
# Terminal 2 — frontend
cd frontend/finance-tracker-ui
npm start
# → http://localhost:4200
```

Open **http://localhost:4200**, register your first account, and go.

---

## Layout

```
01-FinanceTracker/
├── backend/
│   ├── FinanceTracker.Domain/              # Entities (User, Transaction, Category, Budget, RefreshToken)
│   ├── FinanceTracker.Application/         # Interfaces, services, DTOs, FluentValidation, ForecastEngine
│   ├── FinanceTracker.Infrastructure/      # AppDbContext, repositories, EF migrations, cache
│   └── FinanceTracker.API/
│       ├── Controllers/                    # Auth, Transactions, Categories, Budgets, Dashboard, Forecast
│       ├── Middleware/                     # GlobalException, SingleSession
│       ├── Program.cs
│       ├── appsettings.json                # Placeholders (committed)
│       └── appsettings.Development.json    # Real creds (gitignored)
└── frontend/finance-tracker-ui/
    └── src/app/
        ├── core/
        │   ├── services/                   # auth, theme, api, currency, toast
        │   ├── interceptors/               # auth (bearer), error (401 handling)
        │   └── guards/                     # auth, guest
        ├── features/
        │   ├── auth/{login, register}/
        │   ├── dashboard/
        │   ├── transactions/
        │   ├── budgets/
        │   ├── forecast/
        │   └── settings/
        └── models/                         # Auth, transactions, budgets, forecast
```

---

## Auth flow

1. **Register** — `POST /api/auth/register` with `{ name, email, username, password }`. Username: 3–32 chars, letters/digits/`. _ -`. Access + refresh token returned immediately.
2. **Login** — `POST /api/auth/login` with `{ usernameOrEmail, password, force? }`:
   - If `usernameOrEmail` contains `@` → email lookup, else → username lookup
   - If the user already has an active session (`activeSessionJti` set) and `force !== true` → **HTTP 409** with `{ code: "session-active" }`. The frontend surfaces a **"Force login"** snackbar action.
   - Otherwise → new JWT issued, `activeSessionJti` updated on the user, all previous refresh tokens revoked when `force`.
3. **Middleware** — `SingleSessionMiddleware` compares the JWT's `jti` claim against `user.ActiveSessionJti` on every authenticated request. Mismatch → **401** and the frontend auto-logs-out.
4. **Refresh** — `POST /api/auth/refresh` with `{ refreshToken }`. Rotates the refresh token (revokes old, issues new access + new refresh).
5. **Logout** — Revokes the refresh token + clears `activeSessionJti` + clears `sessionStorage` on the client.

---

## Theme

**Emerald Vault** — a palette chosen for a financial product:

- **Primary** — emerald `#059669` (light) / `#34d399` (dark) — money, growth
- **Shell** — deep navy `#0a1428` — trust, weight, banking
- **Accent** — gold `#d4af37` (light) / `#f0c14b` (dark) — sparingly for goal-hit badges, subtle borders, snackbar actions
- **Semantic** — success = emerald, expense = rose, warning = amber, danger = red

Dark mode brightens accents while keeping the shell dark for reduced eye strain during long analytical sessions.

Toggle via the sun/moon button in the top bar. Persists in `localStorage`.

---

## Forecast engine

`ForecastEngine.cs` uses a `blend-v1` model:
- Weighted moving average (recency-weighted) for baseline
- Linear regression on the residual trend
- Confidence label based on backtest MAPE + variance

Historical rendering vs predicted appears on `/forecast` with per-category drilldown.

---

## Ports & config

| Piece | URL |
|---|---|
| Backend | http://localhost:5000 (default; check console) |
| Swagger | http://localhost:5000/swagger |
| Frontend | http://localhost:4200 |
| PostgreSQL | localhost:5432 |

Frontend base URLs live in `frontend/finance-tracker-ui/src/environments/environment.ts`.

---

## Migrations

To add a new migration after entity changes:

```powershell
cd backend
dotnet ef migrations add MigrationName --project FinanceTracker.Infrastructure --startup-project FinanceTracker.API
dotnet ef database update --project FinanceTracker.Infrastructure --startup-project FinanceTracker.API
```

Migrations are also applied automatically on API startup via `db.Database.MigrateAsync()`.

---

## License

Private / internal project.
