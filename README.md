# Campus Events & Activities Platform (MVP)

A full-stack **ASP.NET Core MVC** and **Microsoft SQL Server** web application built for the **DEPI (.NET Full Stack / SQL)** Capstone Project. It enables university students to discover and register for campus events, organizers to publish and manage their own events and attendee lists, and administrators to oversee users and platform activity.

---

## Technology Stack

- **Backend:** C# / ASP.NET Core MVC (`.NET 10.0`), Razor Views, ViewModels
- - **Frontend:** HTML5, Pure CSS3 (Flexbox & Grid, responsive, no Bootstrap), Vanilla JavaScript (minimal, for Light/Dark theme toggle & UI interactions)
- **Database:** Microsoft SQL Server with Entity Framework Core `10.0.0` (Code-First Migrations)
- **Authentication & Security:** Cookie Authentication, Role-Based Authorization (`Admin`, `Organizer`, `Student`), `IPasswordHasher<User>`, Anti-Forgery Tokens (`[ValidateAntiForgeryToken]`), Server-side Data Annotations
- **Architecture:** Layered MVC (`Controllers` → `Services` → `Repositories` → `AppDbContext`)
- **Testing:** `xUnit` + `Moq`

---

## Solution Layout

```text
CampusEvents/
├── CampusEventsPlatform.sln
├── README.md
├── docs/
│   ├── campus_events_platform_project_requirements.md
│   ├── database-design.md
│   └── architecture-and-rules.md
├── src/
│   └── CampusEvents.Web/
│       ├── Controllers/
│       ├── Data/
│       │   ├── Configurations/
│       │   ├── Repositories/
│       │   ├── Seed/
│       │   └── AppDbContext.cs
│       ├── Models/
│       ├── Services/
│       ├── ViewModels/
│       ├── Views/
│       └── wwwroot/css/site.css
└── tests/
    └── CampusEvents.Tests/
```

---

## Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/)
- Microsoft SQL Server (LocalDB, SQL Server Express, or SQL Server Developer Edition)
- Entity Framework Core CLI (`dotnet ef`):
  ```powershell
  dotnet tool install --global dotnet-ef
  ```

---

## Configuration & User Secrets

By default, `src/CampusEvents.Web/appsettings.json` connects to LocalDB (`Server=(localdb)\mssqllocaldb;Database=CampusEventsDb;...`).

If you use SQL Server Express or custom credentials, override the connection string securely using **User Secrets** (already configured via `<UserSecretsId>campus-events-platform-depi-mvp</UserSecretsId>` in `CampusEvents.Web.csproj`):

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=CampusEventsDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True" --project src/CampusEvents.Web
```

---

## Database Setup & Migrations

From the repository root (`D:\CampusEvents`):

1. Restore and build the solution:
   ```powershell
   dotnet restore
   dotnet build
   ```

2. Create the initial migration (if not already created) and apply it to SQL Server:
   ```powershell
   dotnet ef migrations add InitialCreate --project src/CampusEvents.Web --startup-project src/CampusEvents.Web
   dotnet ef database update --project src/CampusEvents.Web --startup-project src/CampusEvents.Web
   ```

> In `Development` mode, `Program.cs` also calls `dbContext.Database.MigrateAsync()` and `DbInitializer.SeedAsync(...)` automatically on startup so sample roles, categories, users, events, and registrations are ready right away.

---

## Running the Application

```powershell
dotnet run --project src/CampusEvents.Web
```

Then open the URL shown in the terminal (configured in `Properties/launchSettings.json` as `https://localhost:7150` or `http://localhost:5150`).

---

## Running Unit Tests

```powershell
dotnet test
```

The test suite in `tests/CampusEvents.Tests` covers:
- `AppDbContextModelTests` (EF Core model & unique index verification)
- `AuthServiceTests` (registration, duplicate email prevention, login & password verification)
- `EventServiceTests` (search/filtering, event creation, ownership enforcement, admin override)
- `RegistrationServiceTests` (eligibility rules, capacity tracking, duplicate prevention, cancellation, attendee access control)
- `AdminServiceTests` (dashboard statistics, user activation/deactivation, self-deactivation prevention, moderation delegation)

---

## Seeded Demo Accounts (Development Only)

All seeded accounts use the demo password: **`Demo@1234`**

| Role | Name | Email |
| :--- | :--- | :--- |
| **Admin** | Platform Administrator | `admin@campus.edu` |
| **Organizer** | Tech Club Organizer | `organizer@campus.edu` |
| **Organizer** | Robotics Society Organizer | `robotics@campus.edu` |
| **Student** | Amina Hassan | `amina.student@campus.edu` |
| **Student** | Omar Khaled | `omar.student@campus.edu` |

---

## Additional Documentation

- [Database Design & ERD](docs/database-design.md)
- [Architecture, Business Rules & Test Coverage](docs/architecture-and-rules.md)
- [Project Requirements](docs/campus_events_platform_project_requirements.md)
