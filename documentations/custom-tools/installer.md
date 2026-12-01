# ECMS Installer

## Purpose

The ECMS Installer performs the initial offline deployment of one ECMS instance and its required local dependencies.

The installer is a separate tool from the ECMS application. Its implementation technology and packaging format are not prescribed by this document.

## Scope and responsibilities

The installer MUST:

1. Validate the target Linux environment and supported CPU architecture.
2. Install and configure the local PostgreSQL service.
3. Install required ECMS dependencies.
4. Create and configure the database dedicated to the ECMS instance.
5. Create the initial database schema using supplied versioned migration artifacts.
6. Configure database credentials and application settings.
7. Install the ECMS application and required supporting files.
8. Configure required Linux services.
9. Start ECMS and verify successful initialization.

The installation process MUST NOT require manual SQL execution or PostgreSQL expertise from the installation technician.

The installer MUST NOT report success if a mandatory installation step fails.

## Offline package

The versioned, self-contained installation package SHOULD contain all artifacts required for offline installation, including:

- ECMS application binaries.
- PostgreSQL installation dependencies.
- Other required software dependencies.
- Initial schema and migration artifacts.
- Installation configuration and supporting files.

EF Core migration bundles are a potential mechanism for applying schema artifacts. They are not mandatory; versioned SQL migration artifacts remain acceptable.

## Error handling and validation

The installer MUST detect and report failures involving:

- Unsupported Linux environments or architectures.
- PostgreSQL installation or configuration.
- Database creation.
- Schema initialization.
- Dependency installation.
- ECMS installation.
- Linux service configuration.
- Post-installation application startup.

The installer SHOULD leave diagnostic information sufficient to identify the failed installation step. Recovery and cleanup behavior shall be defined by the installation design.
