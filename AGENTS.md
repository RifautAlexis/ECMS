# Project Instructions

## 1. Project Overview

This project is currently in its initial design phase.

Its objectives, scope, constraints, architecture, and implementation details will be progressively defined through discussions and approved specifications.

Do not assume any specific technology, framework, architecture, or development methodology unless explicitly documented and approved.

## 2. Source of Truth

The project's approved specifications are the primary source of truth.

Agents MUST:

- Follow approved project constraints, architecture, and functional specifications.
- Distinguish approved decisions from proposals and assumptions.
- Identify and report contradictions between documents.
- Request clarification when requirements are ambiguous or incomplete.
- Never silently reinterpret or override approved requirements.

Existing source code does not automatically constitute an approved requirement.

## 3. Documentation

Project documentation is maintained under `documentations/`.

The documentation may include:

- `documentations/constraints/` — Project-wide constraints and non-functional requirements.
- `documentations/architecture/` — System architecture, components, interfaces, and data flows.
- `documentations/functional/` — Functional requirements and acceptance criteria.
- `documentations/decisions/` — Architecture Decision Records (ADRs).

Documentation directories should be created only when needed.

All specifications MUST be:

- Clear and unambiguous.
- Consistent with other approved documents.
- Testable and verifiable.
- Focused on a defined responsibility or feature.
- Written in English.

Use MUST, SHOULD, and MAY consistently to express requirement strength.

## 4. Architecture and Development

- Do not introduce architectural decisions without justification.
- Prefer simple, maintainable, and reliable solutions.
- Respect established project boundaries and responsibilities.
- Avoid unnecessary abstractions and dependencies.
- Do not implement features beyond approved requirements.
- Avoid unrelated changes and refactoring.

## 5. Agent Responsibilities

Agents must respect their assigned roles and permissions.

### Specification Agents

- Analyze requirements and challenge assumptions.
- Discuss alternatives and trade-offs.
- Produce specifications only after user approval.
- Do not implement production code.

### Coding Agents

- Read relevant approved specifications before implementation.
- Follow architectural decisions and project constraints.
- Implement only the requested scope.
- Create or update appropriate tests.
- Do not modify approved specifications without explicit authorization.
- Report implementation results and remaining issues.

## 6. Change Management

- Never delete or overwrite existing work without explicit approval.
- Do not silently modify approved requirements or architectural decisions.
- Explain significant changes before implementation.
- Keep changes focused and traceable.
- Do not commit or push changes unless explicitly requested.

## 7. Communication

- Communicate clearly and concisely.
- Challenge questionable assumptions constructively.
- Explain important trade-offs.
- Ask focused questions when information is missing.
- Never present assumptions as confirmed facts.
- Keep the user responsible for final decisions.