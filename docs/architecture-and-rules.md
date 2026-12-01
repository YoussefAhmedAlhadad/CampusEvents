# Architecture, Business Rules & Test Coverage

This document summarizes the application's layered architecture, request flow, core business rules, and unit test suite for team walkthroughs and capstone review.

---

## 1. Layered Architecture

The web application (`src/CampusEvents.Web`) separates responsibilities into four clear layers:

```text
HTTP Request
   │
   ▼
Controllers (MVC + Cookie Auth + [Authorize] + [ValidateAntiForgeryToken])
   │  maps ViewModels ⇄ Service Commands / Results
   ▼
Services (Business Rules, Eligibility Checks, Ownership Validation)
   │  depends only on Repository interfaces & IPasswordHasher<User>
   ▼
Repositories (Data Access Abstraction via EF Core AppDbContext)
   │
   ▼
Microsoft SQL Server (5 Normalized Tables + Constraints)
```

### Why This Structure?
- **Thin Controllers:** Controllers (`AccountController`, `EventsController`, `RegistrationsController`, `AdminController`, `HomeController`) handle HTTP concerns only—ModelState validation, cookie sign-in/out, Anti-Forgery validation, and mapping ViewModels.
- **Testable Service Layer:** `AuthService`, `EventService`, `RegistrationService`, and `AdminService` contain all business rules and return typed result objects (`AuthResult`, `EventResult`, `RegistrationResult`, `EventAttendeesResult`, `AdminActionResult`), allowing unit tests to mock repositories cleanly with `Moq`.
- **ViewModels Isolation:** Razor Views bind strictly to dedicated ViewModels under `ViewModels/` rather than exposing EF Core entities directly.

---

## 2. Authentication & Role-Based Authorization (RBAC)

- **Cookie Authentication:** Configured in `Program.cs` using `CookieAuthenticationDefaults.AuthenticationScheme` with `HttpOnly = true`, `SlidingExpiration = true`, `ExpireTimeSpan = 8 hours`, `LoginPath = "/Account/Login"`, and `AccessDeniedPath = "/Account/AccessDenied"`.
- **Claims Issued at Sign-In:**
  - `ClaimTypes.NameIdentifier`: User ID
  - `ClaimTypes.Name`: Full Name
  - `ClaimTypes.Email`: Normalized Email
  - `ClaimTypes.Role`: `Admin`, `Organizer`, or `Student`
- **Role Capabilities:**
  - **Guest (Anonymous):** View Home, browse/search/filter published events (`Events/Index`), view published event details (`Events/Details`), Register (creates `Student` account), Login.
  - **Student:** All guest capabilities + Register/Cancel registration (`Registrations/Register`, `Registrations/Cancel`), view personal registrations (`Registrations/MyRegistrations`).
  - **Organizer:** Browse events + Create/Edit/Publish/Cancel own events (`Events/MyEvents`, `Events/Create`, `Events/Edit`, `Events/Publish`, `Events/Cancel`) + view attendees for own events (`Registrations/EventAttendees`).
  - **Admin:** Full platform oversight via `AdminController` (`Admin/Dashboard`, `Admin/Users`, `Admin/ToggleUserStatus`, `Admin/Events`, `Admin/PublishEvent`, `Admin/CancelEvent`) + ability to manage/view attendees for any event.

---

## 3. Core Business Rules & Where They Live

| Rule | Implementation |
| :--- | :--- |
| **Unique Case-Insensitive Email** | `AuthService.RegisterAsync` normalizes email (`Trim().ToLowerInvariant()`) and checks `IUserRepository.EmailExistsAsync`; enforced in SQL via unique index on `Users.Email`. |
| **Default Registration Role** | `AuthService.RegisterAsync` always assigns `RoleNames.Student`. |
| **Inactive Account Block** | `AuthService.LoginAsync` rejects users where `IsActive == false`. |
| **Required Event Fields & Capacity** | Data Annotations on `EventFormViewModel` + server-side validation in `EventService` (`Title`, `Description`, `Venue`, `EventDate`, `TotalCapacity > 0`, valid `CategoryId`). |
| **Capacity Recalculation on Edit** | `EventService.UpdateEventAsync` preserves booked seats (`TotalCapacity - RemainingSeats`), prevents lowering capacity below booked count, and updates `RemainingSeats`. |
| **Event Ownership Authorization** | `EventService` and `RegistrationService.GetEventRegistrationsAsync` verify `isAdmin || campusEvent.OrganizerId == currentUserId`, returning `ServiceResultStatus.Forbidden` (`403`) otherwise. |
| **Registration Eligibility** | `RegistrationService.RegisterAsync` blocks registration if event is `Draft`, `Cancelled`, ended (`EventDate <= DateTime.UtcNow`), or full (`RemainingSeats <= 0`). |
| **No Duplicate Registrations** | `RegistrationService.RegisterAsync` blocks if a `Confirmed` record already exists; database enforces uniqueness with unique index on `(EventId, StudentId)`. Cancelled records can be reactivated safely. |
| **Seat Counter Integrity** | `RegisterAsync` decrements `RemainingSeats` by 1; `CancelRegistrationAsync` increments `RemainingSeats` by 1 (capped at `TotalCapacity`), saved in a single `SaveChangesAsync()` transaction. |
| **Admin Self-Protection** | `AdminService.ToggleUserActiveAsync` prevents an administrator from deactivating their own account (`targetUserId == currentAdminId`). |

---

## 4. Unit Test Coverage (`tests/CampusEvents.Tests`)

| Test Class | Focus | Key Cases Covered |
| :--- | :--- | :--- |
| `AppDbContextModelTests` | EF Core Schema | Verifies all 5 entities exist in `AppDbContext.Model` and `(EventId, StudentId)` unique index is configured. |
| `AuthServiceTests` | Authentication | Student registration & password hashing, case-insensitive duplicate email rejection, login success, wrong password, unknown email, inactive user. |
| `EventServiceTests` | Events & Ownership | Search across Title/Description/Venue, Category + Available + Date filtering, creation & capacity validation, non-owner `Forbidden` on edit/cancel, Admin edit override with seat recalculation, owner publish. |
| `RegistrationServiceTests` | Registrations | Eligible registration & seat decrement, reactivating cancelled registration, blocking full/cancelled/ended/duplicate registrations, cancellation & seat increment, non-owner `Forbidden` on attendee list, Admin attendee access. |
| `AdminServiceTests` | Administration | Dashboard aggregate counts, toggling user `IsActive`, preventing self-deactivation, unknown user `NotFound`, delegating `Publish`/`Cancel` with `isAdmin: true`. |
