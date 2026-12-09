# ADR-0004: Anonymous players are persisted users

- **Status:** Accepted
- **Date:** 2026-08-11

## Context

The mobile client must let a player install the app and play immediately, with
no account. Those sessions still have to produce metrics, and a player who
later creates an account should keep the history they built while anonymous —
losing it is a product failure, not a technical detail.

The domain already anticipates this: `User.IsAnonymous` exists, and
`RegisterAnonymousUserRequest` (nickname only) exists. Neither is wired to
anything yet.

The free tier constrains the storage side: a small Postgres instance where every
install that never converts is a row that stays forever.

## Decision

On first play, create a real `User` row with `IsAnonymous = true` and no
credentials, and issue a **long-lived JWT** that the mobile client stores on the
device. Anonymous play is authenticated play — the same endpoints, the same
claims pipeline, a different role and flag.

Converting to a registered account attaches email, password and date of birth to
the **existing** row, so the history carries over with no data migration.

Anonymous users that never convert are subject to a retention policy: rows
untouched past a defined TTL are deleted, along with their attempts.

## Consequences

### What this buys us

- One identity model for both paths. Gameplay code never branches on "do we
  know who this is".
- Conversion is an update, not a merge — no reconciling two histories.
- Per-question analytics works for anonymous players, which is most of the
  traffic a game like this sees.

### What this costs us

- **Orphan rows accumulate** on a small instance: every install that is opened
  once and abandoned is a permanent user. The TTL cleanup is not optional, and
  it is a job the free tier gives us nowhere good to run.
- A long-lived token is a permanent credential sitting on a device. It cannot be
  rotated by a login, and revoking it means a token blacklist we do not have.
  Keep its scope narrow: an anonymous token grants play, nothing else.
- History is bound to the device, not the person. Reinstall the app or change
  phones before converting and the history is gone, with no recovery path we can
  offer.
- An anonymous player is still a tracked subject. Attempt metrics tied to a
  device-scoped identity are behavioural data about a person we chose not to
  name — decide deliberately, per field, what is aggregate and what is
  identifiable.

## Alternatives considered

### No identity — anonymous play only increments aggregate counters

Zero personal data, zero retention problem, nothing to secure. Rejected because
it forecloses conversion: there is no history to carry into the new account, and
"which question did this player get wrong" becomes unanswerable for the majority
of sessions.

### A client-generated GUID sent as a header, with no user row

Cheap and stateless. Rejected because it is forgeable — anyone can send someone
else's GUID and claim their history. Adequate for a metric, not for anything the
product treats as belonging to a player.

## Revisit when

Anonymous rows exceed roughly **10×** the registered-user count, or the free-tier
storage quota comes into view — whichever lands first. Either one means the TTL
policy is not keeping up and needs to become stricter or move off the request
path.
