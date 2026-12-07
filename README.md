# Campus Events & Activities Platform

[![.NET 10.0](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-1B4332?style=flat-square)](https://learn.microsoft.com/aspnet/core/mvc/overview)
[![EF Core 10.0](https://img.shields.io/badge/EF%20Core-10.0.0-1B4332?style=flat-square)](https://learn.microsoft.com/ef/core/)
[![SQL Server](https://img.shields.io/badge/Database-SQL%20Server-CC2927?style=flat-square&logo=microsoftsqlserver)](https://www.microsoft.com/sql-server)
[![Tests](https://img.shields.io/badge/xUnit%20%2B%20Moq-60%20Passing-10B981?style=flat-square)](tests/CampusEvents.Tests)

**Live Demo:** [http://campusevents.tryasp.net](https://campusevents.tryasp.net)

A full-stack **ASP.NET Core MVC** and **Microsoft SQL Server** web application built for the **DEPI (Digital Egypt Pioneers Initiative) — .NET Full Stack / SQL Capstone Project**.

### Problem Statement & Target Users

University communities often rely on scattered social posts and manual forms to announce campus activities, leading to missed events, inaccurate headcounts, and duplicate sign-ups. **CampusEvents** centralizes event discovery, capacity-controlled registration, and attendance tracking into one role-based platform for four user groups:

- **Guest:** Discovers published campus events, filters by category/date/availability, views event details, and creates a student account.
- **Student:** Registers for eligible events, cancels upcoming confirmed registrations, and tracks personal attendance history.
- **Organizer:** Creates, edits, publishes, and cancels their own events, sets optional registration deadlines, and inspects attendee rosters.
- **Admin:** Monitors platform-wide KPIs, moderates users (activate/deactivate accounts and reset passwords), and oversees all events.

---

## Key Features

| Role | Implemented Capabilities |
| :--- | :--- |
| **Authentication & Security** | Cookie Authentication (`HttpOnly`, sliding expiration), `IPasswordHasher<User>`, role-based authorization (`Admin`, `Organizer`, `Student`), `[ValidateAntiForgeryToken]` on all POST forms, server-side Data Annotations, Show/Hide password toggle, Forgot Password guidance modal, and double-submit form protection. |
| **Guest & Public Discovery** | Browse published events in an editorial card grid, search across title/description/venue, filter by category, calendar date, and open availability (`OnlyAvailable` excludes full, ended, and past-deadline events), and inspect real-time remaining seats. |
| **Student** | One-click registration enforcing `Published` status, event start date (`AppClock.Now` Egypt time), `RegistrationDeadline`, `RemainingSeats > 0`, and duplicate prevention (safely reactivating previously cancelled records); cancel confirmed registrations (blocked if event is cancelled or ended); and track `Confirmed` / `Cancelled` status in **My Registrations**. |
| **Organizer** | Full lifecycle management (`Create`, `Edit`, `Publish`, `Cancel`) for owned events, optional `RegistrationDeadline <= EventDate` validation, automatic `RemainingSeats` recalculation when total capacity changes, and per-event **Attendees** roster with confirmed/cancelled summary counts. |
| **Admin** | Visual **Admin Dashboard** with 6 KPI cards and a Pure CSS `conic-gradient` status distribution donut chart, **User Management** (`ToggleUserStatus` and `ResetUserPassword` with self-protection guards), and **Event Moderation** across all organizers. |
| **UI / UX** | Modern Classic design (*Emerald Forest & Warm Sand*) built with **Pure CSS3** (Flexbox & Grid, zero Bootstrap) and **Vanilla JS**, featuring Soft Light & Dark modes persisted in `localStorage` without FOUC, responsive mobile slide-out drawer, floating toast notifications, and custom confirmation modals. |

---

## Tech Stack & Architecture

| Layer | Technology / Approach |
| :--- | :--- |
| **Framework** | ASP.NET Core MVC (`.NET 10.0`) with Razor Views and ViewModels |
| **Frontend** | HTML5, Pure CSS3 (CSS Variables, Flexbox, Grid, `conic-gradient` chart), Google Fonts (`Playfair Display` & `Plus Jakarta Sans`), Vanilla JavaScript |
| **Business Logic** | Service Layer (`AuthService`, `EventService`, `RegistrationService`, `AdminService`) + `AppClock` (Egypt Standard Time) |
| **Data Access** | Repository Pattern (`UserRepository`, `RoleRepository`, `EventRepository`, `CategoryRepository`, `RegistrationRepository`) + Entity Framework Core `10.0.0` (`AppDbContext`) |
| **Database** | Microsoft SQL Server (5 normalized tables, Fluent API constraints, Code-First Migrations) |
| **Security** | Cookie Authentication + RBAC Claims + `IPasswordHasher<User>` + Anti-Forgery Tokens |
| **Testing** | `xUnit` + `Moq` (`tests/CampusEvents.Tests`) |

### System Diagrams & Engineering Documentation

All five system diagrams—strictly matching the implemented entities, controllers, services, and repositories—are available in **[`docs/diagrams.md`](docs/diagrams.md)**:
1. **Use Case Diagram** (`flowchart LR`)
2. **Entity Relationship Diagram (ERD)** (`erDiagram`)
3. **System Architecture Diagram** (`flowchart TB`)
4. **Sequence Diagrams** (`sequenceDiagram` — User Login & Student Event Registration)
5. **Class Diagram** (`classDiagram`)

Additional reference docs:
- [Database Design & Constraints](docs/database-design.md)
- [Architecture, Business Rules & Test Coverage](docs/architecture-and-rules.md)
- [Project Requirements](docs/campus_events_platform_project_requirements.md)

---

## Getting Started (Local Setup)

### Prerequisites
- [.NET 10.0 SDK](https://dotnet.microsoft.com/)
- Microsoft SQL Server (LocalDB, SQL Server Express, or SQL Server Developer Edition)
- Optional EF Core CLI: `dotnet tool install --global dotnet-ef`

### Setup Steps

1. **Clone the repository:**
   ```powershell
   git clone <repository-url>
   cd CampusEvents
   ```

2. **Configure `appsettings.json`:**
   Copy the example configuration file to create your local settings file:
   ```powershell
   Copy-Item src/CampusEvents.Web/appsettings.Example.json src/CampusEvents.Web/appsettings.json
   ```
   Open `src/CampusEvents.Web/appsettings.json` and update `ConnectionStrings:DefaultConnection` for your SQL Server instance (defaults to `(localdb)\mssqllocaldb` with database `CampusEventsDb`), or store it securely with User Secrets (`UserSecretsId`: `campus-events-platform-depi-mvp`):
   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=CampusEventsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True" --project src/CampusEvents.Web
   ```

3. **Restore, build, and apply EF Core migrations:**
   ```powershell
   dotnet restore
   dotnet build
   dotnet ef database update --project src/CampusEvents.Web --startup-project src/CampusEvents.Web
   ```
   > Note: On application startup, `Program.cs` also runs `dbContext.Database.MigrateAsync()` and `DbInitializer.SeedAsync(...)` automatically so roles, categories, sample users, events, and registrations are initialized idempotently.

4. **Run the application:**
   ```powershell
   dotnet run --project src/CampusEvents.Web
   ```
   Open the local URL printed in the terminal (configured in `Properties/launchSettings.json` as `https://localhost:7150` / `http://localhost:5150`).

### Seeded Demo Accounts (`DbInitializer.cs`)

All seeded accounts share the demo password: **`Demo@1234`**

| Role | Full Name | Email |
| :--- | :--- | :--- |
| **Admin** | Platform Administrator | `admin@campus.edu` |
| **Organizer** | Tech Club Organizer | `organizer@campus.edu` |
| **Organizer** | Robotics Society Organizer | `robotics@campus.edu` |
| **Student** | Amina Hassan | `amina.student@campus.edu` |
| **Student** | Omar Khaled | `omar.student@campus.edu` |

---

## Running Unit Tests & QA Evidence

Run the full xUnit + Moq test suite from the solution root:

```powershell
dotnet test
```

### Test Suite Coverage (`tests/CampusEvents.Tests`)
- **`AppDbContextModelTests`:** Verifies all 5 core entities (`Role`, `User`, `Category`, `Event`, `EventRegistration`) and the composite unique index on `(EventId, StudentId)`.
- **`AuthServiceTests`:** Covers student registration, password hashing, case-insensitive duplicate email rejection, login verification, wrong password, unknown email, and inactive account blocking.
- **`EventServiceTests`:** Covers keyword search, category/date/availability filtering (including `RegistrationDeadline` exclusion), event creation & capacity validation, ownership authorization (`Forbidden`), and Admin override with seat recalculation.
- **`RegistrationServiceTests`:** Covers registration success & seat decrement, cancelled-record reactivation, blocking full/cancelled/draft/ended/past-deadline/duplicate registrations, cancellation guards (ended/cancelled events, non-existent/already-cancelled records), capacity cap enforcement, and organizer/admin attendee roster authorization.
- **`RegistrationsControllerTests`:** Mocks `IRegistrationService` to verify `TempData` messages, redirects, `NotFoundResult`, `ForbidResult`, `MyRegistrations` ViewModel mapping (`CanCancel`/`IsEnded`), and `EventAttendees` confirmed/cancelled counts.
- **`AdminServiceTests`:** Covers dashboard statistics aggregation, toggling user `IsActive`, resetting passwords to temporary hashed passwords, self-modification guards, and event moderation delegation.

![xUnit Test Suite Passing - 60 of 60 tests succeeded](docs/images/tests-passed.png.png)

---

## Application Screenshots

### Home Page (Modern Classic Theme)
![CampusEvents Home Page](docs/images/home.png.png)

### Event Details & Student Registration
![CampusEvents Event Details and Student Registration](docs/images/event-details.png.png)

### Visual Administrator Dashboard
![CampusEvents Administrator Dashboard](docs/images/dashboard.png.png)

### CampusEvents_Infographic
![CampusEvents_Infographic](docs/images/docs/images/CampusEvents_Infographic.png)


---

## Known Limitations & Future Enhancements

- **No Automated Email Notifications:** Password resets and registration confirmations rely on in-app UI/Toast feedback rather than SMTP email delivery (admins share temporary reset passwords manually).
- **No QR-Code Check-In:** Attendance tracking stops at confirmed registrations; on-site QR code ticket generation and check-in scanning are planned for a future iteration.
- **Single-Campus & Single-Organizer Scope:** Each event is owned by a single organizer without co-organizer teams, multi-campus tenancy, or waitlist queues when capacity reaches zero.
- **MVP Boundaries:** Online payments, real-time chat, and external calendar/SSO integrations are intentionally excluded per project scope.

---

## Team Members & Responsibilities

| # | Name | Role | Owned Modules |
| :-: | :--- | :--- | :--- |
| 1 | **Mohamed Abd Elnasser Mohamed** | Backend & Database Developer | Architecture, Database (`AppDbContext`, Migrations, Repositories) & Deployment |
| 2 | **Abdelrahman Ayman Mahmoud** | **Team Leader** — Security & Backend | Authentication (`AccountController`, `AuthService`), Cookie Auth & Security |
| 3 | **Youssef Ahmed Sayed** | Backend Developer | Events Management (`EventsController`, `EventService`) & Timezone (`AppClock`) |
| 4 | **Nader Farid Habib** | Backend Developer | Registrations (`RegistrationsController`, `RegistrationService`) & Business Rules |
| 5 | **Mohamed Ali Abd el Azeem** | Backend Developer | Admin Dashboard (`AdminController`, `AdminService`) & Moderation |
| 6 | **Nada Samy Nagah** | Frontend Engineer | UI/UX (`_Layout.cshtml`, `site.css`) & Unit Testing (`xUnit`, `Moq`) |

---

## Contributing

Contributions follow our branching (`main`, `develop`, `feature/*`, `fix/*`, `docs/*`), Conventional Commits, and peer-reviewed Pull Request workflow described in [CONTRIBUTING.md](CONTRIBUTING.md).
