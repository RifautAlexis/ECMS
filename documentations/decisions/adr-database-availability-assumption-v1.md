# ADR: Database Availability Assumption for ECMS V1

## Status

Accepted

## Context

ECMS maintains authoritative current device state and evaluated alarm results in memory and persists accepted changes to a database. Supporting continued supervision during database outages would require additional mechanisms such as durable buffering, replay, reconciliation, or a second state store.

ECMS V1 targets resource-constrained embedded deployments and prioritizes simplicity, normal-operation consistency, and maintainability. Database high availability and database-outage operation are not required product capabilities for V1.

## Decision

ECMS V1 assumes that the database is available during normal operation.

The application shall:

- Process collection results in the normal in-memory Core state flow.
- Persist accepted state and affected alarm results atomically during normal operation.
- Make committed state available to external consumers only after successful persistence.
- Report persistence failures through ordinary application error handling.
- Avoid treating uncommitted changes as accepted authoritative state.
- Be allowed to become unavailable when the database is unavailable.

ECMS V1 shall not implement:

- A secondary in-memory database.
- A durable command or update journal.
- Command replay after database recovery.
- Special operational-update buffering during database outages.
- State reconciliation after database recovery.
- Continued API availability as a database-failure mode.

## Alternatives considered

### Continue in memory and reconcile later

Rejected for V1 because it would expose potentially unpersisted state, require reconciliation rules, and increase complexity on embedded deployments.

### Durable journal and replay

Rejected for V1 because it would add storage, replay, ordering, and recovery semantics that are not required by the product scope.

### Secondary state store

Rejected for V1 because it would duplicate authoritative-state responsibilities and require additional consistency and recovery mechanisms.

## Consequences

### Positive consequences

- Simpler state ownership and failure handling.
- No recovery replay or reconciliation subsystem.
- Clear distinction between committed and uncommitted state.
- Lower resource and operational complexity.
- Easier validation of measurement/alarm consistency during normal operation.

### Negative consequences

- Device supervision and API availability may be interrupted by database failures.
- Operational state changes may be unavailable until database access is restored.
- Database availability becomes an important deployment and operational prerequisite.

## Related requirements

- `ECMS-CN-029` — Consistent persistence of accepted state and alarm results.
- `ECMS-CN-031` — Failed persistence is not reported as successful.
- `ECMS-CN-032` — ECMS may become unavailable during database failure.
- `ECMS-CN-033` — V1 excludes degraded database-failure mechanisms.
