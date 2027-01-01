# OLAF — Decision Log

Last updated: 2027-01-01

This document is the authoritative record of why significant business and technical choices were made. Functional requirements and business rules are maintained in `PROJECT.md`; technical architecture guidance is maintained in `ARCHITECTURE.md`.

## Decision format and status

Each decision retains its permanent ID, title, date and status. Related feature IDs identify the applicable requirements in `PROJECT.md`.

- **Accepted:** Currently agreed and applicable.
- **Deferred:** Intentionally postponed.
- **Superseded:** Replaced by a newer decision.

Decision IDs are permanent and must never be reused. When a decision changes, preserve the original record, mark it Superseded and create a new decision with the next available ID.

## 1. Accepted decisions

### DEC-001 — Initial deployment scope
- **Date:** 2026-11-01
- **Status:** Accepted
Initially serve one business. Multi-tenant support remains a future possibility. Use generic domain concepts where appropriate to avoid unnecessary coupling to one business.

### DEC-002 — Development principles
- **Date:** 2026-11-01
- **Status:** Accepted
Prefer simple, maintainable solutions; avoid premature abstractions; preserve future options where reasonably possible; discuss important decisions before implementation; develop incrementally and test each milestone; maintain documentation alongside implementation.

### DEC-003 — Mobile-first experience
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** USR, CLN

Provide a responsive, mobile-friendly interface, paying particular attention to small-screen workflows used by cleaning staff.

### DEC-004 — Unified reservation model
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** RES, AVL

Represent everything that occupies a bookable facility as a reservation. Use a unified model to simplify availability management and avoid artificial customer bookings for other facility activities.

### DEC-005 — Arbitrary reservation periods
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** RES

Support custom start and end date/time values, including short, overnight and 24-hour-or-longer periods. Templates must not impose duration restrictions.

### DEC-006 — Reservation templates
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** TMP

Use reusable, facility-specific reservation templates. Selecting a template populates the form, but managers retain control over all values and may enter custom values. The term *reservation template* is preferred over *shift template*.

### DEC-007 — Immediate confirmation and manager-managed reservations
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** RES, CUS, USR

Customer use reservations created by managers are confirmed immediately; there is no pending state in the initial release. Customers do not access OLAF or create reservations themselves.

### DEC-008 — No overlapping active reservations
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** AVL

Active reservations of any type cannot overlap for the same facility. Managers cannot override conflicts. A facility can be taken Offline only after affected future Customer use reservations have been handled.

### DEC-009 — Cleaning between Customer use reservations
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** RES, AVL, CLN

A facility cannot transition directly from one Customer use reservation to another without the required Cleaning reservation.

### DEC-010 — Cancellation preserves reservation history
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** RES, AVL

Cancellation sets the reservation's cancellation state (`IsCancelled = true`) without deleting it or changing its original dates and times. Cancelled reservations do not block availability, so cancellation does not require availability validation.

### DEC-011 — Customer use completion is time-based
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** RES

A Customer use reservation is considered completed when its end time passes. No separate completion status or database update is needed merely because it has ended.

### DEC-012 — Cleaning duration belongs to the facility
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** FAC, CLN

Each facility has one mandatory cleaning-duration setting. There is no separate cleaning-buffer setting; the configured duration determines generated Cleaning reservation length.

### DEC-013 — Every Customer use reservation generates one Cleaning reservation
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** RES, CLN

Generate exactly one associated Cleaning reservation for every Customer use reservation, and keep a reference to the associated Cleaning reservation on the Customer use reservation. Generate it eagerly, starting at the end of Customer use, with the facility's configured duration, a fixed deadline and no initial assignee. This ensures facilities can be cleaned as early as possible.

### DEC-014 — Standalone Cleaning reservations
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** CLN

Managers may create standalone Cleaning reservations without an associated Customer use reservation.

### DEC-015 — Atomic Customer use and Cleaning creation
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** RES, CLN, AVL

Create the Customer use reservation and its associated Cleaning reservation as one atomic operation. Both must pass availability validation; if either conflicts, neither is created.

### DEC-016 — Atomic Customer use and Cleaning modification
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** RES, CLN, AVL, AUD

Modify the Customer use reservation and its associated Cleaning reservation together, validating both and rolling back both if either change fails. Automatic associated-cleaning changes are allowed only before Customer use starts. Managers may independently edit Cleaning reservations. Record modifications in audit history.

### DEC-017 — Atomic Customer use and Cleaning cancellation
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** RES, CLN, AVL

Cancelling a Customer use reservation also cancels its associated Cleaning reservation atomically. Preserve dates and times and do not perform availability validation. Standalone Cleaning reservations may be cancelled independently.

### DEC-018 — Manual Cleaning assignment
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** CLN

Generated Cleaning reservations start unassigned. Managers assign one cleaning staff member and may change the assignment. Automatic staff scheduling by shifts or workload is deferred.

### DEC-019 — Explicit Cleaning completion
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** CLN

Cleaning requires an explicit completion action by assigned staff, including checklist completion and submission for manager review.

### DEC-020 — Mandatory manager approval
- **Date:** 2026-11-01
- **Status:** Superseded by DEC-041
- **Related feature:** CLN

Every completed Cleaning reservation requires manager approval. The workflow states are Pending, Completed, Correction requested and Approved.

### DEC-021 — Cleaning corrections require resubmission
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** CLN

When corrections are requested, the assigned staff member corrects the specified checklist steps and resubmits the task. The cycle may repeat until approval.

### DEC-022 — No complex Cleaning escalation
- **Date:** 2026-11-01
- **Status:** Superseded by DEC-041 and DEC-042
- **Related features:** CLN, NTF

Provide visibility into upcoming, overdue, awaiting-approval and correction-required Cleaning reservations, and warn managers when a Cleaning deadline passes without completion. Do not add automatic approvals, artificial deadline extensions or complex escalation. People remain responsible for resolving operational exceptions directly.

Rationale: OLAF should support operational accountability rather than attempt to automate every exceptional human situation.

### DEC-023 — Cleaning operations are auditable
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** AUD

Record important Cleaning events, including assignment changes, completion submissions, approvals, correction requests, affected checklist steps and resubmissions.

### DEC-024 — Customers are managed by rental managers
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** CUS

Customer management is part of the initial release. Managers maintain customer records and view reservation history; customers have no application access initially.

### DEC-025 — Customer selection during reservation creation
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** CUS, RES

Provide searchable selection of existing customers and a convenient way to create and automatically select a new customer without leaving the reservation form. An inline or modal interface is suitable.

### DEC-026 — Initial user roles
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** USR

The initial roles are Administrator, Rental manager and Cleaning staff. Authorization must restrict operations according to each role's responsibilities.

### DEC-027 — Initial technology stack
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related architecture:** ARCHITECTURE.md

The initial stack is C#/.NET 10, ASP.NET Core Razor Pages, HTMX, Entity Framework Core, ASP.NET Core Identity and Git/GitHub. SQL Server Express is the selected database provider. The preferred deployment model is a standalone .NET application hosted by Kestrel behind a reverse proxy such as Nginx; containerization remains an option.

### DEC-028 — UTC timestamp storage
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** RES, CLN, AUD

Store timestamps in UTC, display times in the browser's local time zone and perform appropriate time-zone conversions at application boundaries.

### DEC-029 — Idempotent reservation operations
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** RES, CLN

Repeated submissions of the same logical operation must not create duplicate reservations or associated Cleaning reservations. The implementation remains to be investigated.

### DEC-030 — Optimistic concurrency for editing
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** RES, AVL

Detect stale updates when multiple managers edit the same reservation. Never silently overwrite another manager's changes. The specific EF Core implementation remains to be investigated.

### DEC-031 — Audit history
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related feature:** AUD

Maintain an audit history recording who performed an operation, what changed, when it happened and previous/new values where appropriate. Important changes include reservation dates, prices, types, statuses, cancellations, assignments and Cleaning workflow events.

### DEC-032 — Photograph storage
- **Date:** 2026-11-01
- **Status:** Accepted
- **Related features:** CLN

Store photographs as files rather than database blobs. Store file references and relevant metadata in the database. The storage implementation remains undecided.

### DEC-033 — SQL Server Express database provider
- **Date:** 2026-11-03
- **Status:** Accepted
- **Related architecture:** ARCHITECTURE.md

Use SQL Server Express as the initial database engine and Microsoft's EF Core SQL Server provider. Keep provider-specific configuration and implementation details at the Infrastructure/composition boundary. Prefer provider-neutral EF Core and LINQ for ordinary data access, and avoid unnecessary SQL Server-specific dependencies so a future PostgreSQL migration remains feasible. Provider portability is a desirable option, not a requirement; do not introduce speculative abstraction or compromise the initial implementation to guarantee it.

### DEC-034 — Standalone Kestrel deployment behind a reverse proxy
- **Date:** 2026-11-03
- **Status:** Accepted

The preferred deployment model is a standalone .NET application hosted by Kestrel behind a reverse proxy such as Nginx. Containerization may be introduced later but is not a requirement for the initial deployment. The exact hosting provider and server environment remain open.

### DEC-035 — One-time initial Administrator provisioning
- **Date:** 2026-11-05
- **Status:** Accepted
- **Related feature:** USR

Create the initial Administrator through a separate, explicitly invoked setup command after database migrations. Prompt for an email address, generate a temporary password and display it once, and require a password change at first sign-in. Do not modify an existing Administrator or automatically recreate one if all administrators are later deleted.



### DEC-036 — User account lifecycle and management
- **Date:** 2026-11-06
- **Status:** Accepted
- **Related feature:** USR

Accounts are deactivated, never deleted, and retained indefinitely to preserve historical references. Reactivation restores the previous role and settings. Administrators manage all accounts. Rental Managers manage Cleaning Staff accounts only, including basic account details, the automatic-approval setting and password resets; they cannot change staff-controlled preferences or settings. A manager-initiated password reset requires a password change at next sign-in, reusing the existing mandatory-password-change mechanism. Deactivation does not automatically reassign Cleaning tasks.

### DEC-037 — Responsive calendar and selection behavior
- **Date:** 2026-11-06
- **Status:** Superseded by DEC-059
- **Related features:** RES, FAC, USR

The original calendar decision used a combined timeline showing multiple selected facilities together, with overlapping reservations displayed side by side. Its responsive layout, date-opening behavior, default displayed-hours range and cancelled-reservation visibility are retained in DEC-059.

### DEC-038 — Reservation forms are modal
- **Date:** 2026-11-06
- **Status:** Accepted
- **Related feature:** RES

Reservation details, creation and editing all use the same modal presentation: a centered modal on desktop and a full-screen modal on mobile. The calendar remains in the background and is non-interactive while any reservation modal is open. Clicking outside does nothing. Escape or an explicit close/navigation action attempts to close a form; unsaved changes require confirmation. The confirmation itself is modal, and Escape keeps editing. Browser refresh, tab close and navigation away use the native unsaved-changes warning. Reservation details are read-only by default.

### DEC-039 — Reservation validation and calendar refresh
- **Date:** 2026-11-06
- **Status:** Accepted
- **Related features:** RES, AVL

Check availability after valid start and end values are entered, and recheck 500 ms after either changes. The facility is fixed before the form opens. Save is enabled only after required-field validation and confirmed availability; server-side validation remains authoritative. After successful save, cancellation or restoration, refresh the full visible calendar range while preserving the user's calendar context. Poll every 30 seconds while the calendar is active; pause while a reservation modal is open or the browser tab is hidden, and refresh immediately when resuming. Avoid overlapping requests.

### DEC-040 — Request recovery for interactive forms
- **Date:** 2026-11-06
- **Status:** Accepted
- **Related feature:** RES

Share recovery conventions between a thin HTMX lifecycle integration and a helper for ordinary Fetch requests. On 401, preserve the form and allow login in another tab; on return to the original tab, retry the normal availability check first and attempt session recovery only if that check still returns 401. On 403, show an authorization error without retry. Use app-specific 419 for antiforgery-token failure, refresh the token and retry once; do not treat ordinary 400 responses as antiforgery failures. Prevent infinite retries and duplicate submissions.

### DEC-041 — Cleaning review coordination and immutable submissions
- **Date:** 2026-11-06
- **Status:** Accepted
- **Related features:** CLN, NTF, AUD

Use Pending, ReadyForReview, InReview, CorrectionRequested and Approved cleaning states. The first manager to start review atomically claims it; an Administrator may exceptionally return it to ReadyForReview with a mandatory reason. Each submission creates an immutable Review with its own outcome, timestamp, photo snapshot and step comments. Correction submissions require new photos only for steps commented on in the latest correction review; approved steps do not reappear in staff work. Requesting corrections requires at least one actionable step comment. Staff capture photos using the device camera only; no selection from existing device storage. Automatic approval is an optional staff-account setting, default off, controlled by Administrators and Rental Managers, and affects future submissions only.

### DEC-042 — Cleaning notifications and push delivery
- **Date:** 2026-11-06
- **Status:** Accepted
- **Related features:** CLN, NTF

Persistent in-app notifications are the source of truth; Web Push is immediate best-effort delivery on supported devices. Notify all managers when a task enters ReadyForReview unless automatically approved; withdraw the request when a manager claims the review. Notify the assigned staff member when a task is Approved or CorrectionRequested, including review comments. Notifications are high-priority, action-oriented, not grouped, and opening one marks it read. Initially register one push-enabled device per user; a new registration replaces the previous one. Push requires browser/device permission; iOS/iPadOS supported push requires adding OLAF to the Home Screen.

### DEC-043 — Shared calendar settings and per-user preferences
- **Date:** 2026-11-06
- **Status:** Accepted
- **Related features:** FAC, RES, USR

Administrators and Rental Managers configure the global selected-facility color palette, reservation type colors and calendar display-hours range. Colors are validated hexadecimal HTML/CSS values with live previews; exact duplicates are prohibited after normalization, while visually similar colors are allowed. Palette changes apply on the next calendar load. First day of week is a per-user preference, default Monday with Sunday available. Selected facilities are stored locally per user and browser/device, not in the database or audit history.

### DEC-044 — Role-based application navigation
- **Date:** 2026-11-06
- **Status:** Accepted
- **Related features:** USR, NTF

Use a persistent, collapsible sidebar on desktop/tablet, expanded whenever OLAF is reopened. Expanded navigation shows icons and labels; collapsed navigation shows icons only. Tailor navigation to each role: Administrators receive the full application plus a collapsible Administration group containing User Management and Audit History; Rental Managers receive Calendar, Customers, Cleaning Staff, Notifications, Reports and Settings; Cleaning Staff receive Calendar and Notifications. Cleaning tasks are accessed through the Calendar and notifications, not a separate Cleaning item. All roles have Profile and Sign out at the bottom; Profile contains personal account details, password changes and individual preferences. Notifications show an unread-count badge that updates immediately when a notification is opened. On mobile, a hamburger button opens a navigation drawer over the current page, and selecting an item closes it.

### DEC-049 — Manager-assigned customer display captions
- **Date:** 2026-11-22
- **Status:** Accepted
- **Related feature:** CUS

The manager assigns and maintains the customer display caption used for operational recognition. The caption may be a name or a mnemonic label and is persisted exactly as entered. OLAF does not generate duplicate-name suffixes or require captions to be unique. Phone number and email are optional. Customer search uses multi-word AND matching across caption, phone and email.

### DEC-050 — Resource-oriented API conventions
- **Date:** 2026-11-22
- **Status:** Superseded by DEC-058
- **Related architecture:** ARCHITECTURE.md

The previously proposed `/api/v1` REST/JSON API is not part of the current application scope. Reconsider API conventions only when a separate API is actually required.

### DEC-051 — Shared JSON and HTMX action responses
- **Date:** 2026-11-22
- **Status:** Superseded by DEC-058
- **Related architecture:** ARCHITECTURE.md

Do not share one action between JSON API clients and browser/HTMX interactions. The proposed `[CanReturnHtmx]` attribute and centralized JSON/HTMX result filter are not part of the current architecture.

### DEC-052 — In-memory repositories before domain schema stabilization
- **Date:** 2026-11-22
- **Status:** Accepted
- **Related architecture:** ARCHITECTURE.md

Implement initial business functionality through repository contracts and in-memory Infrastructure implementations while the domain model is being established. Application services depend on repository contracts, not concrete storage implementations. Do not introduce business EF Core entities, schema changes or migrations during this stage. Once the domain model is stable, consolidate the existing migrations into a clean initial migration containing Identity and OLAF business schema; the development database may be recreated.

## 2. Deferred decisions

- **Hosting environment:** The deployment model is selected; the concrete hosting provider and server environment remain open.
- **Audit implementation:** The required audit information and events are established; the technical implementation remains open.
- **Photograph storage provider:** File-based storage is established; the concrete storage location/provider remains open.
- **Idempotency implementation:** The required behavior is established; the implementation remains open.
- **Concurrency implementation:** Stale updates must be detected; the concrete EF Core mechanism remains open.

## 3. Superseded decisions

- DEC-060 — Global Cleaning checklist snapshots (superseded by DEC-061).

## 4. Future considerations

These items are not committed to the initial release. IDs and their order are stable.

| ID | Topic | Status |
|---|---|---|
| FUT-001 | Multi-tenant support | Future consideration |
| FUT-002 | Customer self-service reservations | Future consideration |
| FUT-003 | Payments and invoicing | Future consideration |
| FUT-004 | Android caller-identification application | Future consideration |
| FUT-005 | External booking-channel integrations | Future consideration |
| FUT-006 | Automatic cleaning staff scheduling | Deferred |
| FUT-007 | WebAuthn/passkeys | Future consideration |
| FUT-008 | mTLS | Future consideration |
| FUT-009 | Advanced APIs and integrations | Future consideration |
| FUT-010 | Advanced analytics | Future consideration |

Customer self-service requires further consideration of prepayment or customer-specific trust rules because Customer use reservations are immediately confirmed.

The possibility of automated email and push notifications is recorded in `PROJECT.md` as an uncommitted future enhancement. It has not been assigned a FUT ID or promoted to a committed future consideration.

## 5. Decision history

This log records decisions that have been explicitly accepted. Proposals must never be recorded as accepted decisions without explicit agreement.

When an accepted decision changes:
- Mark the existing decision Superseded.
- Preserve its original content and rationale.
- Create a new decision with a new permanent ID.
- Reference the superseded decision where appropriate.

New decisions receive the next available DEC ID. Feature IDs are defined in `PROJECT.md` and reused here without creating a separate registry.


### DEC-045 — Shared page header and account actions
- **Date:** 2026-11-07
- **Status:** Accepted
- **Related feature:** USR

Keep Profile and Sign out exclusively in the bottom area of the sidebar/navigation drawer. Do not duplicate these actions in a user/avatar menu in the page header. The shared page header contains the page title and, on mobile, the navigation menu button.


### DEC-046 — Page header uses no breadcrumbs
- **Date:** 2026-11-07
- **Status:** Accepted
- **Related feature:** USR

Keep the shared page header simple: show the current page title, plus the mobile navigation menu button where applicable. Do not display breadcrumbs.

### DEC-047 — Shared header behavior and responsive content width
- **Date:** 2026-11-07
- **Status:** Accepted
- **Related features:** USR, NTF

Center the current page title in the shared header on desktop and mobile; do not show breadcrumbs. Keep the notification bell in the header's right-side action area, alongside the mobile hamburger button where applicable. The bell displays the unread count and navigates directly to the Notifications page without a dropdown or preview; hide it while a modal dialog is open. The header scrolls naturally with the page rather than remaining sticky or fixed. Leave decorative details such as a bottom separator to visual design. On mobile, page content uses the available horizontal space; no fixed maximum content width is prescribed for desktop.

### DEC-048 — Mobile navigation drawer behavior
- **Date:** 2026-11-07
- **Status:** Accepted
- **Related feature:** USR

On mobile, the navigation drawer occupies the full screen width. Tapping the hamburger button again closes it; tapping the dimmed area outside the drawer does nothing. When navigation uses a full-page load, the drawer disappears naturally with the page change. When navigation updates page content in place (such as SPA/HTMX navigation), close the drawer before switching the content. Other drawer details, including Escape-key behavior and the expanded/collapsed presentation, remain implementation choices.


### DEC-053 — Customer record fields and lifecycle
- **Date:** 2026-11-22
- **Status:** Accepted
- **Related feature:** CUS

Customer records contain a required manager-controlled display caption, optional phone number, optional email address, optional free-text Notes, active state, and `UpdatedBy`/`UpdatedAt`. Phone numbers and email addresses are non-unique and are not normalized or format-validated. Captions are also non-unique. Customer records are never permanently deleted: Rental Managers can deactivate and reactivate them. Deactivated customers remain visible in historical reservations and reports but are unavailable for new reservations. The audit log preserves the first values of `UpdatedBy` and `UpdatedAt` as creation information; do not add separate `CreatedBy` or `CreatedAt` properties.

### DEC-054 — Customer activation endpoint
- **Date:** 2026-11-22
- **Status:** Superseded by DEC-058
- **Related feature:** CUS

The proposed REST endpoint is not part of the current application. The browser UI changes customer activation through its HTML/HTMX workflow and explicitly supplies the desired active state; activation and deactivation remain one operation.


### DEC-055 — Repository-owned identity generation and immutable customer snapshots
- **Date:** 2026-11-22
- **Status:** Accepted
- **Related feature:** CUS

Callers do not supply customer IDs or request the next available ID. The repository generates IDs as part of the atomic create operation and returns the created customer. Customer domain objects are immutable snapshots; updates and activation changes produce replacement snapshots. The in-memory repository synchronizes collection access and mutation, while the application layer remains independent of the ID-generation strategy.


### DEC-056 — Purpose-oriented persistence repositories and EF Core boundary
- **Date:** 2026-11-28
- **Status:** Accepted
- **Related architecture:** ARCHITECTURE.md

Use explicit, purpose-oriented repository interfaces as the default persistence boundary. Repository methods represent meaningful data operations; do not impose generic CRUD capabilities that an entity or resource does not support. Application depends on persistence contracts, while concrete implementations are selected and registered by the composition root.

Do not introduce a universal Query Object dispatcher, specification evaluator or CQRS architecture as a foundational requirement. Specialized read operations, including projections and reports that do not naturally return Domain entities, may use dedicated query interfaces and application result models where they provide a clear benefit. Keep such specialization local rather than replacing all repositories pre-emptively.

Retain Entity Framework Core as the initial persistence technology. EF Core, its DbContext/DbSet types, IQueryable and provider-specific types remain inside the persistence implementation. Persistence may use EF Core LINQ, raw SQL, stored procedures, transactions, concurrency features and other provider capabilities as appropriate, while exposing technology-independent contracts to Application. SQL Server Express remains the initial provider; PostgreSQL portability is desirable but not a guarantee that every provider-specific operation must be interchangeable.

Domain entities must be designed to protect their invariants and encapsulate state. Do not add public setters or weaken domain behavior merely to satisfy EF Core conventions. Use EF Core mapping capabilities such as private constructors, private setters, backing fields and Fluent API configuration where appropriate.

The database implementation project is named `OLAF.Persistence`; it owns the EF Core DbContext, mappings, migrations and concrete repository implementations.


### DEC-057 — Explicit application project boundaries
- **Date:** 2026-11-29
- **Status:** Accepted
- **Related architecture:** ARCHITECTURE.md

Use the following project boundaries: `OLAF.Host` is the executable web composition root; `OLAF.Web` is a presentation class library; `OLAF.Application` contains concrete application services; `OLAF.Contracts.Application` contains application-facing contracts; `OLAF.Contracts.Persistence` contains persistence contracts; `OLAF.Domain` owns business entities and rules; `OLAF.Persistence` owns EF Core and concrete persistence; `OLAF.Identity` owns the ASP.NET Core Identity user model and claims integration; and `OLAF.Setup` is the separate provisioning executable.

Keep `ApplicationUser` and Identity claim integration in `OLAF.Identity`, while `ApplicationDbContext` and EF Core stores remain in `OLAF.Persistence`. The Web project may use ASP.NET Core Identity directly for its presentation flows but must not reference concrete Application or Persistence implementations. `OLAF.Host` selects and wires the implementations. Do not add a separate presentation-contract project or account-service wrapper without a concrete need.

The existing development migrations are disposable and may be replaced by a clean baseline when the beta database schema is established.

### DEC-058 — MVC application UI and HTML-only HTMX interactions
- **Date:** 2026-12-27
- **Status:** Accepted
- **Related architecture:** ARCHITECTURE.md

Use ASP.NET Core MVC controllers and views for all OLAF application-facing pages and their HTMX interactions. Keep the scaffolded ASP.NET Core Identity UI as Razor Pages; retain Razor Pages registration and endpoint mapping for that UI. This is the deliberate exception to the MVC application UI convention.

The current application exposes browser-facing HTML only. Do not maintain REST/JSON API endpoints, dual-purpose JSON/HTMX actions, the `[CanReturnHtmx]` attribute or a centralized result filter that converts action results. If an external API is needed later, implement it as separately scoped endpoints with its own transport contracts and appropriate authentication.

Keep HTMX target and swap decisions in HTML. Use `HX-Trigger` for semantic events and let the page decide what to refresh. Return HTTP 422 with the relevant partial for validation failures, and HTTP 204 with a semantic trigger after successful operations when the client should refresh authoritative content. Avoid response headers that direct client-side targeting or swapping unless a concrete interaction requires them.

Apply `AutoValidateAntiforgeryTokenAttribute` globally to MVC actions. Form tag helpers generate antiforgery fields that HTMX includes when submitting forms. Identity Razor Pages retain their built-in antiforgery behavior.

### DEC-059 — Single-unit calendar navigation and scroll preservation
- **Date:** 2026-12-27
- **Status:** Accepted
- **Related features:** RES, FAC, USR

The calendar displays reservations for exactly one selected facility/unit at a time. The unit selector remains available for direct selection, with previous/next arrow controls immediately beside it for quick navigation. These arrows move through the units eligible under the current filters and wrap at both ends. Selecting a unit from the dropdown or navigating with the arrows changes only the displayed unit and its reservations; it does not change the current date or calendar period.

Switching units must preserve the calendar's exact current scroll position. The calendar must not jump to the top, the current time, or any reservation. Implement unit changes by updating the reservation content without replacing or resetting the scrollable calendar container.

Retain the responsive calendar layout: a weekly timeline on desktop/tablet and a single-day calendar on mobile. A fresh calendar opening starts on today. The default displayed-hours range is 06:00–23:00 and does not restrict bookings. Cancelled reservations are hidden by default; the Show cancelled toggle resets on each fresh calendar opening. Remember the selected unit per user and browser/device in local storage.

This replaces the multi-unit combined timeline and side-by-side overlap presentation from DEC-037. Cross-unit overlaps are no longer a calendar layout concern because only one unit is displayed at a time; same-unit conflicts remain governed by availability rules.

### DEC-060 — Global Cleaning checklist snapshots
- **Date:** 2026-12-27
- **Status:** Superseded by DEC-061
- **Related feature:** CLN

Managers maintain one globally configured, ordered Cleaning checklist. Each item has a title, instructions and a reference photograph, and every item requires a completion photo. A Cleaning workflow snapshots the checklist definition, order and reference-photo versions when the workflow starts. Later edits to the global checklist affect new workflows only; existing workflows retain their original snapshot.

Staff align the live device-camera preview with the item's reference photograph, displayed as an adjustable semi-transparent overlay. The overlay is not part of the captured photograph. Photos are captured using the device camera only; selecting existing files is not supported. Staff may save incomplete progress and resume later. Initial submission requires a photo for every item; correction resubmission requires a new photo only for the steps identified by the latest correction review. Earlier submitted photos and review snapshots remain immutable.

### DEC-061 — Facility-specific Cleaning checklists and Settings workspace
- **Date:** 2026-12-27
- **Status:** Accepted
- **Related features:** FAC, CLN, USR

Each facility has its own independent, ordered Cleaning checklist. Administrators and Rental Managers manage it from that facility's details page under Settings. A checklist step contains only a required title and a required reference photograph; instructions and descriptions are not part of the step. Every step requires a completion photograph. Managers can add, edit, remove and reorder steps. Checklists are not copied between facilities.

A Cleaning workflow snapshots its facility's checklist, including order, titles and reference-photo content. A checklist change applies only to new workflows. Before a facility checklist is changed, workflows must be initialized for all existing Cleaning reservations belonging to that facility using the current checklist. Existing workflow and review snapshots remain unchanged.

Settings is a dedicated workspace with category navigation beside the selected category on desktop. On mobile, it presents a category list and opens each category as a separate page with a back link. Categories have their own URLs. Personal account details, password changes and individual preferences remain separate under Profile. Implement only categories with available functionality; do not add empty placeholders.

### DEC-062 — Cleaning workflow relationships and review controller boundary
- **Date:** 2027-01-01
- **Status:** Accepted
- **Related feature:** CLN
- **Related architecture:** ARCHITECTURE.md

A Cleaning workflow retains its Reservation and Facility identifiers and exposes navigation references to the corresponding domain entities. Persistence operations that return workflows for a use case must populate the related references required by that use case. Load or resolve related entities as part of the repository operation rather than issuing individual lookups from the application or presentation layer. Do not rely on EF Core lazy-loading proxies; the eventual EF Core implementation should eagerly load or project the required relationships. Do not load unrelated data for operations that do not need it.

Keep cleaning task execution and manager review as separate presentation responsibilities. `CleaningController` owns staff task execution, while `CleaningReviewController` owns the manager review queue, review details and approval/correction decisions. Apply the manager authorization policy at the review controller boundary.
