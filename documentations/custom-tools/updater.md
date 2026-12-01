# ECMS Updater

## Purpose

The ECMS Updater performs offline updates of an existing ECMS installation, including compatible database schema changes.

The updater is a separate tool from the ECMS application. Its implementation technology and packaging format are not prescribed by this document.

## Scope and responsibilities

The updater MUST:

1. Identify the installed ECMS version.
2. Verify compatibility with the target version.
3. Validate the update package and required dependencies.
4. Stop ECMS safely.
5. Create and verify a database backup.
6. Apply the required versioned database migrations.
7. Install the target ECMS application artifacts.
8. Update dependencies when required.
9. Restart ECMS.
10. Verify successful initialization and application readiness.

The ECMS application itself MUST NOT execute schema migrations.

## Offline package

The versioned, self-contained update package SHOULD contain all artifacts required for the supported update, including:

- Target ECMS application binaries.
- Required dependency updates.
- Database migration artifacts.
- Update metadata and compatibility information.
- Supporting update files.

EF Core migration bundles are a potential migration mechanism. They are not mandatory; versioned SQL migration artifacts remain acceptable.

## Migration failure and recovery

If validation, backup, migration, installation, restart, or post-update validation fails, the updater MUST:

- Stop the update.
- Report the failure.
- Avoid leaving an incompatible application version running.

Automatic rollback is not required for V1. A controlled restoration procedure using the verified database backup and the previous application artifacts MUST be documented.

## Post-update validation

The updater MUST verify that:

- The target application version is installed.
- The database schema is compatible with that version.
- PostgreSQL is available.
- ECMS starts successfully.
- ECMS reaches its defined application readiness state.

The updater MUST monitor ECMS readiness using a configurable readiness timeout and polling interval defined by the updater's own configuration.

If the readiness timeout is reached, the updater MUST stop waiting and report that post-update readiness could not be confirmed. A readiness timeout alone does not prove that installation or database migration failed.

The updater MUST NOT automatically terminate ECMS solely because readiness validation timed out.

Cancellation during readiness monitoring MUST stop monitoring without unnecessarily stopping ECMS.

Migration cancellation and migration-failure recovery MUST be handled separately and safely.

The updater MUST NOT report successful completion until the required post-update validation succeeds.
