# ECMS.Communication

## 1. Purpose

`ECMS.Communication` is the adapter platform for exposing ECMS data and functionality to external systems.

It creates and runs the web application, selects the configured communication protocol adapters, and keeps protocol-specific concerns separate from the monitoring and business logic implemented in `ECMS.Core`.

> Host protocol adapters that expose ECMS functionality and data to external systems.

---

## 2. Responsibilities

`ECMS.Communication` is responsible for:

- exposing ECMS data and functionality
- creating and running the web application
- instantiating the enabled communication protocol adapters
- validating communication-level input
- calling the appropriate services provided by `ECMS.Core`
- converting Core results into protocol-specific responses
- handling protocol-specific concerns
- handling communication-level authentication and authorization where required

It is not responsible for:

- collecting data from devices
- communicating with physical devices
- monitoring logic
- alarm evaluation
- data persistence
- reading the application configuration file
- implementing business logic

---

## 3. Configuration Received from ECMS.Host

`ECMS.Host` is responsible for reading the application configuration and providing the required configuration to `ECMS.Communication`.

The configuration is provided as a single configuration object.

The configuration object type is defined in `ECMS.Contracts`.

The configuration object contains an `EnabledProtocols` list and settings for each supported protocol. The initial HTTP implementation uses:

- `EnabledProtocols` — selects the protocol adapter classes to instantiate
- `Http.ListenUrl` — the absolute HTTP URL on which the HTTP adapter listens

`ECMS.Host` validates the JSON and passes the typed `CommunicationConfiguration` to the Communication application entry point. Host does not create the web application, register protocol adapters, or map endpoints.

---

## 4. Communication with ECMS.Core

`ECMS.Communication` and `ECMS.Core` run in the same process.

There is therefore no need for a communication protocol between the two projects.

`ECMS.Communication` calls services provided by `ECMS.Core` directly using normal C# method calls.

For example, Core may expose application services such as:

```csharp
public interface IDeviceService
{
    IReadOnlyList<DeviceStatus> GetDevices();
    DeviceStatus? GetDevice(int id);
}
```

or:

```csharp
public interface IAlarmService
{
    IReadOnlyList<Alarm> GetActiveAlarms();
}
```

These services represent **Core functionality**, not HTTP functionality. They are not interfaces specifically designed to reproduce the Communication layer.

The relationship is therefore:

```text
External System
       │
       │ HTTP
       ▼
ECMS.Communication
       │
       │ C# service calls
       ▼
ECMS.Core
```

For example:

```text
HTTP Request
     │
     ▼
Communication endpoint
     │
     │ IDeviceService.GetDevice(...)
     ▼
ECMS.Core
     │
     ▼
Result
     │
     ▼
HTTP Response
```

This keeps the HTTP implementation in `ECMS.Communication` while the actual application functionality remains in `ECMS.Core`.

---

## 5. External Communication

The only currently supported external communication protocol is HTTP.

`CommunicationAdapterPlatform` resolves the configured protocol names to registered `ICommunicationProtocolAdapter` implementations and configures each selected adapter. Each protocol is implemented by its own class. The initial `HttpCommunicationProtocol` owns the HTTP listener and routes.

Other protocol classes (for example, an SNMP adapter) can be registered and selected through configuration when implemented.

```text
ECMS.Host
    │ typed CommunicationConfiguration
    ▼
CommunicationApplication
    │ creates and runs WebApplication
    ▼
CommunicationAdapterPlatform
    ├── HttpCommunicationProtocol
    └── future protocol adapter classes
```

The initial read-only API provides:

| Method | Path | Purpose |
| ------ | ---- | ------- |
| `GET` | `/api/devices` | Return the latest known monitoring status for each device. |
| `GET` | `/api/devices/{deviceId}` | Return one device status, or `404` when it is unknown. |

Each response includes device identity, the latest attempt and success timestamps, the latest successful data, and an `isSuccess` indicator for the latest collection attempt. Internal collection error details are not returned by the public API.

The listener URL is supplied by `ECMS.Host` through `CommunicationConfiguration`; Communication does not read `config.json`. The initial listener has no authentication and must only be exposed on a trusted network. Host validates the configured URL and enabled protocol list before startup.

Protocol-specific endpoint mapping and transport behavior stay in each adapter class. Keep application operations in Core transport-neutral so a future protocol (for example SNMP) can translate its requests into the same Core services without adding protocol dependencies to Core.

---

## 6. Error Handling

Each protocol adapter translates Core results and errors into appropriate protocol responses.

For HTTP, for example:

- successful Core operation → appropriate HTTP success response
- requested resource not found → appropriate HTTP error response
- invalid HTTP input → client error response
- Core/application error → appropriate HTTP error response

The HTTP representation of errors belongs to `HttpCommunicationProtocol`.

The underlying business logic remains in `ECMS.Core`.

---

## 7. Authentication and Authorization

Authentication and authorization related to external HTTP requests belong to `ECMS.Communication`.

The initial read-only API does not require authentication. It must only be exposed on a trusted network until an authentication mechanism is implemented.

For protected endpoints in the future, Communication will determine whether the external request is authenticated and authorized to access the requested functionality.

Authorization that depends on application or monitoring business rules may require cooperation with `ECMS.Core`.

The authentication and authorization mechanism remains to be defined.

---

## 8. Non-Responsibilities

`ECMS.Communication` does not:

- communicate with physical devices
- collect device data
- generate mock device data
- implement monitoring logic
- evaluate alarms
- manage persistence
- access SQLite directly
- read the application configuration file
- implement Core business logic
- define how collected data is processed

Its role is to provide an external interface to functionality managed by the rest of the application.

---

## 9. Summary

`ECMS.Communication` is the external adapter platform of ECMS.

It:

1. creates and runs the web application
2. instantiates configured communication protocol adapter classes
3. exposes ECMS data and functionality through the enabled protocols
4. calls services provided by `ECMS.Core`
5. converts Core results into protocol-specific responses
6. receives typed configuration from `ECMS.Host`
7. keeps external communication concerns separate from Core application logic

The resulting flow is:

```text
External System
       │
       │ HTTP
       ▼
ECMS.Communication
       │
       │ C# service calls
       ▼
ECMS.Core
```

The key question answered by this project is:

> **How do external systems access ECMS?**
