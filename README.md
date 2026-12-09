# KnowledgeQuiz.Api

Backend for **KnowledgeQuiz**, a quiz platform with two clients that use it for
opposite things:

- a **web back-office** ([KnowledgeQuiz.Web](https://github.com/abelpinheiro/KnowledgeQuiz.Web)),
  where creators write questions and quizzes, analysts read statistics and
  admins manage users;
- a **mobile game** (not started yet), where a player plays anonymously or logs
  in to keep a history of their matches.

The same database feeds the game and the analytics, and an anonymous player
must be able to become a registered one without losing their history. There is
no live multiplayer, so the API is plain HTTP/REST.

> **Status:** early development. Identity (registration, login, roles, user
> management) works end to end. The quiz domain (authoring, gameplay,
> analytics) is designed in the ADRs below but not implemented yet.

## Stack

| Concern | Choice |
|---|---|
| Runtime | C# / .NET 9, ASP.NET Core Web API |
| Persistence | PostgreSQL 15, EF Core 9 (Npgsql), code-first migrations |
| Auth | JWT Bearer (HS256), BCrypt password hashing, roles stored in the database (`admin`, `creator`, `analytics`, `player`) |
| Observability | Serilog (console, file, Elasticsearch), OpenTelemetry traces (OTLP → Jaeger) and metrics (Prometheus), HealthChecks UI |
| API docs | Native OpenAPI + [Scalar](https://github.com/scalar/scalar) at `/scalar` (Development only) |
| Delivery | GitHub Actions builds the solution and pushes a Docker image to Docker Hub; the container runs on Render |

The project has one hard constraint: **it must run on free tiers** (Render for
the API, Cloudflare for the web client). Any design that needs a second
always-on process, a message broker or paid managed infrastructure is ruled out
before it is discussed. Most of the architectural decisions follow from this.

## Architecture

A layered solution (Clean Architecture style) with four projects:

```
        ┌──────────────────┐        ┌──────────────────┐
        │  Web back-office │        │   Mobile game    │
        └────────┬─────────┘        └────────┬─────────┘
                 └────────── HTTPS ──────────┘
                              │
        ┌─────────────────────▼──────────────────────┐
        │  WebApi          controllers, DI, pipeline │  composition root
        ├────────────────────────────────────────────┤
        │  Application     use cases, DTOs, contracts│
        ├────────────────────────────────────────────┤
        │  Domain          entities, enums           │  depends on nothing
        ├────────────────────────────────────────────┤
        │  Infrastructure  EF Core, JWT, BCrypt,     │
        │                  Serilog, OpenTelemetry    │
        └─────────────────────┬──────────────────────┘
                              │
                        ┌─────▼─────┐
                        │ Postgres  │
                        └───────────┘
```

**Dependency rule:** `Domain` references nothing; `Application` references only
`Domain`; `Infrastructure` implements the contracts declared in `Application`;
`WebApi` wires everything together.

Conventions used across the code:

- Every endpoint returns an `ApiResponse<T>` envelope.
- Expected business failures are not exceptions: they come back as a reason
  enum (`LoginFailureReason`, `RegisterFailureReason`) inside the response.
- Unexpected errors go through a chain of `IExceptionHandler`s
  (`Unauthorized` → `BadRequest` → `NotFound` → `Global`).
- No secrets in `appsettings.json`: all configuration comes from environment
  variables.

### Architecture decisions

The design for the parts not built yet is recorded as ADRs in
[`docs/adr`](docs/adr), one decision per file. Each one says when it should be
revisited.

| ADR | Decision |
|---|---|
| [0001](docs/adr/0001-single-deployment-modular-monolith.md) | One deployable, a modular monolith (`Identity`, `Authoring`, `Gameplay`, `Analytics`), with routes grouped by audience (`/api/admin/*`, `/api/play/*`) |
| [0002](docs/adr/0002-use-cases-live-in-the-application-layer.md) | Use cases live in a service layer in `Application`; repositories only persist |
| [0003](docs/adr/0003-on-demand-analytics-queries.md) | Analytics are aggregate queries computed on demand, behind `IAnalyticsQueries` |
| [0004](docs/adr/0004-anonymous-players-are-persisted-users.md) | An anonymous player is a real `User` with `IsAnonymous = true` and a long-lived token on the device |

## Endpoints

| Method | Route | Access |
|---|---|---|
| `POST` | `/api/auth/register` | public |
| `POST` | `/api/auth/login` | public |
| `GET` | `/api/users` | `admin` |
| `POST` | `/api/users` | `admin` |
| `PUT` | `/api/users/{userId}/role` | `admin` |
| `GET` | `/api/health`, `/health-ui` | health checks (JSON and UI) |
| `GET` | `/metrics` | Prometheus scrape endpoint |
| `GET` | `/scalar` | interactive API docs (Development only) |

## Running locally

Requirements: .NET 9 SDK and Docker.

1. Start PostgreSQL (and, optionally, the observability stack) with Docker
   Compose. Create a `.env` file next to `docker-compose.yml` first:

   ```bash
   # .env
   POSTGRES_USER=quiz
   POSTGRES_PASSWORD=change-me
   ELASTIC_USERNAME=elastic
   ELASTIC_PASSWORD=change-me
   ```

   ```bash
   docker compose up -d postgres                  # database only
   docker compose up -d postgres elasticsearch kibana jaeger prometheus grafana
   ```

2. Run the API on your machine:

   ```bash
   export ConnectionStrings__Default="Host=localhost;Port=5432;Database=KnowledgeQuizDB;Username=quiz;Password=change-me"
   export Jwt__Key="a-random-secret-of-at-least-32-characters"
   export Jwt__Issuer="KnowledgeQuiz"
   export Jwt__Audience="KnowledgeQuiz"
   export Seed__AdminEmail="admin@example.com"
   export Seed__AdminName="Admin"
   export Seed__AdminPassword="change-me"
   export AllowedOrigins="http://localhost:5173"   # the web client

   dotnet run --project src/KnowledgeQuiz.Api.WebApi
   ```

   The API listens on `http://localhost:5203` (or on `$PORT`). On startup it
   applies the migrations and seeds the roles and the admin user.

Local observability UIs: Jaeger at `http://localhost:16686`, Prometheus at
`http://localhost:9090`, Grafana at `http://localhost:3000`, Kibana at
`http://localhost:5601`.

### Tests and migrations

```bash
dotnet build KnowledgeQuiz.Api.sln -c Release
dotnet test  KnowledgeQuiz.Api.sln

dotnet ef migrations add <Name> \
  --project src/KnowledgeQuiz.Api.Infrastructure \
  --startup-project src/KnowledgeQuiz.Api.WebApi
```

## Roadmap

- [ ] Move use cases out of the repositories into the `Application` layer (ADR-0002), starting with login
- [ ] Model the quiz domain: questions, quizzes, quiz types, matches
- [ ] Gameplay endpoints for the mobile client, including anonymous players (ADR-0004)
- [ ] Analytics endpoints for the back-office (ADR-0003)
- [ ] Real unit and integration tests, and a CI that fails when they fail
- [ ] Remaining user management: change password and e-mail, delete, filtered and paginated listing
