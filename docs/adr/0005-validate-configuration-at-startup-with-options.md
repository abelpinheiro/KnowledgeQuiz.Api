# ADR-0005: Validate required configuration at startup with the Options pattern

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

All secrets and environment-specific settings reach the API through environment
variables (`ConnectionStrings__Default`, `Jwt__Key`, `Jwt__Issuer`,
`Jwt__Audience`, ...). Today they are read as loose strings at the point of use:
`configuration["Jwt:Key"]!` in the JWT bearer setup and again in
`UserRepository` when a token is issued.

Nothing checks them up front. Observed with `Jwt__Key` unset: the process starts
and reports healthy enough to accept traffic, then **every request — including
`GET /` — fails with HTTP 500**, because the bearer options are built lazily on
the first request that passes through the authentication middleware. On Render's
free tier this is the worst failure shape: the deploy looks successful and the
outage only shows up when a user arrives.

HS256 also requires a key of at least 256 bits (32 bytes). A shorter key is
accepted by configuration and only fails when a token is signed.

## Decision

Bind each group of required settings to a strongly typed options class
(`JwtOptions`, and the database connection settings) and register it with
`.ValidateDataAnnotations()` — plus custom validation where attributes are not
enough, such as the key length in **bytes** — and `.ValidateOnStart()`.

The application must not start with missing or invalid configuration. The
failure message names the offending setting and never prints its value.

Consumers depend on `IOptions<T>` instead of reading `IConfiguration` by key,
including the JWT bearer configuration, so every reader sees the validated
values.

## Consequences

### What this buys us

- A misconfigured deploy fails at startup, visibly, instead of serving 500s.
- One place declares what the service needs to run; adding a setting means
  adding a property and its rule, not remembering every call site.
- Validation is unit-testable without a host or a database.
- Typed settings remove the scattered `!` null-forgiving reads.

### What this costs us

- Existing readers must be refactored to `IOptions<T>`. The JWT bearer handler
  needs its options configured from the validated `JwtOptions`, not from
  `IConfiguration`, which is less obvious than the current inline code.
- `ValidateOnStart` fires when the host starts. Anything that runs before
  `app.Run()` — today, migrations and seeding in `SeedAsync` — runs against
  unvalidated configuration unless the options are resolved explicitly first.
- Data-annotation attributes validate characters, not bytes: key-length rules
  need custom validation, and that is easy to get subtly wrong.

## Alternatives considered

### Manual checks in `Program.cs`

About ten lines right after `CreateBuilder`, no refactoring of consumers. It
would have fixed the observed outage the same day. Rejected because validation
lives far from the code that uses each value, nothing forces the next setting to
be added to the list, and consumers keep reading untyped strings.

### Keep lazy reads and rely on health checks

No code change beyond the health check. Rejected because a failing health check
only says *that* the instance is broken, not *why*: the operator still has to
dig a generic `Value cannot be null` out of the logs, and a setting that is read
only on a rarely used path would pass every health check.

## Revisit when

The API moves to a secret store with runtime rotation (for example Azure Key
Vault or AWS Secrets Manager with reload). At that point validation must also
run on reload, not only at startup, and `IOptionsMonitor<T>` replaces
`IOptions<T>` for the rotated values.
