#!/usr/bin/env python3
"""Generate the TaskForge project briefing PDF."""

from fpdf import FPDF
from fpdf.fonts import FontFace

NAVY = (31, 59, 99)
GRAY = (110, 110, 110)
LIGHT = (232, 238, 246)

class Briefing(FPDF):
    def header(self):
        if self.page_no() == 1:
            return
        self.set_font("Helvetica", "I", 8)
        self.set_text_color(*GRAY)
        self.cell(0, 6, "TaskForge - Project Briefing & Engineering Decision Record")
        self.ln(8)

    def footer(self):
        self.set_y(-12)
        self.set_font("Helvetica", "I", 8)
        self.set_text_color(*GRAY)
        self.cell(0, 6, f"Page {self.page_no()} of {{{{nb}}}}", align="C")

pdf = Briefing(orientation="P", unit="mm", format="A4")
pdf.set_auto_page_break(True, margin=18)
pdf.set_margins(18, 16, 18)
pdf.add_page()

def h1(text):
    pdf.start_section(text, level=0)
    pdf.ln(2)
    pdf.set_font("Helvetica", "B", 15)
    pdf.set_text_color(*NAVY)
    pdf.multi_cell(0, 7, text)
    pdf.set_draw_color(*NAVY)
    pdf.set_line_width(0.5)
    y = pdf.get_y() + 0.5
    pdf.line(18, y, 192, y)
    pdf.ln(4)
    pdf.set_text_color(0, 0, 0)

def h2(text):
    pdf.start_section(text, level=1)
    pdf.ln(1)
    pdf.set_font("Helvetica", "B", 11.5)
    pdf.set_text_color(*NAVY)
    pdf.multi_cell(0, 6, text)
    pdf.ln(1)
    pdf.set_text_color(0, 0, 0)

def p(text, gap=1.5):
    pdf.set_font("Helvetica", "", 9.7)
    pdf.set_text_color(30, 30, 30)
    pdf.multi_cell(0, 4.9, text, markdown=True)
    pdf.ln(gap)

def bullets(items):
    pdf.set_font("Helvetica", "", 9.7)
    pdf.set_text_color(30, 30, 30)
    for it in items:
        pdf.set_x(pdf.get_x() + 3)
        pdf.cell(4, 4.9, chr(149))
        pdf.multi_cell(0, 4.9, it, markdown=True)
        pdf.ln(0.4)
    pdf.ln(1)

def numbered(items):
    pdf.set_font("Helvetica", "", 9.7)
    pdf.set_text_color(30, 30, 30)
    for i, it in enumerate(items, 1):
        pdf.set_x(pdf.get_x() + 3)
        pdf.cell(7, 4.9, f"{i}.")
        pdf.multi_cell(0, 4.9, it, markdown=True)
        pdf.ln(0.4)
    pdf.ln(1)

def table(headers, rows, widths):
    pdf.set_font("Helvetica", "", 8.6)
    pdf.set_text_color(30, 30, 30)
    pdf.set_x(18)
    with pdf.table(
        col_widths=widths,
        text_align="LEFT",
        headings_style=FontFace(emphasis="BOLD", color=(255, 255, 255), fill_color=NAVY),
        line_height=4.8,
        padding=(1.4, 1.8, 1.4, 1.8),
    ) as t:
        row = t.row()
        for hcell in headers:
            row.cell(hcell)
        for r in rows:
            row = t.row()
            for cell in r:
                row.cell(cell)
    pdf.ln(2.5)

def decision(title, body, tradeoff=None):
    """A named engineering decision block."""
    pdf.set_font("Helvetica", "B", 9.9)
    pdf.set_text_color(*NAVY)
    pdf.multi_cell(0, 5, title)
    pdf.ln(0.3)
    pdf.set_text_color(30, 30, 30)
    pdf.set_font("Helvetica", "", 9.7)
    pdf.multi_cell(0, 4.9, body, markdown=True)
    if tradeoff:
        pdf.ln(0.3)
        pdf.set_font("Helvetica", "I", 9.2)
        pdf.set_text_color(80, 80, 80)
        pdf.multi_cell(0, 4.7, "**Trade-off accepted:** " + tradeoff, markdown=True)
    pdf.ln(1.8)

# ---------------------------------------------------------------- cover
pdf.set_fill_color(*NAVY)
pdf.rect(0, 0, 210, 52, style="F")
pdf.set_y(14)
pdf.set_font("Helvetica", "B", 26)
pdf.set_text_color(255, 255, 255)
pdf.cell(0, 12, "TaskForge", align="C")
pdf.set_y(28)
pdf.set_font("Helvetica", "", 13)
pdf.cell(0, 8, "Project Briefing & Engineering Decision Record", align="C")
pdf.set_y(58)
pdf.set_text_color(30, 30, 30)
pdf.set_font("Helvetica", "", 10)
pdf.multi_cell(0, 5.2,
    "Task/Project Management API  |  .NET 9 / C# 13  |  Clean Architecture + CQRS + Transactional Outbox\n"
    "Repository: github.com/LottaCodr/Taskforce  |  Status: PRs #1-#3 merged; PR #4 ready  |  Date: 15 December 2026\n"
    "Test suite: 87 tests (unit + integration), green in GitHub Actions CI", align="C")
pdf.ln(6)

# ---------------------------------------------------------------- 1
h1("1. Executive Summary")
p("TaskForge is a production-shaped multi-project task management service: a REST API covering "
  "identity, projects and membership, tasks with an enforced workflow state machine, task comments, "
  "and project-scoped labels with text search. It is built in .NET 9 with Clean Architecture, "
  "CQRS (MediatR), FluentValidation, EF Core and JWT auth.")
p("The goal of the build was never a scaffold. Every module is wired, validated and exercised: the "
  "suite holds 87 tests (49 original + 24 added with the comments/labels features + 6 with concurrency "
  "hardening + 8 with auth hardening), integration tests run the real HTTP pipeline against a private "
  "SQLite database, and every push and pull request to `main` is built and tested by GitHub Actions. "
  "The codebase carries its own design rationale; this briefing consolidates it for stakeholders and "
  "future maintainers.")
p("Deliverables landed as four pull requests: **PR #1** imported the TaskForge source; **PR #2** added "
  "the CI pipeline plus two feature sets (task comments; labels & search); **PR #3** closed the two "
  "review-cited concurrency findings (outbox leasing/claims and atomic task numbering); **PR #4** closed "
  "the authentication findings (refresh tokens with reuse detection, per-IP rate limiting, idempotency "
  "keys). PRs #1-#3 are merged into `main`; PR #4 is green in CI and ready to merge.")

# ---------------------------------------------------------------- 2
h1("2. What the Product Does")

h2("2.1 Identity & Access")
bullets([
    "`POST /api/auth/register` - validated registration, PBKDF2 password hashing, JWT issued on success.",
    "`POST /api/auth/login` - constant failure mode for 'unknown email' and 'wrong password' (no account enumeration).",
    "`POST /api/auth/refresh` / `POST /api/auth/logout` - refresh-token rotation with reuse detection and idempotent revocation (details in 4.10).",
    "`GET /api/users/me` - authenticated profile.",
    "Auth is stateless JWT bearer (HMAC-SHA256), 30-second clock skew tolerance; auth endpoints are rate limited per IP (10/min -> 429).",
])

h2("2.2 Projects & Membership")
bullets([
    "Projects get an auto-derived key from the name (e.g. `Task Forge` -> `TF`), unique across the system.",
    "Members are added by email (the account must already exist) with a role; the owner cannot be removed (422).",
    "Membership is the authorization boundary: non-members cannot see that a project exists.",
])
table(
    ["Role", "Read", "Write tasks/comments", "Manage members", "Manage labels"],
    [
        ["Owner", "yes", "yes", "yes", "yes"],
        ["Admin", "yes", "yes", "yes", "yes"],
        ["Member", "yes", "yes", "no", "no"],
        ["Viewer", "yes", "no", "no", "no"],
    ],
    (22, 20, 40, 32, 32),
)

h2("2.3 Tasks & Workflow")
bullets([
    "Tasks are numbered per project (`TF-1`, `TF-2`, ...) via a per-project counter claimed with atomic UPDATEs; a unique index on (ProjectId, TaskNumber) is the last-line arbiter.",
    "Title/description/priority/due date are editable; tasks can be assigned to project members or unassigned.",
    "Status changes are enforced by a state machine in the aggregate (422 on violation); entering `Done` stamps `CompletedAt`, leaving it clears the stamp.",
])
table(
    ["From", "Allowed transitions to"],
    [
        ["Backlog", "Todo, InProgress"],
        ["Todo", "InProgress, Done"],
        ["InProgress", "InReview, Todo"],
        ["InReview", "Done, InProgress"],
        ["Done", "InProgress (reopen only)"],
    ],
    (35, 100),
)

h2("2.4 Task Comments")
bullets([
    "Members with a writing role comment on tasks (validated body, max 2000 chars, trimmed).",
    "Comments list chronologically with paging; edits stamp `ModifiedAt` and are **author-only**.",
    "Deletion is allowed for the comment author or a project Owner/Admin (moderation path).",
    "Comment added/deleted events flow through the transactional outbox like every other mutation.",
])

h2("2.5 Labels & Search")
bullets([
    "Project-scoped labels with optional color; names are unique per project (unique index) and managed by Owner/Admin.",
    "Tasks carry a label set (replace semantics, max 20 per task, all labels must belong to the project).",
    "The task list can be filtered by status, assignee, **free-text search** over title/description, and **label**.",
    "Labels are surfaced on all task results, fetched with one batched query per page (no N+1).",
])

# ---------------------------------------------------------------- 3
h1("3. System Architecture")

h2("3.1 Layering & Dependency Direction")
p("The solution is four projects plus tests. Dependencies point inward only; the Domain knows nothing "
  "about EF Core, HTTP or JWT, and the Application knows persistence only through one interface.")
table(
    ["Project", "Responsibility", "May depend on"],
    [
        ["TaskForge.Domain", "Aggregates, invariants, workflow, domain events", "MediatR.Contracts only"],
        ["TaskForge.Application", "CQRS commands/queries, validators, behaviors, abstractions", "Domain"],
        ["TaskForge.Infrastructure", "EF Core, migrations, JWT, PBKDF2, clock, outbox dispatcher", "Application, Domain"],
        ["TaskForge.Api", "Minimal endpoints, contracts, middleware, composition", "Application, Infrastructure"],
        ["TaskForge.Tests", "Unit (domain) + integration (real HTTP pipeline)", "All of the above"],
    ],
    (42, 74, 52),
)

h2("3.2 Request Lifecycle")
numbered([
    "HTTP arrives at a minimal endpoint; JWT bearer middleware authenticates the caller.",
    "The endpoint is a thin adapter: it maps a request DTO to a MediatR command/query and branches on the `Result`.",
    "The MediatR pipeline runs `LoggingBehavior` then `ValidationBehavior` (fail fast, all failures at once, HTTP 400).",
    "The handler loads the aggregate, checks role policy via `ProjectPermissions`, and mutates through domain methods (invariants throw `DomainException` -> 422).",
    "`SaveChangesAsync` wraps the state change **and** the serialized domain events (`OutboxMessages` rows) in one database transaction.",
    "A background `OutboxDispatcher` claims rows with a conditional UPDATE and a two-minute lease, publishes each as a MediatR notification, and dead-letters it after five failed attempts - one message, one worker.",
    "Notification handlers (logging today; email/webhooks tomorrow) react without being on the write path.",
])

h2("3.3 Error Model")
bullets([
    "**Expected failures** (duplicate email, bad login, unknown label) return `Result.Failure` -> HTTP 400 with a stable error code.",
    "**Rule violations** (invalid workflow transition, removing the owner, empty body) throw `DomainException` -> HTTP 422 `business_rule_violated`.",
    "**Missing entities** throw `NotFoundException` -> 404; **role denials** throw `ForbiddenException` -> 403.",
    "All errors are RFC 7807 problem details produced by one middleware with stable `code` values (`auth.invalid_credentials`, `labels.duplicate_name`, ...).",
])

# ---------------------------------------------------------------- 4
h1("4. Engineering Decisions & Rationale")

h2("4.1 Architecture Style")
decision(
    "Clean Architecture + vertical feature slices + CQRS",
    "Each use case is one command/query record with its validator and handler, grouped by feature "
    "(`Tasks/Commands`, `Labels/Queries`, ...). Handlers read as use cases; cross-cutting concerns live "
    "in MediatR pipeline behaviors; layer boundaries are enforced by project references. CQRS keeps "
    "reads projectable and writes transactional without sharing models.",
    "more files and some ceremony per feature versus a fat service class; bought readable code, testable "
    "units and an obvious place for every rule.")

decision(
    "MediatR as the mediator, not a hand-rolled dispatcher",
    "Commands, queries, pipeline behaviors and domain-event notifications share one mechanism. "
    "The Domain references only `MediatR.Contracts` (contracts-only package) so events can implement "
    "INotification without dragging handlers or DI into the domain.",
    "a small pragmatic leak of a contracts interface into the Domain; documented and preferred over a "
    "duplicate marker interface plus adapter mapping noise.")

h2("4.2 Transactional Outbox")
decision(
    "Domain events are persisted in the same transaction as the state change",
    "`TaskForgeDbContext.SaveChangesAsync` wraps the write and the `OutboxMessages` insert in ONE "
    "transaction. A crash after commit cannot lose the event (it is already durable); a rolled-back "
    "state change cannot have published anything (the row rolls back with it). The write path has zero "
    "distributed-systems risk; handlers never call Publish directly.",
    "one extra INSERT batch per write on the same connection in the same transaction - negligible cost "
    "for a clear at-least-once contract with observable retries (`RetryCount`, `Error`) instead of "
    "'at-most-once or at-least-once depending on timing'.")
bullets([
    "Rejected alternative: `await mediator.Publish(...)` after SaveChanges - a second, non-transactional step; a crash in between drops the event forever.",
    "Rejected alternative: `TransactionScope`/ambient transactions - couples to System.Transactions, awkward in async, useless across stores.",
    "The dispatcher claims rows with a conditional UPDATE and a two-minute lease: a second worker sees the claim and moves on; crashed workers lose the lease and the row is retried, then dead-lettered after five attempts.",
])

h2("4.3 Failure Model")
decision(
    "Invariants throw; expected outcomes return Result",
    "'Invalid status transition' is a rule violation -> `DomainException` -> 422. 'Email already registered' "
    "is a normal outcome -> `Result.Failure` -> 400. Mixing the two would make failures ignorable or turn "
    "user input into exceptions. Endpoint bodies branch on `Result` via two small adapters (`ToOk`, `ToNoContent`).",
    "two failure channels to keep straight; bought explicit semantics and error codes that are stable for API clients.")

h2("4.4 Validation in the Pipeline")
decision(
    "FluentValidation runs in a MediatR pipeline behavior, not inside handlers",
    "Validators live next to their command and are auto-registered from the assembly. `ValidationBehavior` "
    "fails fast with ALL failures at once before the handler executes, so handlers contain no defensive checks "
    "and read as pure use cases.",
    None)

h2("4.5 HTTP Semantics in One Place")
decision(
    "ExceptionHandlingMiddleware maps exception types to RFC 7807 problem details",
    "One switch maps ValidationException -> 400, DomainException -> 422 (`business_rule_violated`), "
    "NotFoundException -> 404 (`not_found`), ForbiddenException -> 403, unknown -> 500. Clients key on "
    "the stable `code`, not on message text.",
    None)

h2("4.6 Existence Disclosure")
decision(
    "Non-members get 404, not 403, on reads",
    "Asking for someone else's project or task must not confirm that it exists. Query handlers return 404 for "
    "non-members; command handlers deny with 403 'not a member' only once the caller's own membership question "
    "is answered. Integration tests pin this behavior.",
    "slightly harder debugging (a 404 may be 'gone' or 'not yours'); bought real anti-enumeration posture.")

h2("4.7 Workflow as a Domain State Machine")
decision(
    "Status transitions are enforced by the aggregate, not a service",
    "`TaskItem.MoveTo` consults a transition graph (`TaskStatusTransitions`) and throws on illegal moves "
    "(including same-status and off-graph moves). `CompletedAt` stamping is part of the same rule: entering "
    "`Done` stamps it, leaving clears it. No entry point can bypass the rules because there is one aggregate method.",
    None)

h2("4.8 Task Numbering")
decision(
    "Per-project counter claimed with atomic UPDATEs",
    "Per-project numbering keeps human keys short (`TF-42`). `Project.NextTaskNumber` is claimed with a "
    "conditional UPDATE (affected-row count is the claim), bounded-retry on collision, and the unique index "
    "on (ProjectId, TaskNumber) remains the last-line arbiter. The earlier COUNT(*)+1 scheme had a race "
    "window under concurrent creates; the claim makes the number allocation serialized per project without "
    "holding a transaction open.",
    "one extra UPDATE per create; bought collision-free numbering under real concurrency, pinned by an "
    "integration test.")

h2("4.9 EF Translation Discipline")
decision(
    "Project to translatable shapes; page in the database; map to DTOs in memory; never N+1",
    "Queries use anonymous projections the provider can translate, `PagedList` does Skip/Take in SQL, and "
    "DTO mapping happens after materialization. The labels-on-tasks list fetches all labels for a page of "
    "tasks in ONE batched query (two queries total per request, constant). The label batch query uses the "
    "`SelectMany(collection, resultSelector)` form - the canonical JOIN shape; nested-Select variants proved "
    "fragile to translation on the SQLite provider.",
    "slightly more mapping code than Include-everything; bought predictable SQL and no hidden per-row queries.")

h2("4.10 Authentication & Authorization")
decision(
    "JWT bearer (HMAC-SHA256) + PBKDF2 password hashing + role policy in one static class",
    "Tokens are stateless with tight 30s clock skew. Login deliberately returns one failure mode for 'no such "
    "account' and 'wrong password' (no enumeration). Role rules live once in `ProjectPermissions` "
    "(`CanWrite`, `CanManageMembers`) and are reused by every handler, so a role change cannot silently "
    "diverge between endpoints.",
    None)
bullets([
    "**Refresh tokens** are issued at register/login: random 32 bytes, stored only as SHA-256 hashes with a "
    "7-day lifetime. `/auth/refresh` rotates the pair and links old to new (`ReplacedByHash`); presenting an "
    "already-rotated token is treated as a theft signal and kills the successor chain (one hop). "
    "`/auth/logout` revokes, idempotently.",
    "**Per-IP rate limiting** on the auth group: a fixed window of 10 requests/minute, then 429 "
    "`rate.too_many_requests` - brute force gets slow before it gets lucky.",
    "**Idempotency keys** on mutating endpoints: an `Idempotency-Key` header makes retries safe - the first "
    "execution records the body hash, status and response; a same-payload retry replays it byte-for-byte. "
    "A different payload on the same key is 422; a concurrent duplicate is 409 (unique (Key, Scope) index "
    "plus insert-race handling).",
])

h2("4.11 Persistence & Schema Conventions")
decision(
    "EF Core with the SQLite provider, swap-ready registration; FKs only where navigations exist",
    "One registration (`UseSqlite` -> connection string) stands between this and SQL Server/Postgres. Schema "
    "is owned by EF migrations applied on first run. Navigation-free foreign keys (TaskItem.ProjectId, "
    "comments' TaskItemId/AuthorId) are plain columns with targeted indexes - the codebase's consistent rule - "
    "while true relationships (Project.Members, the TaskLabels join) carry real FK constraints with cascade.",
    "no DB-level referential integrity for plain columns; bought simple, navigation-free aggregates and an "
    "honest mapping style where FKs appear exactly where a relationship is modeled.")

decision(
    "Hand-written migration + generator-faithful snapshot for the many-to-many join",
    "The `AddCommentsAndLabels` migration creates TaskComments, Labels and the TaskLabels join (composite key, "
    "cascade FKs). The model snapshot/Designer represent the join the way EF's own CSharpSnapshotGenerator does: "
    "a shared-type entity block (`modelBuilder.Entity(\"TaskLabels\", ...)`) plus plain HasOne/WithMany FK blocks - "
    "the generator never emits `UsingEntity<T>` in snapshots.",
    "hand-written migration code needs care; verified green by CI and kept faithful to tool output so future "
    "`dotnet ef migrations add` diffs stay clean.")

h2("4.12 Comments - Policy Decisions")
bullets([
    "**Author-only edit** - nobody, not even an admin, rewrites someone's words; `ModifiedAt` is stamped for transparency.",
    "**Author-or-admin delete** - authors control their content, Owner/Admin hold the moderation lever (one rule, in one handler).",
    "Add/delete raise outbox events; edit is a silent metadata change (consistent with `UpdateDetails` on tasks).",
    "Body rules: required, trimmed, max 2000 chars - FluentValidation for the 400, a domain guard as the last line.",
    "Comment lookups are scoped by (commentId, taskId): a comment id from another task is a 404, not a 403.",
])

h2("4.13 Labels - Modeling & Policy Decisions")
bullets([
    "**Project-scoped labels** with unique (ProjectId, Name): the same word can mean different things in different projects.",
    "**Owner/Admin create/delete; writers assign** - labels are project structure (like membership); tagging is daily work.",
    "**Replace-set semantics** on task labels (idempotent PUT), capped at 20 per task by a domain invariant.",
    "Many-to-many via the `TaskLabels` join table; `SetLabels` detects 'unchanged' by entity identity (EF hands "
    "out one instance per row) so it works before ids exist and avoids pointless writes.",
    "Deleting a label detaches it everywhere (join rows cascade) - no orphaned taggings.",
    "Unknown label ids in a set request are a `labels.not_found` Result (400): an expected user error, not a crash.",
])

h2("4.14 Testing Strategy")
decision(
    "Two layers: domain unit tests + integration tests through the real pipeline",
    "Unit tests pin aggregate invariants (state machine, label caps, comment rules, events). Integration tests "
    "boot the real app with `WebApplicationFactory` against a private SQLite in-memory database per test class, "
    "exercising routing, model binding, JWT, the MediatR pipeline, EF Core and the outbox end-to-end - with "
    "assertions on 400/401/403/404/422 semantics. 87 tests total.",
    "integration tests are slower than pure unit tests; bought confidence that the HTTP surface actually behaves.")

h2("4.15 CI Design")
decision(
    "GitHub Actions: build + full suite on every push/PR to main, failures as annotations",
    "One workflow restores (with NuGet caching), builds Release, and runs `dotnet test` emitting TRX results. A "
    "report step parses the TRX and converts failures into `::error` workflow annotations, so failed test names "
    "and messages surface directly in the PR checks UI. Concurrency groups cancel superseded runs.",
    None)

h2("4.16 Naming Decisions")
bullets([
    "`TaskItem` is the aggregate name; `TaskStatus`/`TaskPriority`/`ProjectRole` are global using aliases - "
    "the vocabulary stays honest while avoiding collisions with `System.Threading.Tasks.TaskStatus`.",
    "Expected-failure errors are named constants grouped by area (`AuthErrors`, `ProjectErrors`, `TaskErrors`, "
    "`CommentErrors`, `LabelErrors`) - error codes are API contract.",
])

# ---------------------------------------------------------------- 5
h1("5. Verification & Evidence")
bullets([
    "**87 tests**, all green: 49 original (domain invariants + integration flows incl. 401/403/404/400/422), "
    "24 from the comments/labels wave, 6 from the concurrency wave (outbox leasing, number claims) and "
    "8 from the auth wave (rotation, reuse kill, logout, brute-force 429, idempotent replay).",
    "**CI**: every push/PR to `main` builds Release and runs the suite on .NET 9; each wave was iterated "
    "to green through real CI failures (snapshot API misuse, an EF translation failure, a namespace typo), "
    "with TRX-parsed `::error` annotations surfacing failing test names in the PR checks UI.",
    "**Live-run evidence** (original build): registration -> project -> task -> valid/invalid transitions verified "
    "over HTTP against a running instance; the `OutboxMessages` table was inspected afterwards - 5 events, "
    "all processed, 0 retries.",
    "**Design integrity**: 0 warnings on build; dependency direction enforced by project references; error "
    "semantics pinned by tests.",
])

# ---------------------------------------------------------------- 6
h1("6. Hardening Review - Findings and Status")
p("The engineering review's findings were treated as acceptance criteria. Status as of PR #4:")
table(
    ["Finding", "Status", "What was done"],
    [
        ["Outbox dispatcher has no lease; two instances could relay the same row",
         "CLOSED (PR #3)",
         "ProcessingOn/Owner columns; rows claimed with a conditional UPDATE and a 2-minute lease; five attempts then dead-letter (MarkDead)"],
        ["Task numbering is COUNT(*)+1 under concurrency",
         "CLOSED (PR #3)",
         "Per-project NextTaskNumber claimed with atomic UPDATEs and bounded retry; unique index remains the arbiter"],
        ["No refresh tokens / revocation; short-lived access tokens only",
         "CLOSED (PR #4)",
         "Rotating refresh tokens (SHA-256 at rest, 7-day lifetime) with reuse detection and successor-chain kill; idempotent logout"],
        ["No rate limiting on auth endpoints",
         "CLOSED (PR #4)",
         "Fixed window, 10 requests/minute per IP on /api/auth/* -> 429 rate.too_many_requests"],
        ["No idempotency keys on command endpoints",
         "CLOSED (PR #4)",
         "Idempotency-Key header: stored response replayed for same payload (422 on mismatch, 409 on concurrent duplicate)"],
        ["Unique constraints at the database level",
         "CLOSED (PR #3/#4)",
         "Unique indexes on (ProjectId, TaskNumber), RefreshTokens.TokenHash, IdempotencyKeys (Key, Scope)"],
    ],
    (48, 26, 92),
)
p("Still open, and honest about it: a dead-letter view and redelivery flow for outbox rows; request-size "
  "limits and rate-limit coverage beyond auth; whole-family revocation in one step (today the reuse kill "
  "is one hop); end-to-end delivery de-dup on the webhook consumer side. Feature candidates beyond those: "
  "a project activity feed straight from the outbox stream, project archiving, and label rename/merge tooling.")

# ---------------------------------------------------------------- 7
h1("7. Appendix A - API Surface")
table(
    ["Method & path", "Who", "Notes"],
    [
        ["POST /api/auth/register | login", "anonymous", "JWT access + refresh pair; no account enumeration"],
        ["POST /api/auth/refresh | logout", "anonymous (token in body)", "rotate / revoke; reuse detection"],
        ["GET /api/users/me", "authenticated", "profile"],
        ["POST /api/projects", "authenticated", "key auto-derived, unique"],
        ["GET /api/projects", "member (implicit)", "paged, with task counts"],
        ["GET /api/projects/{id}", "member", "non-members get 404"],
        ["POST/DELETE .../members", "Owner/Admin", "add by email; owner cannot be removed (422)"],
        ["POST .../tasks", "writer", "per-project number TF-n; honours Idempotency-Key"],
        ["GET .../tasks", "member", "filter: status, assignee, search, labelId; paged"],
        ["GET .../tasks/{n}", "member", "single task with labels"],
        ["PUT .../tasks/{n}", "writer", "title/description/priority/due date"],
        ["PATCH .../tasks/{n}/status", "writer", "state-machine enforced (422)"],
        ["PATCH .../tasks/{n}/assignee", "writer", "member or unassign"],
        ["PUT .../tasks/{n}/labels", "writer", "replace label set (max 20)"],
        ["POST .../tasks/{n}/comments", "writer", "201, body max 2000"],
        ["GET .../tasks/{n}/comments", "member", "chronological, paged"],
        ["PUT .../comments/{id}", "author only", "stamps ModifiedAt"],
        ["DELETE .../comments/{id}", "author or Owner/Admin", "204"],
        ["POST /api/projects/{id}/labels", "Owner/Admin", "unique name per project"],
        ["GET /api/projects/{id}/labels", "member", "ordered by name"],
        ["DELETE .../labels/{labelId}", "Owner/Admin", "detaches from all tasks"],
    ],
    (56, 34, 76),
)

h1("8. Appendix B - Stable Error Codes")
table(
    ["Code", "HTTP", "Meaning"],
    [
        ["auth.invalid_credentials", "400", "wrong email or password (uniform)"],
        ["auth.duplicate_email", "400", "registration with an existing email"],
        ["auth.invalid_refresh_token", "400", "refresh token unknown, expired or revoked"],
        ["auth.refresh_token_reuse", "400", "rotated token replayed (theft signal; successor killed)"],
        ["rate.too_many_requests", "429", "auth rate limit exceeded (10/min per IP)"],
        ["idempotency.payload_mismatch", "422", "same Idempotency-Key, different payload"],
        ["idempotency.in_flight", "409", "duplicate concurrent with the original request"],
        ["projects.not_found / tasks.not_found", "404", "missing - or not yours (no disclosure)"],
        ["projects.cannot_remove_owner", "422", "owner removal attempted"],
        ["projects.duplicate_key", "400", "project key collision"],
        ["tasks.no_write_permission", "403", "Viewer attempted a write"],
        ["tasks.user_not_found", "400", "assignment target missing"],
        ["comments.not_author", "403", "non-author edit attempted"],
        ["comments.no_delete_permission", "403", "non-author, non-admin delete"],
        ["labels.duplicate_name", "400", "label name collision within project"],
        ["labels.not_found", "400", "label ids not in this project"],
        ["labels.no_manage_permission", "403", "non-admin label management"],
        ["business_rule_violated", "422", "domain invariant (workflow, membership rules)"],
    ],
    (58, 16, 92),
)

h1("9. Delivery History")
bullets([
    "**PR #1** - imported TaskForge source (100 files: Domain, Application, Infrastructure, Api, Tests, "
    "migration, README).",
    "**PR #2** - GitHub Actions CI; task comments; labels & search; migration `AddCommentsAndLabels`; "
    "24 new tests; README updates. Iterated to a green pipeline via the CI annotation feedback loop.",
    "**PR #3** - concurrency hardening: outbox leasing and conditional claims (with dead-lettering), "
    "atomic per-project task numbering; migration `AddOutboxLeaseAndProjectSequence`; 6 new tests.",
    "**PR #4** - auth hardening: rotating refresh tokens with reuse detection, per-IP rate limiting on "
    "auth, Idempotency-Key replay protection on mutating endpoints; migration `AddAuthHardening`; 8 new tests.",
    "PRs #1-#3 merged; PR #4 green in CI (87 tests), December 2026.",
])

pdf.output("/home/user/Taskforce/briefing/TaskForge-Project-Briefing.pdf")
print("PDF written")
