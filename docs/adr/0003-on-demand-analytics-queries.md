# ADR-0003: Compute analytics on demand, behind a dedicated query contract

- **Status:** Accepted
- **Date:** 2026-08-11

## Context

The `analytics` role needs answers like "how many quizzes were created", "which
question do players get wrong most often", "which question do they get right
most often", "which quiz is the favourite". These are aggregate reads over the
same data the game writes.

The constraint is the free tier: a single small PostgreSQL instance, no replica,
no read pool, and no budget for a warehouse or a scheduled worker. Analytical
reads and gameplay writes will contend for the same instance.

There is also no quiz domain yet, and therefore no traffic to reason from. Any
pre-aggregation designed now would be optimising against a guess.

## Decision

Answer analytics questions with **aggregate SQL computed at request time**
against the transactional tables — no summary tables, no projections, no
materialised views.

Put every one of those queries behind a dedicated contract, `IAnalyticsQueries`,
owned by `Application` and implemented in `Infrastructure`. Analytics reads do
not go through the domain repositories and are not expressed as entity graphs;
they project straight to response DTOs.

## Consequences

### What this buys us

- No duplicated state, so no divergence between the numbers and the facts.
- Nothing to rebuild, backfill or reconcile.
- A new question is a new query, not a new pipeline — which matters while the
  product is still discovering what it wants to ask.

### What this costs us

- **Every dashboard load is a scan.** On a free-tier instance with no replica,
  the analyst's query competes with the player's round. The first symptom will
  be gameplay latency, not a slow dashboard — and that is a confusing signal to
  debug.
- Cost grows with history. These queries get slower every day the product is
  alive, with no natural ceiling.
- Indexes will have to be designed for read patterns that also slow down the
  write path.

The `IAnalyticsQueries` boundary is what makes those costs affordable: replacing
on-demand computation with a summary table becomes a change behind one
interface, not surgery across controllers.

## Alternatives considered

### Summary tables updated on write (when an attempt finishes)

O(1) reads — exactly what a free tier wants. Rejected for now because it is
double-writing state that can drift, it needs a rebuild path from day one, and
above all **it can only answer questions you predicted**. With no domain
written, every prediction would be a guess. This is the designated successor.

### Append-only attempt events plus projections

Answers questions about the past that nobody had thought to ask — the design
with the most to teach. Rejected because projections want a worker, and the free
tier does not provide one: running them in-process as a `HostedService` means
losing events to Render's cold starts, which is worse than not having them.

## Revisit when

A single analytics query exceeds **~1 s** on production data, **or** p95 latency
on a gameplay endpoint degrades measurably while a dashboard is open. Either one
is the trigger to move the offending query — only that query — to a summary
table maintained on write.
