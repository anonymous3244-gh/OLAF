# OLAF — Architecture

This document defines the technical architecture and the rules governing project structure and dependencies. The initial technology stack is recorded in `DECISIONS.md` (DEC-027).

## 1. Architectural approach

OLAF follows a pragmatic, contract-driven, modular architecture based on capability-oriented design, dependency inversion and separation of concerns.

The architecture prioritizes maintainability, cohesion, reusability and independent evolution while avoiding unnecessary project fragmentation and speculative abstractions.

## 2. Architectural principles

- **Capability-oriented design:** Organize functionality around meaningful capabilities and responsibilities.
- **Contract-driven design:** Define explicit contracts at meaningful architectural boundaries.
- **Dependency inversion:** Consumers depend on abstractions rather than concrete implementations.
- **Persistence boundary:** Keep database access, EF Core and provider-specific implementation details behind persistence contracts. Prefer provider-neutral EF Core/LINQ for ordinary data access, while allowing deliberate provider-specific optimizations where justified. SQL Server Express is the initial provider; PostgreSQL portability is desirable, not a guarantee.
- **Pragmatic modularity:** Project boundaries represent meaningful architectural responsibilities, not individual classes or interfaces.
- **Separation of concerns:** Keep responsibilities distinct and place behavior with the project that owns it.
- **Pragmatic reuse:** Prefer established platform and library capabilities where they adequately meet the need.

Prefer the simplest architecture that establishes clear responsibilities, meaningful boundaries and manageable dependencies. Reusability is encouraged, but abstractions and project boundaries must be justified by actual needs rather than theoretical future possibilities.

## 3. Contracts and abstractions

Contracts should represent meaningful, independently consumable capabilities.

- Extract reusable contracts into dedicated projects only when their boundaries and independent value are established.
- Persistence contracts should expose purpose-oriented repository operations, not EF Core types or a universal query language. Use dedicated query contracts for specialized read models only when they provide a clear benefit.
- Group related contracts into a small number of cohesive projects rather than creating numerous narrowly scoped projects.
- Keep OLAF-specific contracts within the projects that own the corresponding functionality.
- Interfaces introduced exclusively for internal implementation details or testability do not require separate projects.
- Avoid abstractions without a concrete architectural or practical benefit.

## 4. Project organization

The solution is divided into projects with explicit ownership:

| Project | Responsibility |
|---|---|
| `OLAF.Host` | Executable web host and composition root; configures services, authentication, authorization and the HTTP pipeline |
| `OLAF.Web` | Razor Pages, MVC controllers, HTMX integration, presentation models and web-specific authorization policies; a class library, not an executable |
| `OLAF.Application` | Concrete application services and use-case orchestration |
| `OLAF.Contracts.Application` | Application service interfaces, application inputs/results and shared application-level constants |
| `OLAF.Contracts.Persistence` | Purpose-oriented persistence interfaces and persistence operation contracts |
| `OLAF.Domain` | Business entities, invariants and domain behavior |
| `OLAF.Persistence` | EF Core DbContext, mappings, migrations and concrete repository implementations |
| `OLAF.Identity` | ASP.NET Core Identity user model, claims and Identity-specific integration |
| `OLAF.Setup` | Separate executable for initial role and Administrator provisioning |

The contracts projects are deliberately separate: Application-facing contracts and persistence-facing contracts have different consumers and responsibilities. Do not add further contract projects unless a genuinely independent boundary emerges.

## 5. Dependency rules

- Domain must not depend on application presentation or infrastructure.
- Application must not depend on concrete infrastructure implementations.
- Persistence and other infrastructure implementations implement contracts defined by the appropriate owning projects.
- Consumers depend on contracts rather than concrete providers.
- Dependencies must point toward the projects that own the relevant abstractions and business rules.
- Composition roots are responsible for registering and configuring implementations.

## 6. Dependency injection and composition

`OLAF.Host` is the web application's composition root. It selects concrete implementations, configures the database provider, registers application services and Identity, defines the web authorization policies, and builds the HTTP request pipeline.

`OLAF.Web` contains presentation concerns only. It may depend on application contracts, Domain types used by the current presentation, and the Identity integration needed by the ASP.NET Core Identity UI. It must not reference `OLAF.Application` or `OLAF.Persistence` implementations.

`OLAF.Application` implements contracts from `OLAF.Contracts.Application` and depends on `OLAF.Contracts.Persistence`, never on a concrete persistence project. `OLAF.Persistence` implements persistence contracts and owns EF Core. `OLAF.Identity` owns `ApplicationUser` and Identity claim integration; it does not own the EF Core DbContext. `OLAF.Persistence` references Identity because its Identity DbContext uses the OLAF user type.

`OLAF.Setup` is a separate composition root for provisioning. It uses the same Identity model and persistence implementation as the web host.

The initial persistence provider is SQL Server Express, configured through the EF Core SQL Server provider. Keep EF Core, DbContext/DbSet, IQueryable and provider-specific types inside `OLAF.Persistence`. The implementation may use EF Core LINQ, raw SQL, stored procedures, transactions, concurrency features and other database capabilities as appropriate. Do not introduce a universal database abstraction solely to anticipate a possible future provider change.

## 7. API design and contracts

The application API is resource-oriented and uses the `/api/v1` base path. Follow HTTP resource semantics, methods and status codes at Richardson Maturity Model Level 2; HATEOAS links are not required.

- Use resource nouns in URIs and standard HTTP methods for resource operations.
- Use POST to create resources and PUT to update them. PUT operations must be idempotent; when an update changes only selected fields, define the meaning of omitted fields explicitly. Do not use PATCH.
- Return JSON DTOs for ordinary API requests. API DTOs are distinct from domain entities and are mapped at the application/presentation boundary.
- Keep controllers thin: accept and validate transport input, invoke an application use case and return its result.
- Enforce business constraints, uniqueness and concurrency requirements at the persistence boundary. A preliminary availability check is useful feedback, but cannot protect against simultaneous conflicting requests by itself.
- Do not add Idempotency-Key handling by default. Use database constraints and transactional business operations as the source of truth for data integrity.

## 8. HTMX response integration

An operation has one controller action and one application-service invocation, regardless of whether the caller is an ordinary API client or HTMX.

Actions opt into HTMX representation support using the parameterless `[CanReturnHtmx]` attribute. A centralized MVC result filter examines the action descriptor and successful DTO result:
- Without the `HX-Request` request header, return the DTO through the normal JSON formatter.
- With `HX-Request`, render the inferred Razor partial using the DTO as its model.
- Infer the partial from the MVC controller/action descriptors and the agreed view convention; do not parse the request URL.
- The inferred partial must exist. Missing partials are configuration/development errors and must throw rather than silently falling back to another representation.
- Do not use the `Accept` header to choose between JSON and HTML.
- Append `HX-Request` to the response `Vary` header while preserving existing values.
- Transform successful DTO results only. Leave unsuccessful results and unrelated result types untouched, and preserve relevant status codes and headers.

The attribute is an explicit declaration that the action supports both representations; the filter should remain focused on this responsibility rather than becoming a general-purpose result-processing framework.

## 9. Vertical slices and initial persistence

Implement business capabilities as vertical slices, connecting the user interface, API, application use case, domain behavior and persistence contract as each feature is developed. Do not build a separate frontend prototype and later replace its business interactions with a different backend workflow.

Keep responsibilities distinct:
- Presentation owns Razor Pages, controllers, HTMX/JavaScript interactions and transport DTOs.
- Application owns use cases, orchestration and repository contracts.
- Domain owns business entities, value objects and domain rules.
- Persistence owns repository implementations and database integration.
- Other Infrastructure components own external technical integrations.

API DTOs must remain separate from Domain entities. Application services depend on purpose-oriented persistence contracts rather than concrete implementation classes. Repository methods describe meaningful operations; do not require every repository to implement generic CRUD methods such as deletion. Do not introduce a universal Query Object dispatcher, specification evaluator or CQRS architecture by default. Specialized read operations may use dedicated query interfaces and result models when appropriate.

EF Core remains the intended ORM and belongs inside the persistence implementation. It provides mapping, change tracking, LINQ translation, transactions, concurrency support and migrations without requiring Application or Domain to depend on EF Core. Domain entities should encapsulate state and enforce their invariants; do not add public setters or weaken domain behavior solely to satisfy ORM conventions. Use EF Core's private constructors, private setters, backing-field mapping and Fluent API capabilities where appropriate. Keep `DbContext`, `DbSet<T>`, `IQueryable<T>` and provider-specific types out of public application/persistence contracts.

Initially, implement business repositories in memory while domain models and workflows stabilize. Repository implementations own generated identifiers; callers submit new-record data without IDs and receive the created entity. In-memory repositories must make ID allocation and insertion atomic. Use immutable snapshots where appropriate for safe in-memory storage, without making immutability a universal requirement for every Domain entity. Do not add business EF Core mappings or database migrations until the domain schema is stable. Then consolidate migrations into a clean initial migration that includes both Identity and OLAF business data; recreate the development database if necessary. Do not use `EnsureCreated()` as a temporary substitute for the migrations workflow.

## 10. Reuse of existing libraries

Prefer established NuGet packages and platform-provided abstractions over reinventing existing capabilities.

- Evaluate existing libraries before designing new generic capabilities.
- Reuse established contracts and implementations where they adequately satisfy requirements.
- Introduce custom abstractions when existing solutions are insufficient or a meaningful architectural boundary requires them.
- Avoid unnecessary wrappers around existing framework or library abstractions.

## 11. Architectural patterns

The architecture draws on:

- Contract-Based Design.
- Capability-Oriented Design.
- Dependency Inversion Principle (DIP).
- Interface Segregation Principle (ISP).
- Modular Architecture.
- Ports and Adapters (Hexagonal Architecture).
- Dependency Injection.

Apply these patterns pragmatically rather than treating them as mandatory structures. Choose the simplest approach that satisfies the actual responsibilities and dependency constraints.
