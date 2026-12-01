# ECMS — High-Level Architecture Specification

## 1. Document status

This document defines the V1 high-level architecture for ECMS. It describes component responsibilities, dependency direction, lifecycle, communication flows, state ownership, and major failure-handling contracts. It does not define concrete framework, API-schema, or protocol-adapter implementations.

## 2. Architectural style

ECMS V1 MUST use a modular monolithic architecture.

- ECMS MUST run as one application process.
- Primary components MUST execute within that process.
- ECMS MUST be deployable as one software unit on supported Linux ARM64 and Linux x86-64 platforms.
- Inter-process communication and separately deployed services MUST NOT be required for normal V1 operation.
- Components MUST communicate through explicit interfaces and contracts.
- The architecture MAY support later extraction of components, but MUST NOT introduce distribution infrastructure solely for that possibility.

## 3. Components

### 3.1. ECMS.Host

ECMS.Host is the composition root and lifecycle coordinator. It owns:

- The process entry point.
- Loading and validating `./config.json`.
- Dependency composition and initialization.
- Startup and shutdown sequencing.
- Application readiness transitions.
- Component lifecycle supervision.
- Coordination of component failure and recovery.

ECMS.Host MUST NOT implement device polling, alarm evaluation, or other application business rules.

Configuration validation MUST complete before dependent components are initialized.

### 3.2. ECMS.Core

ECMS.Core owns authoritative business state and application rules, including:

- Current device state.
- Device connectivity and operational mode.
- Validation and acceptance of normalized collection results.
- Alarm definitions and current alarm results.
- Composite dependency validation and evaluation ordering.
- State transitions caused by configuration, maintenance, startup, and collection results.
- Coordination of state changes and associated alarm evaluation.

Core MUST be the only component that decides whether normalized collection information changes authoritative operational state.

Core MUST NOT depend on concrete protocol, communication, database, or filesystem implementations.

### 3.3. ECMS.Collection

ECMS.Collection owns device-facing communication and polling execution, including:

- Device protocol adapters.
- Initialization and normal polling policies.
- Per-device schedules.
- Polling timeouts.
- Consecutive polling failure counters.
- Offline retry and exponential backoff.
- Global and protocol-specific concurrency limits.
- Normalization and protocol-level validation of responses.

Collection MUST NOT directly modify authoritative device state, evaluate alarms, or access the database.

Collection MUST submit normalized results and connectivity transition requests to Core asynchronously.

### 3.4. ECMS.Communication

ECMS.Communication owns external communication, including:

- The HTTPS API.
- Authentication and authorization enforcement at communication boundaries.
- Request and response mapping.
- Health and readiness endpoints.
- Inbound external-protocol adapters introduced in future releases.

Communication MUST access application behavior through explicit Core or application-service interfaces. It MUST NOT directly access the database or bypass Core business rules.

### 3.5. ECMS.Infrastructure

ECMS.Infrastructure owns infrastructure-specific implementations, including:

- Database access.
- Filesystem operations.
- Certificate and cryptographic-key storage.
- Logging implementations.
- Linux service and operating-system integration.

Infrastructure implementations MUST be accessed through abstractions by domain and application logic.

### 3.6. ECMS.Contracts

ECMS.Contracts contains explicitly shared contracts required for component interaction, such as:

- Normalized collection-result contracts.
- Connectivity and lifecycle messages.
- Component lifecycle contracts.
- External-facing data contracts where sharing is appropriate.

Contracts MUST remain limited to stable interaction agreements and MUST NOT become a repository for unrestricted internal models.

## 4. Dependency direction

The intended dependency direction is:

```text
ECMS.Host
    └── composes and coordinates components

ECMS.Communication ──┐
ECMS.Collection ─────┼──> Core/application contracts
ECMS.Infrastructure ─┘

ECMS.Core
    └── owns business rules and authoritative state

ECMS.Contracts
    └── contains limited shared interaction contracts
```

Concrete infrastructure implementations MUST NOT become dependencies of Core business logic.

## 5. Startup lifecycle

### 5.1. Process initialization

1. Linux service management starts the ECMS process.
2. Application logging starts as early as possible and independently of the database.
3. Host loads and validates `./config.json`.
4. Invalid or inconsistent configuration prevents normal startup.

### 5.2. Infrastructure and communication initialization

5. Required filesystem, certificate, and cryptographic-key facilities are initialized.
6. The database is initialized and connectivity is verified.
7. Database initialization MAY use bounded retries. Exhausted retries cause process startup failure with a nonzero exit code.
8. Communication starts its HTTPS listener once certificate and transport requirements are available.
9. Health/readiness information becomes available, while operational endpoints remain unavailable until readiness.

The HTTPS listener and health endpoint MAY start before database and Core initialization complete.

### 5.3. Core and Collection initialization

10. Core restores persistent device and alarm definitions.
11. Core initializes runtime state:
    - Connectivity is set to `Unknown`.
    - Measurement values are set to `null`.
    - Alarm evaluation results are reset to `Pending`.
    - Definition validity is restored or recalculated.
12. Core prepares its serialized state-processing loop.
13. Collection initializes protocol adapters, schedulers, counters, and retry state.
14. Host confirms that Collection can receive device registrations.
15. Core provides Collection with eligible device definitions and operational modes.
16. Host authorizes Collection to begin initialization polling.

Core MUST be ready to process incoming information before Collection begins polling.

### 5.4. Initial device resolution

17. Collection polls Normal-mode devices using the initialization polling policy.
18. Maintenance-mode devices are not polled and do not block initialization.
19. Polling is concurrent subject to global and protocol-specific resource limits.
20. Collection publishes normalized results and connectivity requests asynchronously.
21. Core processes results through its serialized state-processing loop.
22. Analog and discrete alarms are evaluated progressively as their devices resolve.
23. Each eligible Normal-mode device resolves to `Online` or `Offline`.

### 5.5. Initial composite evaluation and readiness

24. After the global device-resolution barrier completes, Core evaluates valid composite alarms in dependency order.
25. Operational state and resulting alarm evaluations are persisted consistently.
26. Invalid definitions remain `Pending` with `DefinitionValidity = Invalid` and Unknown outputs.
27. Host marks ECMS fully ready only after required initial evaluations and persistence complete.
28. Operational HTTPS endpoints become available.
29. Collection transitions to normal polling policies without forcing an immediate retry storm.

ECMS has no fixed global initialization deadline. Initialization MAY continue as long as required by legitimate configured operations and device-resolution policies.

### 5.6. Health, readiness, and failure states

Communication MUST expose these unauthenticated HTTPS endpoints:

- `GET /health/live` — returns `200 OK` with minimal status while the process is alive and responsive.
- `GET /health/ready` — returns `503 Service Unavailable` with `Initializing` or `Failed`, and `200 OK` with `Ready`.

The application MUST distinguish at least:

- `Initializing`
- `Ready`
- `Failed`

Before `Ready`, operational API endpoints, including mutating endpoints, MUST return `503 Service Unavailable`.

The health endpoints MUST NOT expose detailed device information, initialization internals, credentials, certificate details, exceptions, or infrastructure diagnostics.

Host MUST log structured initialization progress. At minimum, logs SHOULD identify phase start, phase completion, elapsed duration, warnings, and errors for:

- Configuration and infrastructure initialization.
- Component initialization.
- Device registration.
- Initial device connectivity resolution.
- Initial alarm evaluation.
- Application readiness.

During initial device resolution, progress SHOULD include consistent counts for devices requiring resolution:

```text
Online + Offline + Pending = Total
```

Maintenance-mode devices are excluded from these counters.

Host SHOULD detect and report possible lack of progress, including the current phase, time in phase, last meaningful progress, and outstanding work where available. Legitimate waiting caused by configured polling policies MUST NOT automatically be treated as failure.

Host MUST support a configurable initialization progress-warning threshold under Host initialization configuration, such as:

```json
{
  "host": {
    "initialization": {
      "progressWarningAfterSeconds": 300
    }
  }
}
```

The threshold measures time since the last meaningful progress event. Warnings MUST be rate-limited using the same threshold, and the warning timer MUST reset when meaningful progress resumes. Exceeding the threshold MUST NOT by itself fail initialization or terminate the process.

If an operation exceeds its permitted timeout, an essential component fails irrecoverably, or an internal invariant is violated, Host MUST fail initialization explicitly. It MUST log the failure, prevent operational readiness, perform controlled cleanup, and terminate the process with a nonzero exit code.

If HTTPS cannot start after applying the configured certificate policy, Host MUST fail initialization. In self-signed mode, a missing certificate triggers automatic generation. In customer-provided mode, a missing or unusable certificate is terminal and MUST NOT cause fallback to self-signed mode. ECMS MUST never fall back to unencrypted HTTP.

## 6. Runtime collection flow

The normal collection flow is:

```text
Device protocol adapter
    → polling scheduler
    → normalized collection result
    → bounded Collection-to-Core channel
    → Core validation and state transition
    → affected alarm evaluation
    → atomic persistence
    → committed-state publication
```

Collection considers a polling attempt complete after the device-facing operation and normalization have completed. It MUST NOT wait for Core persistence or alarm evaluation.

## 7. Collection-to-Core communication

Collection-to-Core communication MUST be asynchronous and bounded.

The channel MUST support:

- Normalized measurement results.
- Polling success and failure outcomes.
- Connectivity transition requests.
- Collection-session or configuration-generation information needed to reject obsolete results.

### 7.1. Ordering and coalescing

- Connectivity and lifecycle transitions MUST be ordered and MUST NOT be silently discarded.
- Measurements MAY be coalesced per device to the newest pending value when safe.
- Coalescing MUST NOT erase a required connectivity, deletion, maintenance, or reconfiguration transition.
- Queue capacity exhaustion MUST apply backpressure to Collection rather than permit unbounded memory growth.

### 7.2. Obsolete results

Core MUST reject collection results associated with:

- Deleted devices.
- Superseded connection configurations.
- Suspended or invalidated polling sessions.
- Devices that entered Maintenance before the result was accepted.

Rejected results MUST NOT change measurements, connectivity, failure counters, alarms, or persistence.

## 8. Core state-processing flow

Core MUST process authoritative state changes through one serialized state-processing loop in V1.

For each accepted update, Core shall:

1. Receive the normalized result or state-transition request.
2. Validate that it is current and applicable.
3. Compare measurements with authoritative current state.
4. Prepare the proposed state transition.
5. Identify affected analog and discrete alarms.
6. Evaluate affected alarms and dependent composites in valid dependency order.
7. Persist changed measurements, connectivity, and alarm results atomically.
8. Publish the resulting state only after successful persistence.

Alarm calculations SHOULD occur before the database transaction where feasible. The processing loop MUST ensure that calculations remain associated with the state version being persisted.

Unchanged measurements MUST NOT cause unnecessary persistence or alarm evaluation unless another relevant state change requires processing.

## 9. Core-to-Collection lifecycle commands

Core MUST be able to request Collection to:

- Register supervision for a device.
- Suspend polling.
- Start or resume polling.
- Update communication or polling configuration.
- Stop and remove supervision.

Collection retains scheduler and adapter ownership. Core retains device definitions and operational-mode ownership.

Commands MUST carry sufficient identity or configuration-generation information to prevent outdated command results from affecting current supervision.

## 10. Alarm status and definition validity

Every alarm exposes two independent properties:

### 10.1. EvaluationStatus

- `Pending`: No completed current evaluation result exists.
- `Evaluated`: The alarm has been successfully evaluated.

### 10.2. DefinitionValidity

- `Valid`: The definition is structurally valid.
- `Invalid`: Structural errors prevent normal evaluation.

`EvaluationStatus = Evaluated` with `DefinitionValidity = Invalid` is forbidden.

An invalid composite alarm remains `Pending`, exposes `ConditionMet = null`, and exposes `EvaluatedSeverity = Unknown`.

Invalidity of a referenced composite alarm MUST NOT automatically make a dependent composite definition invalid. A structurally valid dependent composite evaluates using the referenced alarm's Unknown outputs and the established three-valued logic.

## 11. Persistence and database failure

During normal operation, Core maintains current state in memory and persists accepted state and alarm results atomically.

The V1 architecture assumes database availability. It MUST NOT implement a secondary state store, durable update journal, replay, outage buffering, or reconciliation mechanism.

If database persistence fails:

- The update MUST NOT be reported as committed.
- Uncommitted state MUST NOT replace committed authoritative state.
- The application MAY become unavailable.
- No special degraded-operation mode is required.

## 12. Readiness and external visibility

The architecture MUST distinguish:

- HTTPS transport availability.
- Application readiness.
- Individual alarm evaluation status.

Before application readiness:

- Minimal health/readiness reporting MAY remain accessible.
- Operational endpoints MUST return `503 Service Unavailable`.
- Mutating operations MUST NOT be accepted or queued.

External consumers MUST only observe committed operational state.

## 13. Component failure handling

- A failing device adapter MUST NOT unnecessarily stop unrelated device supervision.
- A failing external communication adapter MUST NOT automatically stop internal supervision.
- Component failures MUST be observable through application diagnostics.
- Host MUST coordinate component lifecycle and recovery where recovery is supported.
- Process-level isolation is not required in V1.

## 14. Open detailed-architecture topics

The following remain for detailed architecture specifications:

- Exact Collection-to-Core message schemas.
- Queue capacity and measurement-coalescing algorithm.
- Core-to-Collection command acknowledgements.
- Polling scheduler implementation and fairness rules.
- Global and protocol-specific concurrency limits.
- Cancellation and timeout mechanics.
- Database transaction boundaries and persistence implementation.
- HTTPS certificate trust and ECMS-to-ECMS authentication details.
- Component restart and shutdown mechanics.
- Resource-protection limits for composite alarm evaluation.

## 15. Collection-to-Core message contracts

Collection-to-Core communication uses one logical bounded asynchronous processing queue.

### 15.1. `MeasurementsUpdated`

Collection publishes `MeasurementsUpdated` after a successful poll when the device is already `Online`.

The message contains:

- Device identifier.
- Device configuration generation.
- Polling attempt identifier.
- Complete normalized measurement snapshot.

Pending measurement snapshots for the same device MAY be coalesced to the newest complete snapshot. Coalescing MUST NOT remove or reorder a required lifecycle or connectivity transition.

### 15.2. `DeviceRecovered`

Collection publishes `DeviceRecovered` when a successful poll causes a transition from `Unknown` or `Offline` to `Online`.

The message contains:

- Device identifier.
- Device configuration generation.
- Polling attempt identifier.
- Connectivity `Online`.
- Complete normalized measurement snapshot.

Core MUST process the connectivity transition and measurement snapshot as one atomic logical update. `DeviceRecovered` MUST NOT be coalesced with ordinary measurement messages.

### 15.3. `DeviceBecameOffline`

Collection publishes `DeviceBecameOffline` when its consecutive-failure policy reaches the offline threshold.

The message contains:

- Device identifier.
- Device configuration generation.
- Polling attempt identifier.
- Requested connectivity `Offline`.
- Relevant failure information where required for diagnostics.

Core processes the transition and invalidates the device measurements according to the authoritative state rules. The message MUST NOT be coalesced.

Individual polling failures that do not cause a connectivity transition remain within Collection and are exposed through logging and diagnostics.

## 16. Message ordering and obsolescence

Messages MUST contain sufficient identity information for Core to reject obsolete results. At minimum, this includes:

- Device identifier.
- Device configuration generation.
- Polling attempt identifier.

Core MUST reject results associated with deleted devices, obsolete configuration generations, suspended or invalidated polling sessions, or older information that would overwrite newer accepted state.

Messages originating from one polling attempt MUST preserve their causal relationship. No global ordering between unrelated devices is required, but chronological correctness MUST be preserved for each device.

## 17. Core-to-Collection lifecycle commands

Core controls Collection through explicit commands:

- `RegisterDevice`.
- `SuspendPolling`.
- `ResumePolling`.
- `UpdateDeviceConfiguration`.
- `RemoveDevice`.

Each command identifies the target device and relevant configuration generation. Collection acknowledges command application. An acknowledgement confirms that the scheduler or runtime registration has applied the command; it does not confirm completion of an already in-flight network operation.

Conflicting lifecycle commands for the same device MUST be ordered or rejected so that an older command cannot override a newer authoritative configuration.

## 18. Runtime lifecycle workflow

Runtime device and operational-mode changes use the following workflow:

1. An authorized request reaches Core.
2. Core validates the request.
3. Core persists the authoritative configuration and state changes.
4. Core sends the corresponding lifecycle command to Collection.
5. Collection applies the scheduler or adapter change.
6. Collection returns a lightweight acknowledgement.
7. Core reports success only after the command is acknowledged.

If persistence fails, Core MUST NOT send the command or report success. If Collection cannot apply a command after persistence succeeds, the discrepancy MUST be reported through diagnostics and the runtime configuration MUST remain reconstructible from persisted definitions and modes.

### 18.1. Maintenance transitions

For Normal-to-Maintenance:

- Core persists Maintenance mode.
- Core sets authoritative connectivity to `Unknown`.
- Core invalidates measurements and reevaluates affected alarms.
- Core sends `SuspendPolling`.
- Collection stops scheduling, invalidates obsolete in-flight results, and resets its failure/backoff state.

Collection MUST NOT publish a connectivity-transition message for this administrative change.

For Maintenance-to-Normal:

- Core persists Normal mode.
- Connectivity remains `Unknown` and measurements remain `null`.
- Core sends `ResumePolling`.
- Collection resets failure/backoff state and acknowledges that polling is enabled.
- A later successful or threshold-reaching poll produces the applicable connectivity message.

## 19. Startup use of lifecycle contracts

Startup reuses the lifecycle command contracts while remaining coordinated by Host:

1. Core restores definitions and initializes authoritative state.
2. Collection initializes adapters and scheduling infrastructure.
3. Host confirms that Collection accepts registrations.
4. Core sends `RegisterDevice` for each persisted device.
5. Collection registers devices without starting polling and acknowledges each registration.
6. Host coordinates activation of initialization polling after registrations complete.
7. Core sends `ResumePolling` for eligible Normal-mode devices.
8. Collection begins initialization polling.
9. Maintenance-mode devices remain registered with polling suspended.

Startup registration MUST NOT rewrite unchanged device definitions unnecessarily.

## 20. Persistence and API read architecture

ECMS.Core is the entry point for all application operations, including external API reads. ECMS.Communication MUST NOT access persistence implementations directly.

The API read flow is:

```text
ECMS.Communication
    → ECMS.Core query/application service
    → persistence abstraction
    → ECMS.Infrastructure database implementation
    → database
```

For information exposed through the API, the database is the authoritative source of committed persisted state. Core's in-memory state is primarily a processing state used to validate collection results, evaluate alarms, and prepare consistent updates.

When an API response combines measurements, connectivity, and alarm results, Core MUST ensure that all returned information represents a consistent committed database state.

Communication MUST NOT bypass Core business rules or query the database directly.

### 20.1. Operational state writes

For an accepted collection update, Core MUST:

1. Validate and prepare the proposed operational state.
2. Evaluate affected alarms using the proposed state.
3. Persist the changed measurements, connectivity, and alarm results in one consistent transaction where applicable.
4. Treat the committed database state as the state available to API reads.
5. Apply the same calculated and persisted values to its authoritative in-memory state only after the transaction commits successfully.

Uncommitted in-memory observations MUST NOT be exposed as committed API state.

### 20.2. Persistence abstraction

Core MUST depend on persistence abstractions rather than concrete database implementations. ECMS.Infrastructure MUST implement those abstractions.

The persistence architecture MUST support:

- Device and alarm definition queries.
- Consistent current-state queries.
- Atomic operational-state and alarm-result updates.
- Configuration and lifecycle transactions.
- Explicit persistence failure reporting.

PostgreSQL is the selected V1 database technology. Query strategy, transaction isolation, and persistence implementation details remain detailed architecture decisions.

## 21. Operational state transaction model

Core MUST maintain one authoritative in-memory operational state. It MUST NOT maintain separate permanent Working and Committed state stores.

Core MAY create temporary proposed-change objects while processing an update. These objects MUST NOT become an additional authoritative state representation.

The processing workflow is:

```text
Receive
    → validate and reject obsolete input
    → calculate proposed changes
    → evaluate affected alarms
    → persist state and alarm results atomically
    → apply calculated values to in-memory state
```

Alarm evaluation SHOULD occur before opening the database transaction when feasible. Only affected alarms and dependent composite alarms SHOULD be reevaluated.

If persistence fails:

- Core MAY retry according to a bounded retry policy.
- Core MUST leave authoritative in-memory state unchanged.
- Core MUST report the failure if retries are exhausted.
- The failed observation MUST NOT be reported as committed state.

Loss of an individual polling observation MAY be accepted because V1 retains current state rather than measurement history. Configuration and lifecycle operations MUST NOT be reported as successful unless their persistence and required application of the operation succeed.

## 22. API read consistency

Core MUST query the database for every operational API read. No in-memory API read cache is required in V1.

When an API response combines related operational information, Core MUST retrieve it from one consistent committed database snapshot. The detailed query and transaction-isolation mechanism is a persistence-design decision.

Communication MUST NOT access the database directly.

## 23. Database deployment and schema ownership

ECMS V1 MUST use one PostgreSQL database dedicated to each ECMS instance.

- PostgreSQL MUST run as a local service on the same Linux host as ECMS.
- PostgreSQL MUST operate without Internet connectivity or external database infrastructure.
- PostgreSQL MUST run independently of the ECMS application process.

Database installation, initialization, schema creation, and schema migration are deployment responsibilities:

- The ECMS Installer owns initial PostgreSQL and database deployment.
- The ECMS Updater owns database backup and schema migration during updates.
- The ECMS Application owns normal database connectivity, reads, writes, and schema-compatibility verification.

The ECMS Application MUST NOT create, modify, or migrate database schemas during normal startup or operation.

Database schemas MUST be versioned through explicit migration artifacts. EF Core migration bundles are a preferred candidate mechanism, but are not mandatory. Versioned SQL migration artifacts remain an acceptable alternative.

## 24. Database initialization and update behavior

The Installer MUST create the initial database schema using supplied migration artifacts without requiring manual SQL execution.

The Updater MUST:

1. Verify the installed and target versions.
2. Stop ECMS safely.
3. Create and verify a database backup before schema migration.
4. Apply compatible migrations.
5. Install the target application artifacts and dependencies.
6. Restart ECMS.
7. Verify application initialization and readiness.

If migration fails, the Updater MUST report failure and MUST prevent an incompatible application version from starting. Automatic rollback is not required in V1; a controlled restoration procedure MUST be documented.

During ordinary application startup, ECMS MUST only verify database availability and schema compatibility. Database schema migration is performed by the Installer or Updater and is not an ECMS application-startup activity.

ECMS MUST NOT impose a fixed maximum duration on application initialization or initial device connectivity resolution. The application MAY take as much time as required to complete its startup lifecycle under the configured retry, timeout, scheduling, and failure policies.
