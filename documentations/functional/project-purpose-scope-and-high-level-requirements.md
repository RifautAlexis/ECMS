# ECMS — Project Purpose, Scope, and High-Level Requirements

## 1. Document status

This document records the current agreed product baseline for ECMS. It defines purpose, scope, actors, terminology, and high-level functional requirements. It does not define detailed API contracts, component architecture, persistence schemas, or implementation technologies.

## 2. Purpose

ECMS is a backend supervision and control layer for heterogeneous equipment.

ECMS shall provide a common operational layer that:

- Communicates with supervised equipment through device-specific protocols.
- Normalizes accepted device information into consistent operational representations.
- Maintains the current operational state of supervised devices.
- Determines device connectivity and operational mode.
- Evaluates configured alarms.
- Exposes device information, alarm results, and supported control operations through external communication interfaces.

ECMS is intended to reduce the need for external systems to implement equipment-specific integrations and data interpretation.

## 3. Scope

### 3.1. In scope

The initial ECMS release shall include:

- Registration and management of supervised devices.
- Periodic polling of supervised devices.
- Support for heterogeneous device kinds and device-facing protocols through extensible adapters.
- Current operational data storage without measurement history.
- Device connectivity states: `Unknown`, `Online`, and `Offline`.
- Device operational modes: `Normal` and `Maintenance`.
- Initialization-specific and normal-operation polling policies.
- Exponential polling backoff for offline devices during normal operation.
- Analog, discrete, and composite alarms.
- Three-valued composite expression evaluation.
- Alarm dependency validation and circular-dependency prevention.
- Runtime registration and modification of devices and alarms.
- Persistent device and alarm definitions.
- Application-level configuration stored in `./config.json`.
- Database-managed device and alarm configuration.
- External communication through an HTTPS API.
- An architectural extension point for future external protocols, including SNMP.
- Operation on embedded computing platforms and on-premise servers running Linux.

### 3.2. Out of scope for the initial release

The following capabilities are not required initially:

- Built-in user interface.
- Historical measurement storage.
- Historical alarm states, transitions, or events.
- Device-generated alarm normalization and management.
- Push-based device data acquisition.
- Functional SNMP support.
- Cross-instance composite alarm references.
- Multi-tenancy.
- Configuration import and export.
- Separate master and subordinate ECMS software implementations.

The exclusion of a capability from the initial release does not prevent a future extension from being designed into the architecture.

## 4. Actors and external systems

### 4.1. Human users

Human users interact with ECMS through external applications rather than a built-in ECMS user interface.

Relevant user roles include:

- **Field RF technician:** Inspects equipment, diagnoses faults, and performs maintenance.
- **Control room operator:** Supervises equipment status, measurements, and alarms.
- **Maintainer:** Troubleshoots equipment and restores normal operation.

Authorization and authentication details are outside the scope of this document and shall be specified separately.

### 4.2. Automated consumers

Automated consumers include:

- SCADA systems.
- Monitoring platforms.
- Other third-party applications.
- Other ECMS instances when distributed supervision is used.

Automated consumers shall interact with ECMS through supported external communication interfaces.

## 5. System boundary and deployment model

### 5.1. ECMS instance

An ECMS instance shall be capable of operating with no supervised devices or with one or more supervised devices accessible through a network.

Supervised devices are not required to be physically connected to the ECMS host or located at the same physical site.

### 5.2. Distributed supervision

An ECMS instance may supervise another ECMS instance through exposed communication interfaces.

Each ECMS instance shall remain autonomous and shall be responsible for the devices it directly supervises. Detailed aggregation, identity, hierarchy, and remote-configuration behavior shall be specified separately.

### 5.3. Deployment environments

ECMS shall be designed to operate on:

- Embedded computing platforms, including single-board computers and compact industrial PCs.
- On-premise servers.
- Supported Linux ARM64 and Linux x86-64 environments.

## 6. Core terminology

### 6.1. Supervised device

A supervised device is equipment for which ECMS maintains a definition, communicates through a configured device-facing protocol, and maintains current operational information.

### 6.2. Device connectivity

Connectivity represents whether ECMS considers a device reachable through its configured communication protocol.

- `Unknown`: Current connectivity has not been established, or monitoring has been reset or suspended.
- `Online`: A successful polling operation has established reachability.
- `Offline`: The configured consecutive-failure threshold has been reached.

### 6.3. Device operational mode

Operational mode determines whether ECMS automatically polls a device.

- `Normal`: ECMS polls the device according to the applicable polling policy.
- `Maintenance`: ECMS suspends automatic polling and preserves the configured mode across restarts.

Connectivity and operational mode are independent concepts.

### 6.4. Current operational data

Current operational data is the latest accepted set of values for a supervised device. ECMS shall not retain historical measurements in the initial release.

### 6.5. Alarm

An alarm is a persisted definition and current evaluation associated with a device property or with other alarms.

Supported alarm types are:

- **Analog alarm:** Evaluates a numerical device property against configured severity conditions.
- **Discrete alarm:** Evaluates a Boolean device property against a configured active severity.
- **Composite alarm:** Evaluates an expression using outputs of other alarms and typed literals.

### 6.6. Alarm evaluation status

Every alarm shall expose one evaluation-status property:

- `Pending`: The alarm does not currently have a completed evaluation result.
- `Evaluated`: The alarm has been successfully evaluated.

Every alarm shall also expose a separate definition-validity property:

- `Valid`: The alarm definition is structurally valid.
- `Invalid`: The alarm definition contains structural errors that prevent normal evaluation.

An alarm with `EvaluationStatus = Evaluated` MUST have `DefinitionValidity = Valid`. An alarm MAY have `EvaluationStatus = Pending` with either `DefinitionValidity = Valid` or `DefinitionValidity = Invalid`.

A Pending alarm shall not expose a previous evaluated result as its current result. An evaluated alarm may have `Unknown` severity when required inputs are unavailable.

### 6.7. Alarm severity

Alarm severity values are:

- `Unknown`
- `Nominal`
- `Warning`
- `High`
- `Critical`

The ordered operational severity values are:

`Nominal < Warning < High < Critical`

`Unknown` is not part of this ordering.

## 7. High-level requirements

### 7.1. Device supervision

**ECMS-HR-001** — ECMS MUST support zero, one, or multiple registered supervised devices.

**ECMS-HR-002** — ECMS MUST collect device data initially through periodic polling.

**ECMS-HR-003** — ECMS MUST isolate failures of one supervised device so they do not unnecessarily interrupt supervision of other devices.

**ECMS-HR-004** — ECMS MUST accept valid properties independently within a successful polling response.

**ECMS-HR-005** — Missing or invalid properties in a successful response MUST be represented as `null`.

**ECMS-HR-006** — A complete polling failure MUST preserve previously accepted values until the applicable offline policy invalidates them.

**ECMS-HR-007** — When a device reaches `Offline`, its current measurement properties MUST be invalidated and affected alarms MUST be reevaluated.

**ECMS-HR-008** — A successful poll MUST set connectivity to `Online`, reset the failure counter and update accepted current data.

### 7.2. Polling lifecycle

**ECMS-HR-009** — ECMS MUST use a separate initialization polling policy during application startup.

**ECMS-HR-010** — ECMS MUST use a normal polling policy during normal operation and for devices registered after startup initialization.

**ECMS-HR-011** — Initialization polling MUST resolve each Normal-mode registered device to `Online` or `Offline`; Maintenance-mode devices MUST be exempt from polling and MUST NOT block initialization.

**ECMS-HR-012** — ECMS MUST apply exponential backoff only to devices classified as `Offline` during normal operation.

**ECMS-HR-013** — The transition from initialization polling to normal polling MUST NOT itself invalidate measurements or trigger a global alarm reevaluation.

### 7.3. Maintenance

**ECMS-HR-014** — Authorized consumers MUST be able to change a device between `Normal` and `Maintenance`.

**ECMS-HR-015** — Entering Maintenance MUST stop automatic polling, set connectivity to `Unknown`, invalidate current measurements, and reevaluate affected alarms.

**ECMS-HR-016** — Leaving Maintenance MUST resume normal polling without assuming that the device is reachable.

### 7.4. Alarm evaluation

**ECMS-HR-017** — ECMS MUST support analog, discrete, and composite alarms.

**ECMS-HR-018** — ECMS MUST persist alarm definitions, configuration, dependencies, and current evaluated results.

**ECMS-HR-019** — ECMS MUST support three-valued composite expression results: `true`, `false`, and `null`.

**ECMS-HR-020** — Composite alarm dependencies MUST be validated and circular dependencies MUST be rejected.

**ECMS-HR-021** — Affected alarms MUST be reevaluated when accepted device data, device operational state, or alarm configuration changes.

**ECMS-HR-022** — Dependent composite alarms MUST be evaluated in dependency order.

**ECMS-HR-023** — A Pending alarm MUST NOT remain Pending solely because required input values are unavailable when the evaluation can complete with `Unknown` severity or a null composite result.

**ECMS-HR-024** — Disabled alarms MUST not generate active alarm conditions and MUST retain their definitions and configuration.

### 7.5. Startup and readiness

**ECMS-HR-025** — On startup, ECMS MUST restore persistent definitions, initialize connectivity to `Unknown`, clear current measurements, reset failure counters, and invalidate persisted alarm results before exposing current operational information.

**ECMS-HR-026** — ECMS MUST complete initial connectivity resolution before the first global composite alarm evaluation.

**ECMS-HR-027** — ECMS MUST expose alarm evaluation status independently from alarm severity.

**ECMS-HR-028** — The application MUST NOT expose partially initialized operational state as current state.

### 7.6. Configuration and persistence

**ECMS-HR-029** — Application-level startup configuration MUST be loaded and validated from `./config.json`.

**ECMS-HR-030** — API operations MUST NOT modify `./config.json`.

**ECMS-HR-031** — Device definitions, operational modes, and alarm definitions MUST be persisted in the database.

**ECMS-HR-032** — Runtime state updates and affected alarm results MUST be persisted consistently so external consumers cannot observe partially applied updates.

### 7.7. External communication

**ECMS-HR-033** — ECMS MUST expose an HTTPS API for supported external consumers. Plain HTTP MUST NOT be used for operational API communication.

**ECMS-HR-034** — External communication protocols MUST be independently configurable and managed so failure of one adapter does not unnecessarily interrupt other adapters.

**ECMS-HR-035** — ECMS MUST provide an architectural extension point for future external protocols without requiring a fundamental redesign.

**ECMS-HR-036** — ECMS MUST NOT impose a fixed global deadline on application initialization or initial device connectivity resolution.

**ECMS-HR-037** — ECMS MUST expose unauthenticated HTTPS `GET /health/live` and `GET /health/ready` endpoints with minimal information only.

**ECMS-HR-038** — ECMS MUST distinguish at least the application states `Initializing`, `Ready`, and `Failed`.

**ECMS-HR-039** — Operational API endpoints, including mutating endpoints, MUST return HTTP `503 Service Unavailable` until ECMS reaches `Ready`.

**ECMS-HR-040** — An unrecoverable initialization failure MUST prevent operational readiness, be recorded in local diagnostics, perform controlled cleanup, and terminate the process with a nonzero exit code.

**ECMS-HR-041** — `GET /health/live` MUST return `200 OK` while the process is alive and responsive, including during `Initializing` and `Failed` states before termination.

**ECMS-HR-042** — `GET /health/ready` MUST return `503 Service Unavailable` with status `Initializing` or `Failed`, and `200 OK` with status `Ready`.

**ECMS-HR-043** — Health endpoints MUST expose only a minimal status field and MUST NOT expose sensitive or implementation-specific diagnostics.

## 8. Deferred specification areas

The following shall be specified in later focused documents:

- HTTP API resources, operations, and representations.
- Authentication, authorization, and audit requirements.
- Device-facing protocol adapters and device-kind contracts.
- Detailed alarm threshold validation and expression syntax.
- Polling scheduler concurrency, cancellation, and resource limits.
- Persistence transactions and concurrency controls.
- Distributed ECMS supervision and remote-instance behavior.
- Non-functional requirements for performance, reliability, security, and operations.
