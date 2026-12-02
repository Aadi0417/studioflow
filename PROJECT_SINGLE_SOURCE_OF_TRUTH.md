# StudioFlow — Project Single Source of Truth

**Purpose:** a self-contained technical knowledge base for the current implementation of **StudioFlow — Creator Studio Operations and Management System**. It supports a later accurate academic report; it is not that report. It reflects source and configuration inspected on 2026-12-01 (Asia/Kolkata).

## Evidence and interpretation rules

- “Implemented” means there is an active code path in the current source. It does not imply that the feature was manually exercised during this investigation.
- “Documented test result” means a result stated in the repository's `docs/test-evidence.md`; it has not been freshly rerun for this handover.
- Paths below are repository-relative. Source code is authoritative for current behavior; README/setup/demo documents describe intent and setup; SQL documents an alternate/manual schema path.
- StudioFlow is the sole product identity used throughout this document. Source lookup references are collected separately in the traceability appendix.

## 1. Project overview

### Identity, purpose, and problem

StudioFlow coordinates day-to-day use of creator studios: podcast booths, audio rooms, video stages, editing rooms, and livestream spaces. It centralizes room availability, creator/team session records, timed charges, payment records, receipts, history, reporting, user administration, maintenance, and audit activity in a desktop application (`README.md`, the Avalonia main window). The operational problem it addresses is fragmented room scheduling and session/payment record keeping; the code supports a single facility with manually entered creator or team names.

The project is motivated by the coordination work required to keep studio availability, on-demand studio sessions, time-based charges, settlement records, staffing, and operational reporting accurate and visible. The current implementation is scoped to one facility and its internal staff workflows.

### Objectives and users

- Provide operators (“Studio Host”) with login, a live room map, session start/allocation, session close/billing, payment-method recording, and receipt display.
- Provide administrators (“Studio Manager”) with all operator capabilities plus account, room/maintenance, and pricing administration and audit-log visibility.
- Provide searchable creator/team session history, recent transactions, operational metrics, and CSV exports.
- Preserve records in MySQL through EF Core and seed a usable demonstration workspace on first database initialization.

### Scope and boundaries

Included in current source: one local desktop client; MySQL-backed persistence; local authentication and roles; manually entered creator/team names; three studio categories (`Podcast`, `Audio`, `Video`); room allocation; hourly billing with grace and a daily cap; recording cash/UPI/card as payment methods; in-app receipt display; CSV export; no gateway, sensor, reservation, public customer app, or cloud integration is present. A payment record means staff recorded a settlement method and amount; it does not mean money was processed by a payment provider.

The README describes a printable receipt, but the source implements an in-app receipt view only: no print API, PDF generation, or receipt-file export was found. The README's “searches creator history” is exact-name lookup in the history view, not a partial/fuzzy history search.

## 2. Current architecture

### Architectural style

StudioFlow is a layered .NET desktop application with an MVVM-style UI. The presentation layer is Avalonia XAML plus view models (CommunityToolkit.Mvvm); Core holds entities, DTOs, enums, and service interfaces; Services contains domain/use-case operations; Data contains the EF Core context, schema mapping, factory, and seed initializer; MySQL is the intended durable store. This is a practical layered design, not strict domain-driven design: several view models query EF Core directly, bypassing service abstractions.

```mermaid
flowchart LR
  U[Operator / Administrator] --> V[Views: Avalonia .axaml]
  V <--> VM[ViewModels: ObservableObject + RelayCommand]
  VM --> I[Core service interfaces / DTOs / entities]
  VM -->|some screens query EF directly| DB[StudioFlow data context]
  I --> S[Services]
  S --> DB
  DB --> EF[EF Core 9 + Pomelo MySQL provider]
  EF --> MYSQL[(MySQL studioflow_db)]
  APP[App startup + DI] --> VM
  APP --> S
  APP --> DB
```

### Project dependency map

```mermaid
flowchart TD
  App[StudioFlow Desktop Application] --> Core[StudioFlow Core Model]
  App --> Data[StudioFlow Data Access]
  App --> Services[StudioFlow Services]
  Services --> Core
  Services --> Data
  Data --> Core
  Tests[StudioFlow Automated Tests] --> Core
  Tests --> Data
  Tests --> Services
```

Core has no package references. Data references Core and EF Core/configuration/MySQL packages. Services references Core and Data. App composes Avalonia, DI, Core, Data, and Services. Tests exercise Core/Data/Services with xUnit and EF InMemory.

### Startup and execution

1. `Program.Main` builds and starts an Avalonia classic desktop lifetime (the desktop entry point).
2. `App.Initialize` loads `App.axaml`; `App.OnFrameworkInitializationCompleted` creates a `ServiceCollection`, calls `ConfigureServices`, and builds the root provider (the application startup class).
3. The app resolves singleton `MainViewModel`, creates `MainWindow`, and binds it to the view model. `MainViewModel` starts on the login screen.
4. In parallel via `Task.Run`, startup creates a scope and calls `DbInitializer.SeedAsync`. Initialization exceptions are written to console as `DB Init info: ...`; they are not shown as a startup dialog or represented as an explicit readiness state.
5. Login uses a scoped `AuthenticationService`; successful authentication sets its `CurrentUser` and invokes a callback to `MainViewModel`, which marks the UI authenticated and navigates to Live Operations.
6. Navigation replaces `CurrentContent` with a new transient view model. `ViewLocator` maps view model types to view controls; the window's `ContentControl` displays the matching view.
7. User actions invoke generated RelayCommands. View models validate/coordinate UI state and call service interfaces or EF Core directly. Services query/update the same scoped EF Core DbContext and persist with `SaveChangesAsync`.

### Dependency injection lifetimes

In `App.ConfigureServices`: `IPasswordHasher` is singleton; audit/auth/billing/allocation/session/reporting services are scoped; `MainViewModel` is singleton; each page view model is transient. Factory delegates for each view model are singleton and resolve the registered transient from the root provider. The root provider is retained statically as `App.ServiceProvider`; shutdown/disposal of that provider is not explicitly wired. A caveat is that the singleton main view model and resolved view models use scoped services through factory resolution from the root provider; this effectively retains scoped instances for the root scope and is not a clean per-navigation/per-operation scope design.

## 3. Technology stack and versions

Versions below are from `.csproj` package references and target frameworks, not inferred from machine installations.

| Technology | Version/configuration | Use in this project |
|---|---|---|
| C# / .NET | Target `net10.0`; nullable enabled; implicit usings in Core/Data/Services/Tests | Application and library code/runtime target. A .NET 10 SDK is required by current guides. |
| Avalonia UI | 12.1.4 (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`) | Cross-platform desktop controls, application/window lifetime, XAML views and Fluent styling. `App.axaml` requests dark theme. |
| Avalonia Inter font | 12.1.4 | Font integration; app also styles text to prefer Inter/system fonts. |
| Avalonia diagnostics support | 2.2.3 | Diagnostic package included for Debug; excluded/private for non-Debug by project conditions. |
| CommunityToolkit.Mvvm | 8.4.2 | `[ObservableProperty]`, `[RelayCommand]`, `ObservableObject` generation in view models. |
| Microsoft.Extensions.Configuration* | 9.0.2 | JSON and environment configuration in app/data. |
| Microsoft.Extensions.DependencyInjection | 9.0.2 | Service and view-model composition in app startup. |
| Entity Framework Core | 9.0.2 | ORM, change tracking, async LINQ, relational mappings. Target runtime is .NET 10 while EF package major is 9. |
| EF Core InMemory | 9.0.2 | Test database provider and referenced by Data as an available provider. |
| Pomelo.EntityFrameworkCore.MySql | `9.0.0-preview.2.efcore.9.0.0` | EF Core MySQL provider. The app supplies MySQL server version 8.0.36; the standalone factory attempts server auto-detection. |
| xUnit | 2.9.3 | Test attributes/assertions. |
| Microsoft.NET.Test.Sdk | 17.14.1 | Test execution integration. |
| xunit.runner.visualstudio | 3.1.4 | IDE/test host adapter. |
| coverlet.collector | 6.0.4 | Coverage collection package; no coverage result is documented here. |
| MySQL | Version not pinned in repository | Relational durable store; configured database name `studioflow_db`. README says local MySQL. |
| IDE/tooling | Not pinned | README/spec mention editors, but no IDE-specific project dependency or deployment workflow is defined. |

No chart, PDF, payment-provider, printing, migration, or deployment packages were found in the active project references. Reporting is implemented as in-app metrics and CSV text; receipt rendering is Avalonia UI.

## 4. Repository structure and significant files

```text
Repository root
├── solution file                         Four application/library projects plus tests
├── README.md                             StudioFlow summary, setup, and demo accounts
├── .env.example                          Environment-variable example; not wired to startup
├── .gitignore                            .NET/build/IDE/local-config exclusions
├── database/                             Manual MySQL schema and seed ownership note
├── docs/                                 Setup, demo, and test-evidence guides
├── src/
│   ├── Application layer/                Avalonia desktop presentation/composition root
│   │   ├── app settings, manifest, icon   Startup configuration and app asset
│   │   ├── ViewModels/                    UI state, commands, queries, service calls
│   │   └── Views/                         XAML view definitions and minimal code-behind
│   ├── Core layer/                        Entities, DTOs, enums, interfaces
│   ├── Data layer/                        EF Core context, mapping, factory, initializer
│   └── Services layer/                    Authentication, allocation, session, billing, reports, audit
└── tests/                                 xUnit project and test files
```

This is a logical component tree; exact on-disk project and file paths are listed in Section 17. The application layer contains empty `Models`, `Controls`, and `Converters` folders; the data layer contains an empty `Configurations` folder. `bin/` and `obj/` folders are generated build/restore artifacts. `.DS_Store` files are OS metadata. No EF migrations directory, separate schema-migration project, CI workflow, deployment script, or screenshot folder is present.


### App views and view models

| View | View model | Screen responsibilities |
|---|---|---|
| `Views/LoginView.axaml` | `LoginViewModel` | Branding, username/password, error, standard login and Manager/Studio Host demo buttons. |
| `Views/MainWindow.axaml` | `MainViewModel` | Authenticated shell, sidebar, navigation, current title/user/role/logout, current content. |
| `Views/LiveOperationsView.axaml` | `LiveOperationsViewModel` | Room map/list, filters/search, selected-room details, active sessions, start/settle overlays, receipt, admin maintenance action. |
| `Views/DashboardView.axaml` | `DashboardViewModel` | Greeting, KPI cards, revenue chart, recent payments/activity. |
| `Views/TransactionsView.axaml` | `TransactionsViewModel` | Payment search/list (top 50) and receipt overlay. |
| `Views/CreatorHistoryView.axaml` | `CreatorHistoryViewModel` | Exact creator/team search and session history list. |
| `Views/AdminManagementView.axaml` | `AdminManagementViewModel` | Tabs for accounts, rooms, rates, audit logs. |
| `Views/AnalyticsView.axaml` | `AnalyticsViewModel` | Metrics summary and transaction/session CSV export controls. |

Each corresponding `.axaml.cs` code-behind is a minimal partial `UserControl` constructor that calls `InitializeComponent`; the MainWindow code-behind is similarly minimal. UI behavior lives in view models. `ViewLocator` returns a matching view for each recognized VM and a “Not Found” `TextBlock` for unknown VM types. `Match` accepts any `ObservableObject`.

## 5. Core domain model and object-oriented design

### Entities (`Core layer/Entities/Entities.cs`)

All entities are public mutable classes with public properties and default values; none is sealed, and no inheritance hierarchy is used for domain entities.

- `User`: `UserId`, `Username`, `PasswordHash`, `DisplayName`, `Role`, `IsActive`, UTC-default `CreatedAt`, optional `LastLoginAt`. Used by auth, session attribution, rate creation, payments, and audit.
- `StudioRoom`: `RoomId`, unique `RoomCode`, `ZoneName`, `StudioType`, `OperationalStatus`, `DisplayOrder`, optional `Notes`, UTC-default `CreatedAt`. Allocation and live floor use it.
- `StudioClient`: `ClientId`, unique `ClientName`, `StudioType`, optional `Notes`, `CreatedAt`, `UpdatedAt`. Represents a creator/team identity reused across sessions.
- `StudioSession`: `SessionId`, `ClientId`/`StudioClient`, `RoomId`/`Room`, `StartedAt`, optional `EndedAt`, `SessionStatus`, optional `RateSnapshot`, `CalculatedCharge`, `CreatedByUserId`/`CreatedByUser`, optional `ClosedByUserId`/`ClosedByUser`, `CreatedAt`.
- `StudioRate`: `RateId`, `StudioType`, `FirstHourRate`, `AdditionalHourRate`, `GraceMinutes`, optional `DailyMaximum`, `PartialHourPolicy`, `EffectiveFrom`, `IsActive`, `CreatedByUserId`/`CreatedByUser`.
- `Payment`: `PaymentId`, unique transaction code, `SessionId`/`Session`, `Amount`, method/status, optional `PaidAt`, `RecordedByUserId`/`RecordedByUser`, optional `Notes`.
- `AuditLog`: `AuditLogId`, optional `UserId`/`User`, action/entity type/optional entity ID, UTC-default occurrence time, summary, optional before/after JSON string.

Navigation references are represented in entities; inverse collections are not defined. EF relationships are configured with `.WithMany()` and no collection navigation.

### DTOs (`Core layer/DTOs/DTOs.cs`)

- `LoginResult`: success/error and optional identity/role information.
- `RoomAllocationRecommendation`: availability, optional room identifiers/code/zone, studio type, message.
- `BillingBreakdown`: session/client/studio/room/times, duration/grace status, billable hours, rate components, subtotal, optional cap, cap discount, total, JSON snapshot.
- `PaymentReceiptDto`: facility, transaction/session/client/studio/room, times/duration, amount/method/payment time/operator/footer.
- `DashboardMetricsDto`: total/usable/occupied/available/maintenance room counts, utilization, active/completed sessions, today's revenue, average duration, peak hour, most-used room.
- `FacilitySettings`: facility name, occupancy threshold, receipt footer. Defaults are present, but current UI and startup do not bind/load this class from `appsettings.json`.

### Enums (`Core layer/Enums/Enums.cs`)

`UserRole` = Operator/Administrator; `StudioType` = Podcast/Audio/Video; `RoomStatus` = Available/Occupied/Maintenance; `SessionStatus` = Active/Completed/Cancelled; `PaymentMethod` = Cash/UPI/Card; `PaymentStatus` = Paid/Voided/Failed; `PartialHourPolicy` = StartedHour/ProRata. EF stores these as strings. `Cancelled`, `Voided`, `Failed`, and `ProRata` are representable, but no current workflow implements cancellation, payment void/failure handling, or pro-rata billing.

### Interfaces (`Core layer/Interfaces/IServices.cs`)

`IPasswordHasher`, `IAuthenticationService`, `IStudioRoomAllocationService`, `IBillingService`, `IStudioSessionService`, `IAuditLogService`, and `IReportingService` define abstractions consumed by services and selected view models. The session-service contract exposes a start-session operation, billing preparation/settlement, and active-session retrieval. Its exact source-level parameter identifiers are documented only in Section 17; the implementation semantics are creator/team name, studio type, room ID, and client-name filter.

### Class and method catalog (active source)

The following catalog complements the workflow explanations and gives a direct source-navigation index. Generated CommunityToolkit members (observable properties and `*Command` properties) are not handwritten; they are generated from the attributes shown in the view-model source.

| Type | Principal state / dependencies | Important methods and role |
|---|---|---|
| `Program` (`App/Program.cs`) | None | `Main(args)` starts classic desktop lifetime; `BuildAvaloniaApp()` configures platform detection, Debug developer tools, Inter font, trace logging. |
| `App` (`App.axaml.cs`) | Static `ServiceProvider` | `Initialize()` loads XAML; `OnFrameworkInitializationCompleted()` builds DI, creates window, starts background DB seed; `ConfigureServices()` loads settings, configures EF, registers services/VM factories. |
| `ViewLocator` | None | `Build(object?)` maps recognized VMs to views/fallback text; `Match(object?)` matches `ObservableObject`. |
| `ViewModelBase` | Inherits `ObservableObject` | Common notification base. |
| `MainViewModel` | Auth service and seven VM factories; `CurrentContent`, auth/user/title state | Constructor calls `ShowLogin`; `ShowLogin`, `OnLoginSuccess`; `NavigateLiveOps`, `NavigateDashboard`, `NavigateTransactions`, `NavigateHistory`, `NavigateAnalytics`, `NavigateAdmin`; `Logout`. Navigation methods set current VM/title and trigger loads. |
| `LoginViewModel` | Auth service, callback; username/password/error/loading | `SetLoginCallback`; `SetAdminDemoAsync`, `SetOperatorDemoAsync`, private `LoginDemoAsync`; `LoginAsync`. Commands report errors and invoke success callback. |
| `RoomDisplayItem` | Room fields and observable status/client/time/session ID | `StatusBadgeColor` and `StudioTypeLabel` computed display values; no persistence behavior. |
| `LiveOperationsViewModel` | DbContext, session/allocation/auth services; rooms/filter/active session and modal state | `RefreshDataAsync`; private `ApplyRoomFilter`; `SelectRoom`; `OpenEntryModalAsync`, `CloseEntryModal`; `CloseExitModal`; `UpdateEntryRecommendationAsync`; `ConfirmEntryAsync`; `OpenExitModal`; `CalculateExitBillingAsync`; `ConfirmPaymentAndExitAsync`; `CloseReceiptModal`; `ToggleSelectedRoomMaintenanceAsync`. |
| `DashboardViewModel` | Reporting service, DbContext, auth; metrics, recent items, weekly revenue | `LoadMetricsAsync`; computed `TodayLabel`, `Greeting`, `DisplayName`; nested `RevenueChartItem` carries chart labels/amount/height/today marker. |
| `TransactionsViewModel` | DbContext; transaction search, selected receipt/open state | `LoadTransactionsAsync`, `ViewReceipt(Payment?)`, `CloseReceipt`. |
| `CreatorHistoryViewModel` | DbContext; search/client/sessions/message | `SearchHistoryAsync`. |
| `AdminManagementViewModel` | DbContext, password hasher, audit/auth; user/room/rate/audit form collections | `LoadAllDataAsync`, `CreateUserAsync`, `ToggleUserStatusAsync`, `CreateRoomAsync`, `ToggleRoomMaintenanceAsync`, `CreateRateScheduleAsync`; `IsAdmin` gates commands in this VM. |
| EF Core DbContext | EF options; seven `DbSet` properties | `OnModelCreating(ModelBuilder)` configures keys, indexes, value conversions, precision, constraints, FKs, and delete behavior. |
| `DbContextFactory` (static) | Configuration from current directory/environment | `CreateDbContext(string[]?)` resolves connection and auto-detects server; not referenced by active composition path. |
| `DbInitializer` (static) | Context argument | `HashPassword(string)` seed-compatible hash; `SeedAsync(context)` ensures and seeds; private `CreateRate`, `Room`, `DemoPayment` factories. |
| `AuthenticationService` | Context, hasher, audit; `CurrentUser` | `LoginAsync`, `LoginDemoAsync`, private `CompleteLoginAsync`, `Logout`, `IsInRole`. |
| `PasswordHasher` | Static fixed salt constant | `HashPassword`, `VerifyPassword` (fixed-time equality). |
| `AuditLogService` | Context | `LogAsync`, best-effort persistence with swallowed exceptions. |
| `StudioRoomAllocationService` | Context | `RecommendRoomAsync` chooses first eligible room in configured order. |
| `BillingService` | Stateless | `CalculateCharge` validates and returns the billing breakdown/snapshot. |
| `StudioSessionService` | Context, allocation, billing, audit | Static `NormalizeClientName`; `StartSessionAsync`; `PrepareSessionBillingAsync`; `CompleteSessionAndPayAsync`; `GetActiveSessionsAsync`. |
| `ReportingService` | Context | `GetDashboardMetricsAsync`; `ExportTransactionsToCsvAsync`; `ExportSessionsToCsvAsync`; private `EscapeCsv`. |
| Core entity/DTO classes | As detailed above | Data carriers; no explicit constructors beyond implicit defaults and property initializers. |

The seven service interfaces are defined in `Core/Interfaces/IServices.cs`; their method signatures are listed in Sections 5 and 6 and implemented by the corresponding `Services` classes. View code-behind types (`LoginView`, `MainWindow`, `DashboardView`, `LiveOperationsView`, `TransactionsView`, `CreatorHistoryView`, `AdminManagementView`, `AnalyticsView`) only initialize their generated XAML components.

### OOP concepts evidenced in code

- **Classes/objects and encapsulation:** entities and service/view-model classes hold state and behavior; services hide EF query/update steps behind methods. Entity properties remain publicly mutable, so encapsulation is conventional rather than strongly enforced.
- **Abstraction/interfaces:** service implementations implement Core interfaces; consumers such as `MainViewModel`, `StudioSessionService`, and `LoginViewModel` accept interfaces for authentication, billing, reporting, allocation, hashing, and audit.
- **Inheritance:** `ViewModelBase : ObservableObject`; all page VMs derive from `ViewModelBase`. `RoomDisplayItem : ObservableObject`. No domain inheritance or overriding-based hierarchy appears.
- **Polymorphism:** `ViewLocator.Build` pattern-matches VM runtime types to construct specific controls; DI resolves interface implementations. No notable custom virtual-method polymorphism is used.
- **Collections:** view models expose `ObservableCollection<T>` for rooms, payments, sessions, logs, rates, users, filters, and chart items; LINQ/EF queries use lists and `IEnumerable`.
- **Dependency injection:** constructor injection is used throughout service and VM classes; `App.ConfigureServices` registers concrete lifetimes and factories.
- **Exception handling:** methods validate and throw `ArgumentException`/`InvalidOperationException`; UI catches and presents selected failures. Some broad catches silently suppress errors (audit, refresh, dashboard), which improves continuity at the cost of observability.
- **Separation of concerns:** Core types, services, persistence, and UI are separate projects. Separation is incomplete because some VMs (live room data, admin, history, transactions, dashboard) directly use EF context.

## 6. Functional modules and workflows

### Authentication and roles

`AuthenticationService.LoginAsync` rejects blank credentials, normalizes username with trim/lowercase, loads a matching user, rejects missing/inactive users, verifies the hash, and calls `CompleteLoginAsync`. Completion updates `LastLoginAt`, saves, stores `CurrentUser`, logs `LOGIN_SUCCESS`, and returns identity/role. `LoginDemoAsync` performs username lookup and active-account check but deliberately bypasses password verification; the login view exposes these demo buttons. `Logout` calls `LogAsync` without awaiting it, then clears `CurrentUser`. Role checks are primarily UI/navigation guards; admin view-model command methods repeat `IsAdmin` checks. Operator restrictions are not uniformly enforced in service methods, so UI role concealment should not be described as a complete service-layer authorization boundary.

Passwords use PBKDF2-HMAC-SHA256, 10,000 iterations, 32-byte output and a fixed application-wide salt string in both `PasswordHasher` and `DbInitializer.HashPassword`. Verification uses fixed-time comparison. The salt is static, not per-user/random; this is a material security limitation. README contains demo plaintext credentials for seeded accounts; these are intentionally demo credentials and must not be treated as production credentials.

### Live operations: room inventory and allocation

`LiveOperationsViewModel.RefreshDataAsync` loads rooms ordered by display order/code and active sessions with client/room/operator. Each room is projected to `RoomDisplayItem`; maintenance is preserved, otherwise a matching active session makes it occupied, else available. It computes capacity/occupancy metrics and applies a status/type/search filter. Search matches room code, wing, or current client case-insensitively.

`StudioRoomAllocationService.RecommendRoomAsync(studioType)` loads rooms of the requested type whose operational status is Available, ordered by display order then room code; loads active-session room IDs; returns the first candidate not in use or a no-room message. This is deterministic preference ordering, not an optimization algorithm. It does not lock the room or use a transaction; concurrent starts can race.

Starting a session (`StudioSessionService.StartSessionAsync`):

1. Normalize creator/team name by trimming and collapsing whitespace.
2. Reject blank or fewer than three characters.
3. Reject an existing active session with case-insensitive name comparison.
4. If a preferred room ID exists, load and validate existence, type compatibility, `Available` status, and no active session; otherwise request a recommendation and load its room.
5. Find existing `StudioClient` case-insensitively; create one with name/type/notes or update its type and `UpdatedAt`.
6. Create active `StudioSession` with UTC start time and creating user; save.
7. Write `SESSION_START` audit event; reload and return the session with client, room, and creator.

The UI supplies preferred room only when the currently selected room is available and matches selected studio type; otherwise service allocation chooses the first eligible room. The selected-room logic means the interface can recommend a room independently and the service rechecks before creating the session, but the final check is not concurrency-safe at database transaction/constraint level.

### Session billing and settlement

`PrepareSessionBillingAsync` accepts numeric session ID first, otherwise normalizes a client name; it finds an active session with client and room, then selects the active rate for that client's studio type with newest `EffectiveFrom`. It calls `BillingService.CalculateCharge(session, rate, DateTime.UtcNow)`.

Billing logic in `BillingService.CalculateCharge`:

1. Null session/rate throws `ArgumentNullException`; exit before start throws `InvalidOperationException`.
2. Duration is `exitAt - StartedAt`; `totalMinutes` is ceiling of total minutes.
3. If `totalMinutes <= GraceMinutes`, mark grace, zero billable hours/subtotal/discount/total, and create a JSON snapshot marked `Grace Period Waived`.
4. Otherwise calculate `ceil(duration.TotalMinutes / 60)`, minimum one hour. Each started hour is charged in full. Subtotal = first-hour rate + `(hours - 1) * additional-hour rate`.
5. If positive daily maximum exists, compute `ceil(duration.TotalDays)` minimum one day and cap at `DailyMaximum * days`; record discount and final amount.
6. Serialize rate and calculation details into `RateSnapshotJson`.

`PartialHourPolicy` is included in the rate and serialized snapshot but the calculation always uses started hours. `ProRata` has no effect. The daily cap uses whole elapsed 24-hour spans rounded upward, not calendar-day boundaries. Rates are selected again at exit and are not pinned to session-start pricing, despite admin UI copy saying new prices apply to sessions started after publication. The completed session stores a snapshot only at settlement.

`CompleteSessionAndPayAsync` loads session/client/room, rejects missing and already-completed sessions, chooses current UTC exit time (clamped not earlier than start), reloads the current active rate, recalculates charge if a rate exists (otherwise falls back to the passed `amount`), marks session completed, saves charge/snapshot/closer, creates transaction code `TXN-yyyyMMddHHmmss-` plus 4 uppercase GUID hex characters, creates a `Paid` payment, then saves both together in one `SaveChangesAsync`; it logs settlement and returns receipt DTO. Although session+payment share a SaveChanges, there is no explicit database transaction or row lock around the read/recheck, so simultaneous retries/settlements are not protected by a unique session-payment constraint. Caller-provided amount is normally ignored when a rate is available; the service recomputes it. The `Cancelled` status is not excluded by the “already completed” condition, so a non-completed session ID could pass this check if one were created outside current flows.

The UI payment modal shows computed billing and offers Cash/UPI/Card; confirm calls settlement and opens receipt modal. The receipt lists transaction code, client, room, start/end, method, cashier, amount and footer. There is no payment network/API call.

### Administration

`AdminManagementViewModel` loads all users, rooms, rates, and latest 100 logs. Create user requires admin, username and password, normalizes username to lowercase, checks for duplicate, hashes password, persists role/display/active state, audits, clears form, reloads. It does not enforce a password-strength policy. User status toggle blocks self-deactivation and audits changes.

Room create requires admin and a nonblank unique code, uppercases it, defaults zone when blank, uses selected studio type, Available status, and `Rooms.Count + 1` display order; then saves/audits. Maintenance toggle prevents changes to an occupied room, toggles Maintenance/Available, saves and audits. Similar maintenance toggle exists in live operations but does not write an audit event.

Rate publication checks admin and validates first-hour > 0, additional-hour >= 0, grace 0–60, daily cap > 0. It deactivates currently active rates of that studio type, inserts a new StartedHour rate effective immediately and links creator user, saves and audits. It retains old schedules. No edit/delete, facility settings editor, or rate effective-date scheduling UI exists. UI model has no optional cap path despite entity allowing nullable cap.

### Dashboard, transaction history, creator history, reports

- `ReportingService.GetDashboardMetricsAsync` defaults to UTC date. It counts all configured rooms, excludes maintenance from usable capacity, counts active sessions as occupied, clamps available to zero, computes utilization rounded to one decimal. Completed sessions are selected by `EndedAt` within UTC day for count/average/most-used room. Paid payment amounts with `PaidAt` in UTC day form revenue. Peak hour groups session start hour and labels entry counts. Date parameter exists but the screen calls default date.
- `DashboardViewModel` combines metrics with latest five payments, latest five audit records, and 7 daily paid revenue totals from UTC date minus six days. The XAML provides KPI cards/chart/recent activity. `SelectedFilter` exists but has no effect in the current code. Failures are silently swallowed.
- `TransactionsViewModel.LoadTransactionsAsync` includes session/client/room/operator, optionally filters transaction code or client name using uppercase term with `Contains`, sorts newest, returns at most 50. `ViewReceipt` builds a DTO, but uses hardcoded facility title `StudioFlow Creator Studio Facility`, not configured settings, and displays the receipt overlay. It does not print.
- `CreatorHistoryViewModel.SearchHistoryAsync` requires a query, finds client using case-insensitive exact equality, then loads all sessions for client ordered newest with room/creator/closer. It is not a substring search.
- `ReportingService.ExportTransactionsToCsvAsync` exports transaction code, session/client/type/room/amount/method/status/time/operator in requested inclusive range. `ExportSessionsToCsvAsync` exports session/client/type/room/start/end/duration/status/charge/created-by/closed-by based on session start in range. CSV escaping quotes fields containing comma, quote, or LF and doubles embedded quotes. Export range is fixed by `AnalyticsViewModel` to current UTC minus 30 days through tomorrow UTC; files go to Desktop with timestamped names. No user date picker exists. Numeric/date formatting is not fully culture-invariant; CSV formula injection protection is absent.

### Audit module

`AuditLogService.LogAsync` constructs and saves a log with UTC timestamp and catches all exceptions, discarding them so audit failures do not interrupt business operations. Auth, session start/settlement, admin account/room/rate operations call it. Login logout logging is fire-and-forget. Live Operations maintenance toggle is not audited. Despite UI description “Append-Only”, no database policy prevents updates/deletes. `BeforeAfterJson` is modeled but current calls generally leave it null.

## 7. Database model and persistence

### ER diagram

```mermaid
erDiagram
  USERS ||--o{ STUDIO_RATES : creates
  USERS ||--o{ STUDIO_SESSIONS : opens
  USERS o|--o{ STUDIO_SESSIONS : closes
  USERS ||--o{ PAYMENTS : records
  USERS o|--o{ AUDIT_LOGS : attributed_to
  STUDIO_CLIENTS ||--o{ STUDIO_SESSIONS : has
  STUDIO_ROOMS ||--o{ STUDIO_SESSIONS : hosts
  STUDIO_SESSIONS ||--o{ PAYMENTS : settled_by
```

All relationships above are many-side child references; model does not enforce one payment per session. User attribution to audit is optional (`ON DELETE SET NULL`); most other foreign keys are restrictive.

### Tables and important fields

| Table | Primary key | Fields / constraints |
|---|---|---|
| `Users` | `UserId` int auto increment | `Username` unique varchar(50), `PasswordHash` varchar(255), `DisplayName` varchar(100), `Role` string enum, active flag, created/login times. |
| `StudioRooms` | `RoomId` | Unique `RoomCode` varchar(20), zone, type/status string enums, display order, notes, created time. |
| `StudioClients` | `ClientId` | Unique `ClientName` varchar(100), type string enum, notes, created/updated timestamps. |
| `StudioRates` | `RateId` | Type, first/additional DECIMAL(10,2), grace int, nullable daily maximum DECIMAL(10,2), policy string enum, effective time, active, required creator user FK. No uniqueness constraint limiting one active rate per type. |
| `StudioSessions` | `SessionId` | Required client/room/opening-user FKs, optional closing-user FK, start/end, status string enum, snapshot text, charge DECIMAL(10,2), created time. Indexes on status/start/end. |
| `Payments` | `PaymentId` | Unique transaction code, required session and recording-user FKs, amount DECIMAL(10,2), method/status string enums, paid time, notes. SQL adds PaidAt index; EF configuration code does not explicitly add it. |
| `AuditLogs` | `AuditLogId` | Optional user FK, action/entity type/id, occurrence time, summary, before/after text. OccurredAt index. User deletion sets FK null. |

The EF Core model-creation method configures primary keys, string enum conversions/lengths, unique username/room code/client name/transaction code indexes, money precision, max lengths, selected indexes, foreign keys, and delete behavior (`Restrict` for operational records, `SetNull` for audit user). There are no explicit one-to-one or many-to-many relationships. Session `ClientId`/`RoomId` and user FKs are not independently indexed in EF configuration or SQL beyond provider/PK behavior.

### Initialization and schema

`DbInitializer.SeedAsync` calls `EnsureCreatedAsync` (creates schema if absent; this is not migrations and does not evolve an existing schema). It seeds only when relevant tables are empty: admin/operator accounts if Users empty; rates if StudioRates empty; rooms if StudioRooms empty; demo clients/sessions/payments if StudioSessions empty; initial audit event if AuditLogs empty. It seeds 12 rooms (3 Podcast, 3 Audio, 3 Video, plus 2 post-production and 1 livestream categorized Audio/Video), three rates (Podcast ₹900/₹450/cap ₹5000; Audio ₹1200/₹600/cap ₹7000; Video ₹1800/₹900/cap ₹10000), 10-minute grace and StartedHour policy. It seeds three completed demonstration sessions and payments and one active demo session. Seed sessions/payments are tied to admin. Partial/manual data can therefore lead to incomplete seed groups because each group has its own empty-table guard.

`database/schema.sql` is a manual MySQL DDL equivalent with `CREATE DATABASE studioflow_db`, utf8mb4, InnoDB, matching seven tables and FKs. `database/seed.sql` only says that `DbInitializer` performs seeding; it does not insert data. No migrations exist.

### Configuration and data access caveats

App startup reads `appsettings.json` from the application output directory if present, otherwise from the application project folder, then environment variables; explicit `STUDIOFLOW_DB_CONNECTION` overrides configured `ConnectionStrings:DefaultConnection`, with a fallback string. `appsettings.json` names local `studioflow_db`, root user, blank password. Replace with appropriate local credentials; do not commit secrets. The included `.env.example` variable names are not read by current app code; use `STUDIOFLOW_DB_CONNECTION` or the JSON configuration key.

The app configures Pomelo with fixed MySQL 8.0.36. A `try/catch` around `options.UseMySql` does not itself detect database connectivity failures (connection is normally attempted during operations); thus the apparent InMemory fallback should not be assumed to activate when MySQL is unavailable. `DbContextFactory` is not referenced by active app/services/tests; it reads `appsettings.json` from current directory and calls `ServerVersion.AutoDetect`, which requires a reachable server and has no InMemory fallback.

## 8. UI workflow and application screens

1. **Login:** two-column StudioFlow brand/product panel and credential card; username/password fields, login action, error message, demo Manager and Studio Host shortcuts. Username and password view-model defaults are `admin` and `Admin@123`. Login view includes branding copy; no screenshot asset is present in the repository.
2. **Authenticated shell:** fixed sidebar navigation: Studio floor, Overview, Payments & receipts, Creator history, Reports & exports, plus admin-only Studio settings. Header shows current section, facility/demo labels; bottom shows current user/role and logout.
3. **Studio floor:** status counts and utilization, search/filter, room cards with type/status/client/wing, selected-room details, active session list. Start session overlay asks team name and studio type, shows allocation recommendation, then starts session. Settle overlay accepts active session ID/team, calculates billing, selects Cash/UPI/Card and confirms. Success displays receipt overlay. Admin maintenance toggle is shown conditionally.
4. **Overview:** today's revenue, active sessions, sessions completed, utilization, room readiness, 7-day revenue visual, recent payments and activity. Some labels/data semantics derive from UTC reporting.
5. **Payments & receipts:** search transactions/client, up to 50 payment rows, receipt action to show detailed in-app receipt.
6. **Creator history:** exact-name lookup, status, room, start/end, charge for all matching client's sessions.
7. **Reports & exports:** summary indicators and two buttons to write transaction/session CSVs to Desktop for fixed last-30-day window. Export errors/success paths are shown in a message.
8. **Studio settings (admin):** tabs for staff accounts, rooms, rates, audit logs. Feedback is a status message. Some UI wording is aspirational (e.g. “append-only”; UI is not itself enforcement).

No screenshots of the running StudioFlow application are committed, so no verified runtime screenshots are available in the repository.

## 9. Algorithms and pseudocode

### Compatible room choice

```text
candidates = rooms where type == requestedType and operationalStatus == Available
sort candidates by DisplayOrder, then RoomCode
activeRoomIds = room IDs from sessions with status Active
return first candidate whose ID is not in activeRoomIds
if none: return unavailable recommendation
```

### Session start

```text
name = trim and collapse whitespace(input)
require name length >= 3
reject if same name (case-insensitive) has Active session
room = validate preferred room (exists, compatible, Available, no Active session)
       OR select first compatible available recommendation
find/create client by case-insensitive name; update its studio type if found
create Active session with UTC start and operator ID
save; audit; reload session navigation data; return
```

### Charge calculation

```text
require exit >= start
duration = exit - start
if ceil(duration in minutes) <= graceMinutes: total = 0
else:
    hours = max(1, ceil(duration in minutes / 60))
    subtotal = firstHourRate + (hours - 1) * additionalHourRate
    billableDays = max(1, ceil(duration in days))
    cap = dailyMaximum * billableDays, if positive dailyMaximum exists
    total = min(subtotal, cap), otherwise subtotal
return detail DTO and serialized rate/calculation snapshot
```

### Dashboard values

```text
usable = room count - maintenance room count
occupied = active session count
available = max(0, usable - occupied)
utilization = usable > 0 ? round(occupied / usable * 100, 1) : 0
completedToday = Completed sessions whose EndedAt falls in UTC day
revenueToday = sum Amount of Paid payments whose PaidAt falls in UTC day
averageDuration = mean of completed session elapsed durations
peakHour = most frequent StartedAt hour among sessions started in UTC day
mostUsedRoom = room with most completedToday sessions
```

## 10. Error handling, consistency, and security

- Required name and numeric/string validation is mostly in services/view models. Database unique/FK constraints provide additional integrity for selected fields.
- `StudioSessionService` and `BillingService` use exceptions for rejected operations; entry/exit UI catches and displays messages.
- `RefreshDataAsync`, dashboard load, and audit logging use broad catches that suppress details. Startup logs DB initialization exception to console. There is no structured logging framework or user-facing DB-unavailable state.
- Login success audit and writes are independent operations; audit failure is swallowed. Settlement persists session and payment in one EF save, but no explicit transaction/retry/idempotency mechanism is defined.
- Fixed global salt and demo credentials are unsuitable for production security. No lockout, rate limit, password reset, per-user salts, or secret store is present.
- Input access is local desktop; no API authorization layer exists. Admin checks live mostly in view models/navigation, not every service method.
- Date values are generally written using `DateTime.UtcNow`, but persisted columns are `DATETIME` and do not encode timezone. UI greetings use local `DateTime.Now`, while metrics and exports use UTC. The reports can shift calendar-day boundaries versus facility-local expectations.

## 11. Tests and verification evidence

Test framework is xUnit 2.9.3 with Microsoft.NET.Test.Sdk, Visual Studio runner, EF InMemory provider. Test project has 14 `[Fact]` methods by static source count:

- `BillingServiceTests`: grace zero, first billable hour, 3h15m rounding, daily cap, exit-before-entry exception.
- `BusinessRuleTests`: name whitespace normalization; duplicate active team rejection; incompatible room rejection; maintenance room rejection; repeat settlement rejection; deactivated account login rejection.
- `DatabaseInitializationTests`: accounts, roles, rates, 12 rooms, representative types, and repeat seeding behavior.
- `SmokeTest.TestServerVersion`: calls MySQL `ServerVersion.AutoDetect` against a local database name that differs from the configured StudioFlow database; this is environment-dependent.
- `UnitTest1.Test1`: empty test body; it asserts no behavior.

`docs/test-evidence.md` reports 14 passed / 0 failed and a successful full build with four Avalonia Watermark deprecation warnings. This repository-authored evidence has no attached run log/date/commit and was not independently reproduced for this SSOT. No tests/build were run during this investigation. The standalone server-version check targets a local database name different from current configuration. Static source inspection confirms 14 `[Fact]` methods, including an empty placeholder test.

Coverage gaps visible from test source: no UI automation/manual evidence, no CSV correctness tests, no allocation concurrency test, no settlement transaction/parallel retry test, no export encoding/formula safety tests, no service-level role enforcement test for admin mutations, no local-time boundary tests, no test of DB failure behavior or receipt printing (which is absent).

## 12. Setup, configuration, build, and execution

### Prerequisites

- .NET 10 SDK (target framework in all project files).
- Reachable MySQL server compatible with Pomelo configuration; default database `studioflow_db` and `root`/blank-password connection are demonstration defaults only.
- Desktop OS/runtime supported by Avalonia. Cross-platform build/runtime has not been verified in the current evidence; `OutputType` is `WinExe` despite Avalonia usage, and target OS behavior should be checked on the intended submission machine.

### Configure

Edit `appsettings.json` or set `STUDIOFLOW_DB_CONNECTION` to a suitable connection string. Keep production credentials out of source control. The included `.env.example` variable names do not match the application’s supported override and are not wired into startup.

At first launch, background initialization calls `EnsureCreatedAsync` and seed logic. Alternatively run `database/schema.sql` manually to create tables; the app initializer seeds sample accounts/rooms/rates/history. `database/seed.sql` does not itself seed records.

### Commands from repository root

```bash
dotnet restore
dotnet build
dotnet run --project src/*App/*.csproj
dotnet test tests/*Tests/*.csproj
```

The run and test commands are documented in README/setup instructions; restore and build commands are standard .NET solution commands. In the shell patterns above, the app and test project each resolve to one project in the current workspace. No publish/deployment command, installer, container, or CI pipeline is included.

Seeded login accounts: `admin` / `Admin@123` (Studio Manager / Administrator) and `operator` / `Operator@123` (Studio Host / Operator). Demo sign-in buttons bypass password verification and should be restricted/removed for production.

## 13. Project status and implementation limitations

### Implemented in current source

- Avalonia desktop login, authenticated navigation shell, MVVM page flow.
- Admin/operator account roles, password hashing, demo sign-in.
- Seeded MySQL schema creation and initial data via EF `EnsureCreated`.
- Room inventory/status, compatible recommendation, active-session tracking.
- Creator/team session start and end, billing, payment record, receipt DTO/UI.
- Account/room/rate admin controls, room maintenance, audit record writes.
- Creator history, transaction search/receipt display, dashboard metrics/recent items, CSV output.
- xUnit tests for key billing, session business rules, auth inactive user, and seed initialization.

### Partial, inconsistent, or unverified

- MySQL is the documented runtime store; fallback to InMemory in app options is not a dependable connectivity fallback.
- Admin UI role guards exist; equivalent authorization is not systematically enforced in services.
- Rates have `EffectiveFrom` and active history, but sessions use the newest active rate at exit, not a frozen start-time rate as UI implies.
- Rate policy enum offers ProRata but billing ignores it; no cap-null option in admin form.
- Facility settings exist in JSON/DTO but are not bound; hardcoded facility names/footer are used in receipts.
- “Printable” receipt is only an in-app overlay.
- Audit log is best-effort and not technically append-only; selected mutations are not audited.
- Dashboard/report dates use UTC while UI labels use local time; no explicit facility timezone setting.
- Database schema initialization is `EnsureCreated`, not migrations; it will not upgrade existing schema.
- CSV range is fixed, no date filter UI, and export has no spreadsheet formula-injection mitigation.
- Historical test/build evidence is documented but not freshly verified for this workspace snapshot; UI and target OS behavior have no recorded manual verification.

### Planned/unimplemented or absent

There is no formal roadmap in source. Realistic extensions include richer report filtering, PDF/print output, facility-settings editing, concurrency-safe allocation/settlement, schema versioning, production-grade authentication/secrets, and deployment packaging. These are proposals, not existing features. Other possible extensions include room reservations, creator self-service, real payment-provider integration, mobile/cloud access, and multi-facility support; none is currently implemented.

### Technical consistency notes

StudioFlow terminology is used throughout the product-facing narrative. Section 17 maps the documented StudioFlow capabilities to exact implementation locations for direct verification.

Configuration and diagnostic samples are not all synchronized: the `.env.example` uses variable names not read by startup, and the server-version smoke test targets a database name different from the configured StudioFlow database. The application config and README are the operative setup references.


## 14. Realistic future enhancements

1. Add explicit transactions, row locking or database-level active-room constraints, and unique settlement/idempotency rules to prevent concurrent allocation and duplicate payment.
2. Snapshot the selected rate at session start or persist a rate FK/version; consistently apply `PartialHourPolicy` and define whether caps are rolling 24-hour or calendar-day.
3. Replace static salt with a vetted password-hashing scheme using unique salts/work factors; remove demo bypass/default credentials from production builds and enforce authorization in services.
4. Add EF migrations and tested upgrade path; reconcile SQL DDL with EF model indexes/defaults and remove dead factory or make it the supported composition path.
5. Bind `FacilitySettings`, timezone, and receipt content from configuration/UI; make day boundaries consistent and facility-local where intended.
6. Add real print/PDF receipt output only if required, driven from saved payment/session data; test that persisted receipt agrees with transaction.
7. Add selectable report date ranges, deterministic culture-invariant CSV formatting, proper escaping for CR/LF, and spreadsheet-formula mitigation.
8. Add structured logging and explicit database readiness/error state; avoid silent exception swallowing; make audit delivery observable.
9. Add tests for allocation concurrency, settlement retries, all billing boundaries, timezones, CSV content, settings, and role enforcement; record fresh output and manual UI screenshots.
10. Align diagnostic and environment samples with the supported StudioFlow configuration; keep internal identifiers clearly separated from user-facing product terminology.

## 15. Technical references

Official documentation relevant to the technologies configured by the project:

- [.NET documentation](https://learn.microsoft.com/dotnet/)
- [C# documentation](https://learn.microsoft.com/dotnet/csharp/)
- [Avalonia documentation](https://docs.avaloniaui.net/)
- [CommunityToolkit.Mvvm documentation](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/)
- [Entity Framework Core documentation](https://learn.microsoft.com/ef/core/)
- [Pomelo.EntityFrameworkCore.MySql repository/documentation](https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql)
- [MySQL 8.0 Reference Manual](https://dev.mysql.com/doc/refman/8.0/en/)
- [xUnit documentation](https://xunit.net/)
- [Microsoft.Extensions.DependencyInjection documentation](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection)

Package versions for this application are listed in Section 3 and project files. Links establish general technology references; they do not imply that every feature described by upstream documentation is used here.

## 16. Final accuracy checklist for future report writing

- Describe StudioFlow as a creator studio operations and management system. Use only StudioFlow as the product identity; consult Section 17 only to locate source files.
- Base architecture descriptions on the current Avalonia application. Do not claim a different UI framework, payment gateway, printed/PDF receipts, or schema migrations.
- Distinguish “payment recorded” from “payment processed.”
- Explain actual billing behavior, including grace threshold, ceiling started hours, multi-day cap formula, and the unused ProRata enum.
- State that test/build results in `docs/test-evidence.md` are documented evidence and were not freshly reproduced for this snapshot.
- Use the SQL/EF details in Section 7 for diagrams and data-model descriptions.

## 17. Technical traceability index

This appendix lists literal workspace paths so a developer or AI can locate the implementation. These filesystem identifiers do not define StudioFlow's product identity. In the main narrative, paths are presented by logical layer.

| StudioFlow responsibility | Literal source location(s) |
|---|---|
| Solution and project configuration | `ParkEase.slnx`; `src/ParkEase.App/ParkEase.App.csproj`; `src/ParkEase.Core/ParkEase.Core.csproj`; `src/ParkEase.Data/ParkEase.Data.csproj`; `src/ParkEase.Services/ParkEase.Services.csproj`; `tests/ParkEase.Tests/ParkEase.Tests.csproj` |
| Avalonia startup, theme, composition, and view resolution | `src/ParkEase.App/Program.cs`; `src/ParkEase.App/App.axaml`; `src/ParkEase.App/App.axaml.cs`; `src/ParkEase.App/ViewLocator.cs`; `src/ParkEase.App/Views/MainWindow.axaml` |
| StudioFlow UI views | `src/ParkEase.App/Views/LoginView.axaml`; `LiveOperationsView.axaml`; `DashboardView.axaml`; `TransactionsView.axaml`; `CreatorHistoryView.axaml`; `AdminManagementView.axaml`; `AnalyticsView.axaml` (all within `src/ParkEase.App/Views/`) |
| UI state and commands | `src/ParkEase.App/ViewModels/` including `MainViewModel.cs`, `LoginViewModel.cs`, `LiveOperationsViewModel.cs`, `DashboardViewModel.cs`, `TransactionsViewModel.cs`, `CreatorHistoryViewModel.cs`, `AdminManagementViewModel.cs`, `AnalyticsViewModel.cs`, `ViewModelBase.cs` |
| StudioFlow entities, DTOs, enums, and service contracts | `src/ParkEase.Core/Entities/Entities.cs`; `DTOs/DTOs.cs`; `Enums/Enums.cs`; `Interfaces/IServices.cs` |
| Persistence and initial data | `src/ParkEase.Data/ParkEaseDbContext.cs`; `DbContextFactory.cs`; `DbInitializer.cs`; `database/schema.sql`; `database/seed.sql` |
| StudioFlow services | `src/ParkEase.Services/AuthenticationService.cs`; `PasswordHasher.cs`; `AuditLogService.cs`; `StudioRoomAllocationService.cs`; `BillingService.cs`; `StudioSessionService.cs`; `ReportingService.cs` |
| Tests and verification notes | `tests/ParkEase.Tests/BillingServiceTests.cs`; `BusinessRuleTests.cs`; `DatabaseInitializationTests.cs`; `SmokeTest.cs`; `UnitTest1.cs`; `docs/test-evidence.md` |
| Setup, demo, configuration | `README.md`; `docs/setup-guide.md`; `docs/demo-guide.md`; `src/ParkEase.App/appsettings.json`; `.env.example`; `.gitignore` |

Use this index for code tracing; use StudioFlow terminology in any product-facing report.

## 18. StudioFlow handover conclusion

The current source defines StudioFlow as a desktop system for managing creator-studio rooms, creator/team sessions, timed billing, recorded settlements, staff administration, and operational reporting. Its main workflows are implemented across an Avalonia MVVM interface, service classes, EF Core persistence, and MySQL schema/seed logic. The document records both these capabilities and the boundaries that matter when describing results: payment is recorded rather than gateway-processed, receipts are displayed in-app, rates are recalculated using the active schedule at settlement, and build/test evidence is documented but not freshly reproduced here. This gives a report writer a StudioFlow-centered technical account without needing other conversation context.
