# ADR-0001: Serve both clients from a single modular deployment

- **Status:** Accepted
- **Date:** 2026-08-11

## Context

The API serves two clients with opposite purposes:

- a **web back-office** where `creator` authors questions and quizzes,
  `analytics` reads statistics, and `admin` manages users;
- a **mobile game** where a player — anonymous or authenticated — plays quizzes.

There is no live multiplayer: every player plays alone. No realtime transport is
required.

The binding constraint is **cost**: the project runs on free tiers (Render for
the API, Cloudflare for the web client). A free Render web service sleeps when
idle and the free Postgres instance is small, with no replica and a low
connection ceiling. Any design that assumes a second always-on process, a
dedicated worker, or managed infrastructure is out of budget before it is
discussed.

## Decision

Ship **one deployable** containing four internal modules — `Identity`,
`Authoring`, `Gameplay`, `Analytics` — with explicit boundaries between them,
and group routes by audience (`/api/admin/*`, `/api/play/*`) so that each group
carries its own authorization policy rather than relying on per-endpoint
attributes alone.

Module boundaries are maintained by convention and enforced in code review, not
by the compiler. Modules do not get their own `.csproj` until one of them is
extracted.

## Consequences

### What this buys us

- One Render slot, one pipeline, one cold start.
- A cheap path to splitting later: a module with an explicit boundary is a
  candidate for extraction; a tangle is not.
- Route grouping makes the authorization surface auditable — you can read the
  policy of the whole back-office in one place.

### What this costs us

- **The compiler does not enforce the boundary.** Nothing stops `Gameplay` from
  reaching into `Authoring` internals; only review does. Discipline without a
  tool decays, and this is the decision most likely to be violated silently.
- Back-office and game share a host, a port and a process. An authorization
  defect does not leak one quiz — it leaks the back-office. Every new route
  starts with an explicit `[Authorize]`; public is the exception that must
  justify itself.
- Back-office traffic and game traffic compete for the same process. Under the
  free tier they also compete for the same cold start.

## Alternatives considered

### Two deployments (Management API and Game API) over a shared database

Would have given real surface isolation and independent scaling — the strongest
security posture of the three. Rejected because it doubles the free-tier
footprint: two sleeping services, two cold starts, two pipelines, duplicated
authentication, and two connection pools against a Postgres instance that has
few connections to give. The hard constraint vetoes it.

### One API with no internal modules, separated only by role

The current shape. Cheapest to keep, and it works. Rejected because it makes the
boundary invisible: without a named module, coupling between authoring and
gameplay accretes by accident and the extraction in the alternative above stops
being possible at any reasonable cost.

## Revisit when

- The free-tier constraint is lifted (paid Render plan, or a move to a provider
  with an always-on free container), **and**
- back-office traffic starts affecting player-facing latency, **or**
- an authorization defect reaches production.

Any one of the last two alone is a warning; the first plus either is the trigger
to extract `Authoring` + `Analytics` into a second deployment.
