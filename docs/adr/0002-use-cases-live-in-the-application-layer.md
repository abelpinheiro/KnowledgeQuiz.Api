# ADR-0002: Use cases live in the Application layer

- **Status:** Accepted
- **Date:** 2026-08-11

## Context

The solution is split into `Domain`, `Application`, `Infrastructure` and
`WebApi`, and the project references follow the intended dependency rule. The
placement of behaviour does not.

`Infrastructure/Repositories/UserRepository.cs` validates input, hashes
passwords, resolves roles, issues JWTs and reports metrics. That is a use case
wearing the name of a repository. `Application` holds only DTOs and one
interface; it carries no behaviour at all.

The observable cost today: **login cannot be tested without a PostgreSQL
instance**, because the rule and the persistence live in the same class. The
three test projects contain three empty placeholder tests, so nothing has
pushed back on this yet.

## Decision

Introduce a **service layer in `Application`** — `IAuthService`, `IQuizService`
and their siblings, one service per cohesive area — that owns orchestration and
business rules. Repositories go back to being persistence only: query, insert,
update, delete. Cross-cutting infrastructure concerns (JWT issuance, password
hashing) sit behind `Application`-owned interfaces implemented in
`Infrastructure`.

Controllers depend on services, never on repositories, and never on
`Infrastructure` types. The current imports of
`Infrastructure.Observability.Telemetry.AppMetrics` in the controllers are part
of what this decision removes.

The migration is incremental, one vertical slice at a time. `Login` is the pilot
slice, and the test that proves the layer is real is a unit test for invalid
credentials that touches no database.

## Consequences

### What this buys us

- Business rules become testable without infrastructure — the pyramid gets a
  base it currently does not have.
- The dependency rule stops being decorative: `Application` finally holds
  something worth depending on.
- New rules have an obvious home, so they stop being written wherever the EF
  context happens to be in scope.

### What this costs us

- One more layer of indirection on every call path. For a use case that is
  genuinely a passthrough, the service adds a file and buys nothing that day.
- **Services grow.** The default destiny of this pattern is an 800-line
  `UserService` that is the old repository with a new name. The countermeasure
  is splitting by use case cohesion before the file gets comfortable, and that
  is a judgement call made repeatedly, not once.
- The migration touches working code. Every slice moved is a chance to break
  behaviour that has no test protecting it — which is why the pilot slice ships
  with its test.

## Alternatives considered

### Keep the rules inside the repositories

Zero refactoring cost, and the code works today. Rejected because it locks in
the property that every business rule is only testable against Postgres, and
because the quiz domain — the entire product, still unwritten — would be built
on the same shape and multiply it.

### One handler per use case (CQRS, MediatR or a hand-rolled dispatcher)

The strongest option for isolation: each use case is a small, separately
testable unit, and validation, logging and metrics fall out of the pipeline for
free. It is also the option that teaches the most.

Rejected **for now** on delivery grounds — it charges boilerplate on every
endpoint of a product whose domain has not been written yet, and MediatR moved
to a paid commercial licence from v13 onward, so the hand-rolled dispatcher
becomes the realistic path and that is more scope. Kept explicitly as the
successor: a service layer with narrow, use-case-shaped methods converts to
handlers mechanically.

## Revisit when

The number of use cases in any single service passes roughly **15**, or a
service file passes **300 lines** — whichever comes first. At that point the
service is a namespace pretending to be a class, and the conversion to
per-use-case handlers has become cheaper than the next split.
