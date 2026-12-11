# ADR-0006: Host the production database on Neon's free plan

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

Production went down because its database disappeared. Every Render deploy
since then fails during migrations with `SocketException: Name or service not
known`: the host in `ConnectionStrings__Default` no longer resolves. The
database was a free Render PostgreSQL instance, and free instances on Render
expire and are deleted. With no database, the API cannot start, and the
web client has no backend.

The hard constraint is cost: everything must fit a free tier (see the project
constraints). The API runs as a Render free web service in the Oregon region,
which already sleeps when idle and accepts a cold start.

## Decision

Host the production PostgreSQL database on **Neon's free plan**, in an AWS
Oregon region (`us-west-2`), close to the Render service.

The API connects with Npgsql's key-value connection string over TLS that
verifies the server: `SSL Mode=VerifyFull;Channel Binding=Require`, using
Neon's **direct** (unpooled) endpoint. `SSL Mode=Require` is not enough: in
Npgsql it encrypts without validating the certificate, so anyone on the network
path could impersonate the server and ask for the password in clear text.
`Channel Binding=Require` also ties the SCRAM authentication to that TLS
session.
The connection string lives only in Render's environment
(`ConnectionStrings__Default`). It is never committed or stored in CI
secrets.

## Consequences

### What this buys us

- The database no longer expires on a timer, so the outage that triggered this
  decision does not come back on its own.
- It is standard PostgreSQL: EF Core migrations, the Npgsql provider and the
  local `postgres:15` setup keep working unchanged.
- Compute scales to zero when idle, which matches a portfolio API that is idle
  most of the time.

### What this costs us

- A second provider account to own, with its own limits. Storage is small, and
  hitting a limit stops writes.
- Cold starts stack. After idle time, the first request waits for Render to wake
  the API **and** for Neon to resume the database.
- While the API is awake, Health Checks UI polls `/api/health` every 10 seconds,
  and that check opens a database connection. This keeps Neon's compute awake
  and uses up the plan's compute allowance. Revisit the polling interval or the
  check if that allowance becomes a problem.
- The database is now on the public internet, not on Render's private network,
  so it relies on verified TLS and a strong generated password. `VerifyFull`
  needs Neon's certificate authority in the container's trust store; it is a
  public CA, but a base image change that drops it would stop the API from
  starting.
- The direct endpoint has no pooler. That is fine for a single instance, but
  scaling out the API would need Neon's pooled endpoint, which uses PgBouncer in
  transaction mode and needs Npgsql settings checked before switching.

## Alternatives considered

### A new free Render PostgreSQL instance

Fastest to set up, and the API would reach it over Render's private network.
Rejected because it expires again: the same outage and data loss would come
back on every cycle.

### Supabase free plan

Does not expire. Rejected because free projects pause after a week without
activity and must be resumed by hand in the dashboard. That is the expected
traffic pattern of a portfolio project, so it would be down most of the time.

## Revisit when

- The free plan's storage or compute limits are reached, or
- the API needs more than one instance (switch to the pooled endpoint), or
- the free-tier constraint is lifted and a managed database on the same network
  as the API becomes affordable.
