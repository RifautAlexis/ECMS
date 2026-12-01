# ECMS — Project Constraints and Non-Functional Requirements

## 1. Document status

This document records the current project-wide constraints and non-functional requirements for ECMS. It preserves unresolved technical decisions as explicit architecture topics and does not select implementation details where requirements are not yet settled.

## 2. Supported deployment environments

**ECMS-CN-001** — ECMS MUST support deployment on embedded computers, single-board computers, compact industrial computers, and on-premises Linux servers.

**ECMS-CN-002** — The reference embedded platform MUST have performance characteristics comparable to a Raspberry Pi 5.

**ECMS-CN-003** — The initial supported CPU architectures MUST be:

- Linux ARM64.
- Linux x86-64.

**ECMS-CN-004** — Windows and non-Linux operating systems are outside the initial project scope.

**ECMS-CN-005** — ECMS and its required dependencies MUST be compatible with each supported Linux architecture and deployment environment.

**ECMS-CN-006** — ECMS MUST operate autonomously on its host and MUST NOT require an external cloud service for core supervision, alarm evaluation, or current-state persistence.

## 3. Capacity and performance targets

The following values are initial assumptions and targets. They are not validated guarantees until representative performance testing is completed.

**ECMS-CN-007** — An ECMS instance is expected to supervise approximately 5 to 150 devices, with approximately 50 devices representing a typical deployment.

**ECMS-CN-008** — ECMS MUST support operation with no registered devices.

**ECMS-CN-009** — Normal polling SHOULD target an interval of approximately 2–3 seconds per device.

**ECMS-CN-010** — The polling interval target applies independently to each device and MUST NOT be interpreted as a global interval between all polling requests.

**ECMS-CN-011** — Polling MUST support concurrent asynchronous operations so that slow or unresponsive devices do not unnecessarily delay unrelated devices.

**ECMS-CN-012** — Polling concurrency and scheduling MUST remain compatible with the resource constraints of embedded deployment environments.

**ECMS-CN-013** — Device property counts may vary. Initial study cases include approximately 10, 30, and 50 properties per device.

**ECMS-CN-014** — ECMS MUST maintain current operational state without retaining historical measurements or alarm-event history.

**ECMS-CN-015** — The supported maximum device capacity, achievable polling frequency, and resource budgets MUST be validated through testing under representative device counts, property volumes, response times, and network conditions.

## 4. Resource consumption

**ECMS-CN-016** — ECMS SHOULD support continuous operation on resource-constrained embedded platforms.

Performance validation MUST measure, at minimum:

- Memory consumption.
- CPU utilization.
- Database storage consumption.
- Application-log storage consumption.
- Audit-log storage consumption.
- Concurrent polling operations.
- Alarm evaluation overhead.
- Startup duration.
- Long-duration resource stability.

No numerical CPU, RAM, storage, concurrency, or property-count budgets have yet been approved. These values MUST be established from benchmark results rather than arbitrary assumptions.

## 5. Application initialization and readiness

**ECMS-CN-017** — ECMS deployment MUST support automatic recovery through Linux service management, such as `systemd` or an equivalent mechanism. This does not require systemd-specific readiness or watchdog integration within the ECMS application.

**ECMS-CN-018** — ECMS MUST automatically resume supervision after an unexpected process termination, system reboot, or power loss once the operating system and required resources are available.

**ECMS-CN-019** — Ordinary recovery MUST NOT require operator intervention.

Application initialization includes configuration validation, database initialization, dependency setup, and restoration of persistent definitions.

**ECMS-CN-021** — ECMS MUST NOT impose a fixed maximum duration on application initialization or initial device connectivity resolution. ECMS MAY take as much time as required to complete the startup lifecycle, subject to configured retry, timeout, scheduling, and failure policies.

Startup duration may vary according to database availability, device count, polling concurrency, polling timeouts, failure thresholds, device response times, and resource availability.

**ECMS-CN-022** — The HTTPS listener MUST expose readiness information during initialization once a usable server certificate is available.

**ECMS-CN-023** — Operational API endpoints MUST return HTTP `503 Service Unavailable` until ECMS is fully ready.

**ECMS-CN-024** — Mutating API operations MUST be rejected until ECMS is fully ready.

**ECMS-CN-025** — Previously persisted operational measurements and alarm evaluation results MUST NOT be exposed as current state during startup initialization.

**ECMS-CN-074** — ECMS MUST expose an unauthenticated HTTPS `GET /health/live` endpoint that reports only minimal liveness information.

**ECMS-CN-075** — ECMS MUST expose an unauthenticated HTTPS `GET /health/ready` endpoint that reports only minimal readiness information.

**ECMS-CN-076** — ECMS MUST represent at least the application states `Initializing`, `Ready`, and `Failed`.

**ECMS-CN-077** — Operational API endpoints, including mutating endpoints, MUST return HTTP `503 Service Unavailable` until the application reaches `Ready`.

**ECMS-CN-078** — ECMS MUST NOT impose a fixed global initialization deadline and MUST NOT remain silently in `Initializing` after a terminal initialization failure.

**ECMS-CN-079** — ECMS.Host MUST log structured initialization progress, including phase start, completion, elapsed duration, warnings, and errors.

**ECMS-CN-080** — Initial device-resolution logs SHOULD report consistent Online, Offline, and Pending counts for devices requiring resolution.

**ECMS-CN-081** — An unrecoverable initialization failure MUST be logged, prevent operational API availability, perform controlled cleanup, and terminate the process with a nonzero exit code.

**ECMS-CN-082** — `/health/live` MUST return `200 OK` with minimal status information while the process is alive and responsive, including during `Initializing` and `Failed` states before termination.

**ECMS-CN-083** — `/health/ready` MUST return `503 Service Unavailable` with status `Initializing` or `Failed`, and `200 OK` with status `Ready` when ECMS is ready.

**ECMS-CN-084** — Health endpoints MUST NOT expose internal component details, infrastructure information, device information, exceptions, certificate details, or sensitive diagnostics.

**ECMS-CN-085** — ECMS.Host MUST support a configurable initialization progress-warning threshold, including a `progressWarningAfterSeconds` setting under Host initialization configuration.

**ECMS-CN-086** — Lack-of-progress warnings MUST be rate-limited using the configured progress-warning threshold, and the warning timer MUST reset after meaningful progress.

**ECMS-CN-087** — Exceeding the lack-of-progress warning threshold MUST NOT by itself fail initialization or terminate the process.

## 6. Reliability and state consistency

**ECMS-CN-026** — ECMS SHOULD operate continuously and autonomously 24 hours per day, 7 days per week, without requiring periodic restarts.

**ECMS-CN-027** — Planned maintenance MAY stop or restart ECMS.

**ECMS-CN-028** — Startup recovery MUST restore persistent definitions, preserve device operational modes, reset connectivity to `Unknown`, reset polling failure counters, initialize measurements to `null`, resolve initial connectivity, and initialize alarm evaluation.

**ECMS-CN-029** — Accepted device state and dependent alarm results MUST be persisted consistently.

**ECMS-CN-030** — ECMS MUST NOT expose partially applied operational-state updates to external consumers.

**ECMS-CN-031** — A persistence operation that cannot be safely completed MUST be reported as a failure. ECMS MUST NOT silently treat an unpersisted state change as successfully accepted.

**ECMS-CN-032** — ECMS V1 MAY become unavailable when its database is unavailable. Continuous supervision and API availability during database failures are not required.

**ECMS-CN-033** — ECMS V1 MUST NOT implement a secondary in-memory database, durable command journal, command replay, operational-update buffering for database outages, state reconciliation after database recovery, or a special degraded database-failure mode.

No quantitative availability target is currently approved. A target MAY be established after operational testing.

## 7. Storage and logging

**ECMS-CN-034** — Application logging MUST support automatic rotation, configurable retention, deletion of expired archives, individual-file size limits, and total retained-storage limits.

**ECMS-CN-035** — Audit logging MUST have an explicit retention and storage-management policy.

**ECMS-CN-036** — Audit records MUST NOT be silently discarded solely to recover storage without an explicitly defined policy.

**ECMS-CN-037** — ECMS SHOULD avoid unnecessary database writes when accepted operational data has not changed.

**ECMS-CN-038** — Storage exhaustion MUST be treated as an exceptional failure condition and reported through available diagnostic mechanisms.

Storage and database failures MAY make ECMS unavailable in V1. Failed persistence MUST NOT be reported as successful.

## 8. Network and local infrastructure dependencies

**ECMS-CN-039** — Production ECMS deployments MUST NOT require Internet connectivity for core supervision, alarm evaluation, persistence, authentication, or certificate operation.

**ECMS-CN-040** — ECMS SHOULD support time synchronization through a local or otherwise configured NTP service.

**ECMS-CN-041** — Temporary NTP unavailability MUST NOT automatically stop device supervision.

**ECMS-CN-042** — ECMS MUST NOT require DNS for core supervision when devices are configured with IP addresses.

**ECMS-CN-043** — Hostname-based device configuration MAY require DNS availability.

**ECMS-CN-044** — ECMS MUST NOT require an external identity provider for core operation.

## 9. Transport security

**ECMS-CN-045** — All externally accessible operational HTTP API communication MUST use HTTPS.

**ECMS-CN-046** — Plain HTTP MUST NOT be supported for operational API communication in production.

**ECMS-CN-047** — ECMS MUST assume that external interfaces may be reachable from untrusted networks.

### 9.1. Self-signed certificate mode

Self-signed mode MUST be the default certificate-management mode.

**ECMS-CN-048** — During first initialization, ECMS MUST generate a unique self-signed HTTPS server certificate and private key for each instance.

**ECMS-CN-049** — The default self-signed certificate MUST have a one-year validity period.

**ECMS-CN-050** — Self-signed mode MUST NOT create a local Certificate Authority.

**ECMS-CN-051** — Self-signed operation MUST NOT require Internet connectivity.

**ECMS-CN-052** — Self-signed certificates MUST contain configured DNS names and IP addresses in their Subject Alternative Name extension.

**ECMS-CN-053** — Authorized maintenance operations MUST support replacement or regeneration of self-signed certificates.

Automatic certificate renewal is not required for version 1.

### 9.2. Customer-provided certificate mode

**ECMS-CN-054** — ECMS MUST support customer-provided server certificates, private keys, and required certificate-chain information.

**ECMS-CN-055** — Customers are responsible for renewal and replacement of customer-provided certificates.

**ECMS-CN-056** — ECMS MUST support secure configuration and replacement of customer-provided certificates.

### 9.3. Certificate failure

**ECMS-CN-057** — If the configured server certificate or private key is unavailable or unusable, external HTTPS communication MUST become unavailable.

**ECMS-CN-058** — ECMS MUST never fall back to unsecured HTTP.

**ECMS-CN-059** — Certificate failures MUST be reported through available local diagnostic mechanisms.

**ECMS-CN-060** — Certificate recovery or replacement MUST require an authorized administrative operation.

Internal supervision MAY continue when its dependencies allow it, but the resulting degraded behavior is an architecture topic.

**ECMS-CN-088** — In self-signed mode, absence of a certificate MUST trigger automatic generation rather than immediate initialization failure.

**ECMS-CN-089** — In customer-provided certificate mode, a missing, invalid, or unusable certificate MUST fail HTTPS initialization, and ECMS MUST NOT fall back to self-signed mode.

**ECMS-CN-090** — If the HTTPS listener cannot be initialized after applying the configured certificate policy, ECMS MUST enter `Failed`, log the failure, perform controlled cleanup, and terminate with a nonzero exit code.

**ECMS-CN-091** — ECMS MUST NOT fall back to unencrypted HTTP when HTTPS initialization fails.

## 10. Authentication and authorization

**ECMS-CN-061** — Every operational API request MUST require authentication and authorization.

**ECMS-CN-062** — Anonymous operational API access MUST NOT be supported.

**ECMS-CN-063** — ECMS MUST provide built-in authentication that does not depend on an external identity provider.

**ECMS-CN-064** — ECMS MUST support human user accounts and service accounts.

**ECMS-CN-065** — ECMS-to-ECMS communication MUST support authenticated service identities, permission-based authorization, and TLS certificate validation.

**ECMS-CN-066** — Authorization MUST use permissions grouped into roles. Individual authorization decisions MUST NOT depend on hardcoded role names.

The initial permission model includes separate permissions for monitoring, alarm management, device management, device control, application administration, and user/permission administration.

## 11. Secret protection and audit

**ECMS-CN-067** — User passwords MUST be stored using established adaptive password-hashing algorithms.

**ECMS-CN-068** — Recoverable credentials, including supervised-device credentials, MUST be encrypted at rest.

**ECMS-CN-069** — TLS private keys and encryption keys MUST be stored outside the application database in protected Linux filesystem locations.

**ECMS-CN-070** — `./config.json` MUST NOT contain plaintext passwords, private keys, or API credentials.

**ECMS-CN-071** — Sensitive credentials MUST NOT be written to application logs or audit logs.

**ECMS-CN-072** — Audit records MUST identify the authenticated human user or service account, source IP address, timestamp, requested operation, target resource, and outcome where applicable.

**ECMS-CN-073** — Audit records MUST be protected against unauthorized modification.

## 12. Explicit architecture topics

The following decisions remain open and MUST be addressed in later architecture or security specifications:

1. Exact minimum RAM, storage, and CPU requirements.
2. Maximum validated device and property capacity.
3. Maximum concurrent polling operations and scheduling strategy.
4. Performance behavior under high latency and slow devices.
5. Quantitative CPU, memory, storage, and long-duration stability budgets.
6. Detailed startup concurrency and readiness behavior.
7. Database choice and transaction boundaries during normal operation.
8. Log and audit retention periods and low-storage handling.
9. Initial administrator provisioning.
10. Local authentication implementation.
11. Session/token expiration, revocation, and service-account rotation.
12. Secret encryption and Linux key-storage mechanisms.
13. Secure backup and restoration of databases, secrets, certificates, and keys.
14. Self-signed certificate trust bootstrap and certificate replacement workflow.
15. Certificate behavior when configured hostnames or IP addresses change.
16. ECMS-to-ECMS trust establishment and certificate replacement impact.
17. Audit-log integrity and retention mechanisms.
18. Exact unauthenticated readiness information.
