# TaskForge — .NET 9 Task/Project Management API

A production-shaped, multi-project task management service built with Clean
Architecture, CQRS and the transactional outbox pattern. It compiles, it is
tested (87 tests), and it runs — every push and pull request to `main` is
built and tested by GitHub Actions CI.

---

## 1. My exact role

I acted as **lead backend engineer and solution architect** for this build.
Concretely, that means I owned:

- **The architecture** — layer boundaries, dependency direction, project layout.
- **The domain model** — aggregates, invariants, workflow rules, domain events.
- **The trade-off decisions** — every "why not the simpler option" below is a
  decision I made and will defend (Section 6).
- **The implementation** — every line of the Domain, Application, Infrastructure
  and API layers, plus the migration.
- **Verification** — unit tests for invariants, integration tests through the real
  HTTP pipeline, and a live end-to-end run against the running API.

What I explicitly did **not** do is treat this as a scaffold: nothing here is
placeholder code. Every module is wired, validated and exercised.

---

## 2. Stack

| Concern | Choice | Version |
|---|---|---|
| Runtime / language | .NET (C# 13, nullable enabled, implicit usings) | 9.0 |
| Architecture | Clean Architecture + vertical feature slices + CQRS | — |
| Mediation | MediatR (commands, queries, pipeline behaviors, notifications) | 12.4.1 |
| Validation | FluentValidation (as a MediatR pipeline behavior) | 11.11.0 |
| Persistence | EF Core + SQLite provider (swap to SQL Server/Postgres by changing one registration) | 9.0.23 |
| Schema management | EF Core migrations (`InitialCreate`) | 9.0.23 |
| API surface | Minimal APIs + Swashbuckle (OpenAPI) | 9.0.6 |
| Auth | JWT bearer (HMAC-SHA256), PBKDF2 password hashing | 9.0.23 / ASP.NET Core |
| Cross-cutting | Built-in logging, RFC 7807 problem details | — |
| Tests | xUnit + `WebApplicationFactory` + SQLite in-memory | 2.9.2 / 9.0.23 |

**Dependency direction** (enforced by project references):

```
TaskForge.Api            → Application, Infrastructure
TaskForge.Infrastructure → Application, Domain   (implements the abstractions)
TaskForge.Application    → Domain               (owns the abstractions)
TaskForge.Domain         → (nothing but MediatR.Contracts)
```

The Domain has no idea that EF Core, HTTP or JWT exist. The Application knows
persistence only through `IApplicationDbContext`, auth only through
`ICurrentUserService`, and tokens only through `ITokenService`.

---

## 3. Feature list

**Identity**
- `POST /api/auth/register` — validated registration, PBKDF2 hashing, JWT issued.
- `POST /api/auth/login` — constant failure mode for "unknown email" and "wrong
  password" (no account enumeration).
- `GET /api/users/me` — authenticated profile.
- `POST /api/auth/refresh` — rotate a refresh token for a new access + refresh
  pair (7-day lifetime, SHA-256 hashed at rest; presenting a rotated token is
  treated as reuse and kills the successor chain).
- `POST /api/auth/logout` — revoke a refresh token (idempotent).
- Auth endpoints are rate limited per IP (10/min, 429 `rate.too_many_requests`).
- Mutating endpoints honour an `Idempotency-Key` header: a retry with the same
  payload replays the stored response instead of executing twice (422 on
  payload mismatch, 409 while a duplicate is in flight).

**Projects**
- `POST /api/projects` — key auto-derived from the name (`Task Forge` → `TF`),
  uniqueness enforced in the domain and by a unique index.
- `GET /api/projects` — paged list of projects the caller belongs to, with task counts.
- `GET /api/projects/{id}` — members only; non-members get **404**, not 403, so
  the project's existence is not disclosed.
- `POST /api/projects/{id}/members` — add by email; Owner/Admin only; the invited
  account must already exist.
- `DELETE /api/projects/{id}/members?email=` — Owner/Admin only; the owner cannot
  be removed (422).

**Tasks**
- `POST /api/projects/{id}/tasks` — per-project sequential numbering (`TF-1`)
  claimed from the project's task sequence; the unique index on
  `(ProjectId, TaskNumber)` is the hard backstop.
- `GET /api/projects/{id}/tasks` — paged, filterable by status, assignee,
  text search and label.
- `GET /api/projects/{id}/tasks/{n}` — single task.
- `PATCH .../tasks/{n}/status` — workflow-enforced transitions (422 on violation).
- `PATCH .../tasks/{n}/assignee` — assign a project member, or unassign.
- `PUT .../tasks/{n}` — update title/description/priority/due date.
- `PUT .../tasks/{n}/labels` — replace the task's label set (labels must belong
  to the project; max 20 per task).
- `GET .../tasks?search=&labelId=` — task list filtered by title/description
  text and/or by label, on top of the status/assignee filters.

**Comments**
- `POST /api/projects/{id}/tasks/{n}/comments` — comment as a writing role;
  body trimmed and validated (max 2000 chars).
- `GET .../comments` — chronological, paged.
- `PUT .../comments/{id}` — edit; **author only**.
- `DELETE .../comments/{id}` — delete; the author or a project Owner/Admin.

**Labels**
- `POST /api/projects/{id}/labels` — create (Owner/Admin); name unique per
  project, optional color.
- `GET /api/projects/{id}/labels` — list, ordered by name.
- `DELETE /api/projects/{id}/labels/{labelId}` — delete and detach from every
  task (Owner/Admin).

**Workflow (the actual business rules)**
```
Backlog     → Todo, InProgress
Todo        → InProgress, Done
InProgress  → InReview, Todo
InReview    → Done, InProgress
Done        → InProgress        (reopen only)
```
Entering `Done` stamps `CompletedAt`; leaving it clears the stamp. Same-status
moves and off-graph moves are rejected by the aggregate, not by a service.

**Roles**: Owner, Admin, Member, Viewer. `Viewer` is read-only; `Owner`/`Admin`
manage membership. Role rules live in one place (`ProjectPermissions`).

---

## 4. Architecture

```
TaskForge.Api                         TaskForge.Infrastructure
┌──────────────────────────┐          ┌──────────────────────────────┐
│ Program.cs (composition) │          │ TaskForgeDbContext           │
│ Middleware/              │          │  └ SaveChanges → Outbox ←────│── same transaction
│  ExceptionHandling       │          │ Configurations (EF fluent)   │
│ Endpoints/ (minimal API) │          │ OutboxDispatcher (hosted svc)│
│ Contracts/               │          │ Services: JWT, PBKDF2, clock, │
└───────────┬──────────────┘          │          current user        │
            │                         └──────────────┬───────────────┘
            ▼                                        │ implements
TaskForge.Application                                ▼
┌──────────────────────────┐          IApplicationDbContext / ITokenService /
│ Commands + Queries (CQRS)│◄───────── IPasswordHasher / IDateTime /
│  └ Handlers              │           ICurrentUserService
│  └ Validators            │
│ Behaviors: Logging →     │
│          Validation      │
│ Notifications (event     │
│          consumers)      │
└───────────┬──────────────┘
            │ uses
            ▼
TaskForge.Domain
┌──────────────────────────┐
│ Project (aggregate root) │
│ TaskItem (aggregate root)│
│ User, ProjectMember      │
│ TaskStatusTransitions    │
│ Domain events            │
└──────────────────────────┘
```

**Request lifecycle**

```
HTTP → ExceptionHandlingMiddleware → auth → endpoint (minimal API)
     → MediatR pipeline: LoggingBehavior → ValidationBehavior → Handler
     → Aggregate methods enforce invariants (throw DomainException)
     → IApplicationDbContext.SaveChangesAsync
          ├ begin transaction
          ├ INSERT/UPDATE state          ┐
          ├ serialize domain events      ├ one atomic commit
          │  into OutboxMessages         │
          └ commit                       ┘
     → OutboxDispatcher (background) → MediatR Publish → handlers → mark processed
     → RFC 7807 problem details on failure
```

---

## 5. Testing and verification

```
dotnet build TaskForge.sln     # builds clean, 0 warnings
dotnet test  TaskForge.sln     # 87 tests, all passing
```

CI (`.github/workflows/ci.yml`) runs the same build + test on every push and
pull request targeting `main`, and reports failed tests as annotations.

- **Unit (domain)**: workflow state machine, invariant enforcement, event
  payloads, membership rules, key generation.
- **Integration**: the real API hosted in-memory (`WebApplicationFactory`) with a
  private SQLite database — routing, model binding, JWT, MediatR pipeline, EF
  Core and the outbox are all exercised end-to-end. Assertions include 401/403/
  404/400/422 semantics and the "non-member gets 404" rule.
- **Live run**: registration → project → task → valid/invalid transitions all
  verified by HTTP against the running service; the `OutboxMessages` table was
  inspected afterwards (5 events, all processed, 0 retries).

---

## 6. The design decision I would defend in a code review

### Transactional outbox: events are written with the state change, then relayed

`TaskForgeDbContext.SaveChangesAsync` wraps the state change and the
`OutboxMessages` insert in **one transaction**, and a background
`OutboxDispatcher` turns each row into a MediatR notification.

**What this buys**

1. **No lost events.** A crash after the commit cannot drop the event, because
   the event is already durable before the state change is visible. A crash
   before the commit drops both — which is correct.
2. **No phantom events.** A rolled-back state change cannot have published
   anything, because the outbox row is rolled back with it.
3. **The write path has zero distributed-systems risk.** Handlers never call
   `Publish` directly and never need to reason about partial failure.
4. **One extension point.** Email, webhooks, integration messages, analytics —
   all are `INotificationHandler<T>` additions. The outbox row format and the
   relay mechanism can be swapped for a broker poller without touching a single
   handler.

**The objections I expect, and my answers**

- *"Why not just `await _mediator.Publish(...)` after `SaveChangesAsync`?"*
  Because the publish is a second, non-transactional step. If the process dies
  between the commit and the publish, the event is gone forever; if a handler
  throws, you are deciding between retrying a committed change or swallowing
  it. The outbox converts "at-most-once or at-least-once depending on timing"
  into a clear at-least-once contract with retries (`RetryCount`, `Error`) that
  you can observe and replay.
- *"Why not use `TransactionScope`/an ambient transaction?"*
  It couples you to `System.Transactions`, does not work across databases or
  brokers, and is awkward in async code. One explicit `BeginTransactionAsync`
  around one connection is honest and testable.
- *"The extra round trip on every write hurts."*
  It is one extra `INSERT` batch in the *same* command, on the same connection,
  in the same transaction. The cost is negligible; the correctness gain is not.
- *"Domain events implementing `INotification` leaks MediatR into the Domain."*
  Only `MediatR.Contracts` (a contracts-only package, no handlers, no DI) is
  referenced by the Domain. The alternative — a duplicate marker interface in
  Domain plus an adapter — buys purity at the cost of mapping noise. I took the
  pragmatic option and documented it; I would not defend it for a domain that
  must be serializer-agnostic, but for this system it is the right trade.
- *"The dispatcher polls; polling is crude."*
  Correct, and it is also observable, retryable and dependency-free. The row is
  the queue. When we outgrow it, the dispatcher is the single class that
  changes; nothing else moves. That is exactly the boundary I want.

**Concurrency hardening (the two limitations from the review, closed)**

- **Outbox leasing.** Each row is claimed with `ProcessingOn`/`Owner` lease
  columns through a conditional `UPDATE ... WHERE ProcessedOn IS NULL AND
  (ProcessingOn IS NULL OR ProcessingOn < cutoff)`; the affected-row count is
  the claim, so two dispatcher instances can never relay the same event. A
  crashed instance simply stops renewing: its lease expires (2 minutes) and
  another instance reclaims the row. Failed dispatches release the lease and
  count a retry; unrecoverable rows are dead-lettered with their error.
- **Task numbering.** Numbers are claimed from a per-project `NextTaskNumber`
  column with a conditional UPDATE (affected-row count as arbiter) and a
  bounded retry. Racing creates cannot collide, numbers are never reused, and
  the unique index on `(ProjectId, TaskNumber)` remains as a hard backstop.
  The column backfills from existing task counts on migration.

---

## 7. Other decisions worth knowing

- **Invariants throw; expected failures return `Result`.** "Invalid status
  transition" is a bug/rule violation → `DomainException` → 422. "Email already
  registered" is an expected outcome → `Result.Failure` → 400. Mixing the two
  would make failures ignorable or would turn user input into exceptions.
- **Validation lives in the pipeline, not in handlers.** Handlers read as use
  cases; `ValidationBehavior` fails fast with all failures at once.
- **HTTP semantics live in one place.** `ExceptionHandlingMiddleware` maps
  exception types to RFC 7807 problem details with stable `code` values
  (`business_rule_violated`, `not_found`, …).
- **No existence disclosure.** Non-members asking for a project or task get 404.
- **Enum/`TaskStatus` naming collision** with `System.Threading.Tasks.TaskStatus`
  is resolved with global using aliases, and the aggregate is named `TaskItem`
  to keep the domain vocabulary honest.
- **EF translation discipline.** Queries project to translatable shapes, page in
  the database, then map to DTOs in memory — no client-side evaluation, no
  N+1.

---

## 8. Running it

```bash
cd TaskForge
dotnet build TaskForge.sln
dotnet test TaskForge.sln

cd TaskForge.Api
dotnet run                      # http://localhost:5000, Swagger at /swagger
```

Default connection: `Data Source=taskforge.db` (SQLite, file created on first
run). Migrations are applied automatically when the database does not exist;
switch the provider in `AddInfrastructure` and point `DefaultConnection` at your
server for production.

### Quick smoke test

```bash
TOKEN=$(curl -s -X POST localhost:5000/api/auth/register \
  -H 'Content-Type: application/json' \
  -d '{"email":"a@b.com","displayName":"A","password":"Password123"}' \
  | python3 -c 'import sys,json;print(json.load(sys.stdin)["token"])')

curl -s -X POST localhost:5000/api/projects \
  -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' \
  -d '{"name":"Task Forge"}'
```

---

## 9. Production hardening checklist (what I would do next)

- Refresh-token family revocation across every device (today the reuse kill is one hop).
- Request-size limits on endpoints (per-IP rate limiting on auth is in place).
- A dead-letter view over outbox rows marked unrecoverable (the dispatcher
  already dead-letters them with their error).
- Structured logging with correlation ids; OpenTelemetry tracing/metrics.
- Integration tests against a real database provider (testcontainers), not only SQLite.
- Health checks that verify the outbox lag, not just "process is up".
- CI pipeline: extend the existing build/test workflow with `dotnet ef migrations has-pending-model-changes` and packing.
