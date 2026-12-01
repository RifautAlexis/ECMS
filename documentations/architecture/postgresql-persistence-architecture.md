# ECMS — PostgreSQL Persistence Architecture

## 1. Purpose and scope

This document defines the conceptual V1 PostgreSQL schema for one ECMS instance. It identifies the sixteen approved tables, their principal columns, relationships, deletion behavior, and important integrity constraints.

This document does not define SQL migrations, indexes, ORM mappings, or final implementation technology for the Installer and Updater.

## 2. Database deployment

Each ECMS instance has one dedicated PostgreSQL database running as an independent local Linux service on the same host as ECMS.

The ECMS Installer creates the initial schema. The ECMS Updater applies versioned schema migrations. The ECMS application only verifies database availability and schema compatibility; it does not create or modify schemas.

Internal primary keys use generated PostgreSQL `integer` identity values. `Devices.PublicId` and `Alarms.PublicId` are immutable public `uuid` values used by external APIs and composite-expression references.

## 3. Entity-relationship diagram

```mermaid
erDiagram
    Devices ||--|| DeviceCurrentStates : has
    Devices ||--o{ CommunicationProtocols : configures
    CommunicationProtocols ||--|| HttpProtocols : specializes
    Devices ||--o{ Alarms : owns
    Alarms ||--|| AnalogAlarms : specializes
    Alarms ||--|| DiscreteAlarms : specializes
    Alarms ||--|| CompositeAlarms : specializes
    Identities ||--|| Users : specializes
    Identities ||--|| ServiceAccounts : specializes
    Identities ||--o{ IdentityRoles : receives
    Roles ||--o{ IdentityRoles : assigned
    Roles ||--o{ RolePermissions : grants
    Permissions ||--o{ RolePermissions : contains
    Identities o|--o{ AuditRecords : performs

    Devices {
        integer Id PK
        uuid PublicId UK
        varchar DeviceKind
        varchar Name
        text Description
        varchar OperationalMode
        bigint ConfigurationVersion
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }

    DeviceCurrentStates {
        integer DeviceId PK, FK
        varchar Connectivity
        jsonb Measurements
        timestamptz UpdatedAt
    }

    CommunicationProtocols {
        integer Id PK
        integer DeviceId FK
        varchar ProtocolType
        boolean Enabled
    }

    HttpProtocols {
        integer CommunicationProtocolId PK, FK
        varchar Scheme
        varchar Host
        integer Port
        text BasePath
    }

    Alarms {
        integer Id PK
        uuid PublicId UK
        integer DeviceId FK
        boolean Enabled
        varchar EvaluationStatus
        varchar DefinitionValidity
        varchar EvaluatedSeverity
        text ValidationError
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }

    AnalogAlarms {
        integer AlarmId PK, FK
        text PropertyPath
        double UnderlyingValue
        varchar WarningOperator
        double WarningThreshold
        varchar HighOperator
        double HighThreshold
        varchar CriticalOperator
        double CriticalThreshold
    }

    DiscreteAlarms {
        integer AlarmId PK, FK
        text PropertyPath
        boolean UnderlyingValue
        varchar ActiveSeverity
    }

    CompositeAlarms {
        integer AlarmId PK, FK
        jsonb ExpressionAst
        varchar ActiveSeverity
        boolean ConditionMet
    }

    Identities {
        integer Id PK
        varchar IdentityType
        varchar Name UK
        boolean Enabled
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }

    Users {
        integer IdentityId PK, FK
        varchar DisplayName
        text PasswordHash
    }

    ServiceAccounts {
        integer IdentityId PK, FK
        text Description
        varchar CredentialType
        text CredentialVerifier
    }

    Roles {
        integer Id PK
        varchar Name UK
        text Description
        boolean Enabled
    }

    Permissions {
        integer Id PK
        varchar Name UK
        text Description
    }

    IdentityRoles {
        integer IdentityId PK, FK
        integer RoleId PK, FK
    }

    RolePermissions {
        integer RoleId PK, FK
        integer PermissionId PK, FK
    }

    AuditRecords {
        integer Id PK
        timestamptz OccurredAt
        integer IdentityId FK
        varchar ActorName
        varchar ActorType
        inet SourceAddress
        varchar Operation
        varchar TargetType
        text TargetId
        varchar Outcome
        jsonb AuthorizationSnapshot
        jsonb Details
    }
```

Composite alarm references are intentionally not shown as foreign-key relationships. They are stored inside `CompositeAlarms.ExpressionAst` using stable alarm public UUIDs. Core reconstructs and validates the dependency graph in memory.

### 3.1. Operational and alarm relationships

```mermaid
erDiagram
    Devices ||--|| DeviceCurrentStates : has
    Devices ||--o{ CommunicationProtocols : configures
    CommunicationProtocols ||--|| HttpProtocols : specializes
    Devices ||--o{ Alarms : owns
    Alarms ||--|| AnalogAlarms : specializes
    Alarms ||--|| DiscreteAlarms : specializes
    Alarms ||--|| CompositeAlarms : specializes

    CompositeAlarms {
        integer AlarmId PK, FK
        jsonb ExpressionAst
        varchar ActiveSeverity
        boolean ConditionMet
    }
```

Composite-to-composite and composite-to-device-alarm references are contained in `ExpressionAst`, not represented by relational dependency rows.

### 3.2. Identity and audit relationships

```mermaid
erDiagram
    Identities ||--|| Users : specializes
    Identities ||--|| ServiceAccounts : specializes
    Identities ||--o{ IdentityRoles : receives
    Roles ||--o{ IdentityRoles : assigned
    Roles ||--o{ RolePermissions : grants
    Permissions ||--o{ RolePermissions : contains
    Identities o|--o{ AuditRecords : performs
```

## 4. Device tables

### 4.1. `Devices`

Stores explicit supervised-device definitions.

| Column | Type | Constraints |
|---|---|---|
| `Id` | `integer` | Primary key, generated identity |
| `PublicId` | `uuid` | Required, unique, immutable |
| `DeviceKind` | `varchar(80)` | Required |
| `Name` | `varchar(150)` | Required |
| `Description` | `text` | Nullable |
| `OperationalMode` | `varchar(20)` | Required; `Normal` or `Maintenance` |
| `ConfigurationVersion` | `bigint` | Required; starts at `1` |
| `CreatedAt` | `timestamptz` | Required |
| `UpdatedAt` | `timestamptz` | Required |

`ConfigurationVersion` is owned and incremented by Core when a device configuration change invalidates in-flight polling results. Collection receives this value but does not modify it in PostgreSQL.

### 4.2. `DeviceCurrentStates`

Stores exactly one current operational state per device.

| Column | Type | Constraints |
|---|---|---|
| `DeviceId` | `integer` | Primary key and foreign key to `Devices.Id` |
| `Connectivity` | `varchar(20)` | Required; `Unknown`, `Online`, or `Offline` |
| `Measurements` | `jsonb` | Required; complete current snapshot |
| `UpdatedAt` | `timestamptz` | Required |

`UpdatedAt` identifies the last committed current-state modification. It does not represent the latest polling attempt.

No measurement history, polling counters, schedules, backoff values, or polling attempts are persisted.

### 4.3. Communication protocol tables

`CommunicationProtocols` stores one enabled/disabled configuration record per device and protocol type.

| Column | Type | Constraints |
|---|---|---|
| `Id` | `integer` | Primary key, generated identity |
| `DeviceId` | `integer` | Required foreign key to `Devices.Id` |
| `ProtocolType` | `varchar(40)` | Required application-defined identifier |
| `Enabled` | `boolean` | Required, default `true` |

`UNIQUE(DeviceId, ProtocolType)` is required.

`HttpProtocols` stores the HTTP-specific configuration:

| Column | Type | Constraints |
|---|---|---|
| `CommunicationProtocolId` | `integer` | Primary key and foreign key to `CommunicationProtocols.Id` |
| `Scheme` | `varchar(5)` | Required |
| `Host` | `varchar(253)` | Required |
| `Port` | `integer` | Required |
| `BasePath` | `text` | Required |

Each communication-protocol record must have exactly one matching specialized record. The enforcement mechanism for this subtype rule remains open.

Protocol-specific credentials are excluded until the corresponding adapter contract is defined. A generic credentials table must not be introduced.

## 5. Alarm tables

### 5.1. `Alarms`

Stores common alarm identity, configuration, and current evaluated severity.

| Column | Type | Constraints |
|---|---|---|
| `Id` | `integer` | Primary key, generated identity |
| `PublicId` | `uuid` | Required, unique, immutable |
| `DeviceId` | `integer` | Nullable foreign key to `Devices.Id` |
| `Enabled` | `boolean` | Required |
| `EvaluationStatus` | `varchar(20)` | Required; `Pending` or `Evaluated` |
| `DefinitionValidity` | `varchar(20)` | Required; `Valid` or `Invalid` |
| `EvaluatedSeverity` | `varchar(20)` | Required; `Unknown`, `Nominal`, `Warning`, `High`, or `Critical` |
| `ValidationError` | `text` | Nullable |
| `CreatedAt` | `timestamptz` | Required |
| `UpdatedAt` | `timestamptz` | Required |

`AlarmType` is intentionally absent. The specialized table determines the alarm type.

### 5.2. `AnalogAlarms`

| Column | Type | Constraints |
|---|---|---|
| `AlarmId` | `integer` | Primary key and foreign key to `Alarms.Id` |
| `PropertyPath` | `text` | Required |
| `UnderlyingValue` | `double precision` | Nullable |
| `WarningOperator` | `varchar(4)` | Nullable |
| `WarningThreshold` | `double precision` | Nullable |
| `HighOperator` | `varchar(4)` | Nullable |
| `HighThreshold` | `double precision` | Nullable |
| `CriticalOperator` | `varchar(4)` | Nullable |
| `CriticalThreshold` | `double precision` | Nullable |

The alarm's `DeviceId` is stored in `Alarms` and must be non-null for this subtype.

### 5.3. `DiscreteAlarms`

| Column | Type | Constraints |
|---|---|---|
| `AlarmId` | `integer` | Primary key and foreign key to `Alarms.Id` |
| `PropertyPath` | `text` | Required |
| `UnderlyingValue` | `boolean` | Nullable |
| `ActiveSeverity` | `varchar(20)` | Required; `Warning`, `High`, or `Critical` |

For enabled alarms, a null underlying value produces `Unknown`. Disabled alarms expose null as their alarm input and `Nominal` as their evaluated severity.

### 5.4. `CompositeAlarms`

| Column | Type | Constraints |
|---|---|---|
| `AlarmId` | `integer` | Primary key and foreign key to `Alarms.Id` |
| `ExpressionAst` | `jsonb` | Required |
| `ActiveSeverity` | `varchar(20)` | Required; `Warning`, `High`, or `Critical` |
| `ConditionMet` | `boolean` | Nullable |

Composite alarms must have `Alarms.DeviceId = NULL`. Their AST references stable alarm public UUIDs.

## 6. Alarm subtype and integrity rules

The schema must enforce or validate the following:

- Every alarm has exactly one specialized record.
- Analog and discrete alarms have a non-null device reference.
- Composite alarms have a null device reference.
- `EvaluationStatus = Evaluated` requires `DefinitionValidity = Valid`.
- Threshold operators and thresholds are present or absent consistently.
- Specialized severity values use the approved severity set.

Ordinary foreign keys do not enforce all of these rules. The final mechanism may combine PostgreSQL constraints, deferred constraint triggers, and Core validation. This mechanism remains unresolved and must be selected before SQL migration design.

## 7. Identity and authorization tables

### 7.1. `Identities`

| Column | Type | Constraints |
|---|---|---|
| `Id` | `integer` | Primary key, generated identity |
| `IdentityType` | `varchar(20)` | Required; `User` or `ServiceAccount` |
| `Name` | `varchar(150)` | Required, unique |
| `Enabled` | `boolean` | Required |
| `CreatedAt` | `timestamptz` | Required |
| `UpdatedAt` | `timestamptz` | Required |

Every identity must have exactly one specialized record.

### 7.2. `Users`

| Column | Type | Constraints |
|---|---|---|
| `IdentityId` | `integer` | Primary key and foreign key to `Identities.Id` |
| `DisplayName` | `varchar(150)` | Required |
| `PasswordHash` | `text` | Required |

### 7.3. `ServiceAccounts`

| Column | Type | Constraints |
|---|---|---|
| `IdentityId` | `integer` | Primary key and foreign key to `Identities.Id` |
| `Description` | `text` | Nullable |
| `CredentialType` | `varchar(40)` | Required |
| `CredentialVerifier` | `text` | Required |

The exact service-account authentication mechanism remains a security-architecture decision.

### 7.4. `Roles`

| Column | Type | Constraints |
|---|---|---|
| `Id` | `integer` | Primary key, generated identity |
| `Name` | `varchar(100)` | Required, unique |
| `Description` | `text` | Nullable |
| `Enabled` | `boolean` | Required |

### 7.5. `Permissions`

| Column | Type | Constraints |
|---|---|---|
| `Id` | `integer` | Primary key, generated identity |
| `Name` | `varchar(150)` | Required, unique |
| `Description` | `text` | Nullable |

### 7.6. `IdentityRoles`

| Column | Type | Constraints |
|---|---|---|
| `IdentityId` | `integer` | Composite primary key and foreign key to `Identities.Id` |
| `RoleId` | `integer` | Composite primary key and foreign key to `Roles.Id` |

### 7.7. `RolePermissions`

| Column | Type | Constraints |
|---|---|---|
| `RoleId` | `integer` | Composite primary key and foreign key to `Roles.Id` |
| `PermissionId` | `integer` | Composite primary key and foreign key to `Permissions.Id` |

## 8. `AuditRecords`

Stores security and operational audit records separately from application diagnostic logs.

| Column | Type | Constraints |
|---|---|---|
| `Id` | `integer` | Primary key, generated identity |
| `OccurredAt` | `timestamptz` | Required |
| `IdentityId` | `integer` | Nullable foreign key to `Identities.Id` |
| `ActorName` | `varchar(150)` | Nullable |
| `ActorType` | `varchar(30)` | Required |
| `SourceAddress` | `inet` | Nullable |
| `Operation` | `varchar(150)` | Required |
| `TargetType` | `varchar(80)` | Required |
| `TargetId` | `text` | Nullable |
| `Outcome` | `varchar(30)` | Required |
| `AuthorizationSnapshot` | `jsonb` | Nullable |
| `Details` | `jsonb` | Nullable |

`AuthorizationSnapshot` preserves the roles and effective permissions applicable when the action occurred.

Audit records are append-oriented. Passwords, API keys, and decrypted device credentials must never be stored in audit data.

If an identity is deleted, its audit records must remain interpretable. The final deletion behavior should preserve the actor snapshot and may set `IdentityId` to null.

## 9. Deletion behavior

### 9.1. Device deletion

Device deletion is a Core-controlled transaction:

1. Delete `DeviceCurrentStates`.
2. Delete `CommunicationProtocols` and their specialized records.
3. Delete associated analog and discrete alarms and their specialized records.
4. Preserve composite alarms.
5. Identify composite AST references to deleted alarms.
6. Set affected composite definitions to `DefinitionValidity = Invalid`, `EvaluationStatus = Pending`, `ConditionMet = null`, and `EvaluatedSeverity = Unknown`.
7. Reevaluate structurally valid dependent composites using the established rules.

Database cascading must not delete composite alarms.

### 9.2. Alarm deletion

Deleting an analog or discrete alarm preserves composite alarms that reference its public UUID. Those composites become invalid and repairable.

Deleting a composite alarm preserves other composite alarm records. Their AST references become unresolved and are handled through the same invalid-definition rules.

### 9.3. Identity and authorization deletion

Deleting an identity should remove its role assignments but preserve audit interpretation through stored actor and authorization snapshots.

Deleting a role removes role assignments but does not rewrite historical audit records.

## 10. Transaction boundaries

Core uses the following operational workflow:

```text
Receive → Calculate changes → Evaluate alarms → Persist → Apply changes to memory
```

Measurements, connectivity, affected alarm results, and required definition-validity changes must be committed atomically where they result from one accepted state transition.

API reads combining related operational information must use one consistent committed database snapshot.

No measurement-history, alarm-event-history, device-credential, or composite-dependency table is part of V1.

## 11. Unresolved design topics

The following remain open and must not be silently decided by schema generation:

1. Exact property-path syntax for nested JSON measurement values.
2. Exact `ExpressionAst` node schema and validation rules.
3. Enforcement mechanism for exactly-one-specialized-row subtype integrity.
4. Enforcement mechanism for `DeviceId` rules by alarm subtype.
5. Exact threshold/operator consistency constraints.
6. Database transaction isolation level for combined API reads.
7. Audit retention, archival, and storage-exhaustion behavior.
8. Audit append-only enforcement using application and PostgreSQL permissions.
9. Service-account credential format and rotation.
10. Protocol-specific credential columns when future adapters are defined.
11. Behavior of a Normal-mode device with zero enabled communication protocols.
12. Indexes and query-specific performance optimizations.
