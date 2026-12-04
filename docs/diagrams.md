# CampusEvents — System Architecture & Design Diagrams

This document provides the five core system diagrams for the **CampusEvents** ASP.NET Core MVC application (`src/CampusEvents.Web`). All entity names, properties, constraints, controller actions, service interfaces, repository contracts, and `AppClock` references reflect the implemented codebase.

---

## 1. Use Case Diagram

```mermaid
flowchart LR
    Guest(["Guest"])
    Student(["Student"])
    Organizer(["Organizer"])
    Admin(["Admin"])

    subgraph Platform["CampusEvents Platform"]
        UC1["Browse and Filter Published Events"]
        UC2["View Event Details"]
        UC3["Register Student Account"]
        UC4["Sign In and Sign Out"]

        UC5["Register for Published Event"]
        UC6["Cancel Own Registration"]
        UC7["View My Registrations"]

        UC8["Create and Edit Own Events"]
        UC9["Publish or Cancel Own Events"]
        UC10["View Event Attendees"]

        UC11["View Dashboard KPIs and Chart"]
        UC12["Activate or Deactivate Users"]
        UC13["Reset User Password"]
        UC14["Moderate Any Event"]
    end

    Guest --> UC1
    Guest --> UC2
    Guest --> UC3
    Guest --> UC4

    Student --> UC1
    Student --> UC2
    Student --> UC4
    Student --> UC5
    Student --> UC6
    Student --> UC7

    Organizer --> UC1
    Organizer --> UC2
    Organizer --> UC4
    Organizer --> UC8
    Organizer --> UC9
    Organizer --> UC10

    Admin --> UC1
    Admin --> UC2
    Admin --> UC4
    Admin --> UC8
    Admin --> UC9
    Admin --> UC10
    Admin --> UC11
    Admin --> UC12
    Admin --> UC13
    Admin --> UC14
```

---

## 2. Entity Relationship Diagram (ERD)

Derived from `AppDbContext` (`Data/AppDbContext.cs`), `Models/Entities/`, and Fluent API configurations in `Data/Configurations/`:

```mermaid
erDiagram
    Roles ||--o{ Users : "RoleId"
    Categories ||--o{ Events : "CategoryId"
    Users ||--o{ Events : "OrganizerId"
    Events ||--o{ EventRegistrations : "EventId"
    Users ||--o{ EventRegistrations : "StudentId"

    Roles {
        int Id PK
        nvarchar(50) Name UK "Unique role name"
    }

    Users {
        int Id PK
        nvarchar(100) FullName
        nvarchar(150) Email UK "Unique normalized email"
        nvarchar(500) PasswordHash
        bit IsActive "Default true"
        datetime2 CreatedAt
        int RoleId FK
    }

    Categories {
        int Id PK
        nvarchar(80) Name UK "Unique category name"
        nvarchar(300) Description "Nullable"
    }

    Events {
        int Id PK
        nvarchar(150) Title
        nvarchar(2000) Description
        datetime2 EventDate "Indexed"
        datetime2 RegistrationDeadline "Nullable"
        nvarchar(200) Venue
        int TotalCapacity "Check greater than 0"
        int RemainingSeats "Check 0 to TotalCapacity"
        int Status "EventStatus enum, indexed"
        datetime2 CreatedAt
        datetime2 UpdatedAt "Nullable"
        int CategoryId FK
        int OrganizerId FK
    }

    EventRegistrations {
        int Id PK
        int EventId FK "Composite UK with StudentId"
        int StudentId FK "Composite UK with EventId"
        datetime2 RegisteredAt
        datetime2 CancelledAt "Nullable"
        int Status "RegistrationStatus enum"
    }
```

> **Database Integrity Notes:**
> - **Check Constraints on `Events`:** `CK_Events_TotalCapacity` (`[TotalCapacity] > 0`) and `CK_Events_RemainingSeats` (`[RemainingSeats] >= 0 AND [RemainingSeats] <= [TotalCapacity]`).
> - **Composite Unique Index on `EventRegistrations`:** `(EventId, StudentId)` enforces one registration record per student per event.
> - **Referential Actions:** All foreign keys configure `DeleteBehavior.Restrict` to prevent SQL Server multiple-cascade-path cycles and preserve audit history.

---

## 3. System Architecture Diagram

```mermaid
flowchart TB
    subgraph Client["Client Layer"]
        Browser["Browser - Mobile, Tablet, Desktop (HTML5, Pure CSS3, Vanilla JS)"]
    end

    subgraph Presentation["Presentation Layer - ASP.NET Core MVC"]
        Middleware["Cookie Authentication and Anti-Forgery Middleware"]
        Views["Razor Views and ViewModels"]
    end

    subgraph Controllers["Controllers Layer"]
        HomeCtrl["HomeController"]
        AccountCtrl["AccountController"]
        EventsCtrl["EventsController"]
        RegCtrl["RegistrationsController"]
        AdminCtrl["AdminController"]
    end

    subgraph Services["Business Logic Layer"]
        AuthSvc["AuthService + IPasswordHasher"]
        EventSvc["EventService"]
        RegSvc["RegistrationService"]
        AdminSvc["AdminService"]
        Clock["AppClock (Egypt Standard Time)"]
    end

    subgraph DataAccess["Data Access Layer - EF Core 10"]
        UserRepo["UserRepository and RoleRepository"]
        EventRepo["EventRepository and CategoryRepository"]
        RegRepo["RegistrationRepository"]
        DbCtx["AppDbContext"]
    end

    subgraph Database["Database Layer"]
        SqlServer[("Microsoft SQL Server - CampusEventsDb")]
    end

    Browser -->|"HTTP / Form POST"| Middleware
    Middleware --> Views
    Middleware --> Controllers
    Views --> Controllers

    AccountCtrl -->|"IAuthService"| AuthSvc
    EventsCtrl -->|"IEventService and IRegistrationService"| EventSvc
    EventsCtrl --> RegSvc
    RegCtrl -->|"IRegistrationService"| RegSvc
    AdminCtrl -->|"IAdminService"| AdminSvc

    AdminSvc -->|"Delegates moderation"| EventSvc
    EventSvc --> Clock
    RegSvc --> Clock

    AuthSvc --> UserRepo
    EventSvc --> EventRepo
    RegSvc --> RegRepo
    RegSvc --> EventRepo
    AdminSvc --> UserRepo
    AdminSvc --> EventRepo
    AdminSvc --> RegRepo

    UserRepo --> DbCtx
    EventRepo --> DbCtx
    RegRepo --> DbCtx
    DbCtx -->|"EF Core SQL Queries and Migrations"| SqlServer
```

---

## 4. Sequence Diagrams

### Flow A: User Login (Cookie Authentication)

```mermaid
sequenceDiagram
    actor User
    participant AccountController
    participant AuthService
    participant UserRepository
    participant PasswordHasher as IPasswordHasher_User
    participant CookieAuth as Cookie Authentication

    User->>AccountController: POST /Account/Login (LoginViewModel + AntiForgeryToken)
    AccountController->>AccountController: Check ModelState.IsValid

    alt ModelState Invalid
        AccountController-->>User: Return Login View with validation errors
    else ModelState Valid
        AccountController->>AuthService: LoginAsync(model.Email, model.Password)
        AuthService->>UserRepository: GetByEmailAsync(normalizedEmail)
        UserRepository-->>AuthService: User with Role (or null)

        alt User is null or !User.IsActive
            AuthService-->>AccountController: AuthResult.Failure(...)
            AccountController-->>User: Return Login View with error
        else User is active
            AuthService->>PasswordHasher: VerifyHashedPassword(user, user.PasswordHash, password)
            PasswordHasher-->>AuthService: PasswordVerificationResult

            alt Verification Failed
                AuthService-->>AccountController: AuthResult.Failure("Invalid email or password.")
                AccountController-->>User: Return Login View with error
            else Verification Succeeded
                opt SuccessRehashNeeded
                    AuthService->>PasswordHasher: HashPassword(user, password)
                    AuthService->>UserRepository: SaveChangesAsync()
                end
                AuthService-->>AccountController: AuthResult.Success(user)
                AccountController->>CookieAuth: HttpContext.SignInAsync(NameIdentifier, Name, Email, Role)
                AccountController-->>User: Redirect to local returnUrl or Home/Index
            end
        end
    end
```

### Flow B: Student Event Registration

```mermaid
sequenceDiagram
    actor Student
    participant RegistrationsController
    participant RegistrationService
    participant EventRepository
    participant AppClock
    participant RegistrationRepository
    participant AppDbContext

    Student->>RegistrationsController: POST /Registrations/Register (eventId + AntiForgeryToken)
    RegistrationsController->>RegistrationService: RegisterAsync(eventId, studentId)
    RegistrationService->>EventRepository: GetByIdAsync(eventId)
    EventRepository-->>RegistrationService: campusEvent (or null)

    alt Event not found
        RegistrationService-->>RegistrationsController: RegistrationResult.NotFound
        RegistrationsController-->>Student: HTTP 404 NotFound
    else Event Cancelled or not Published
        RegistrationService-->>RegistrationsController: RegistrationResult.ValidationError
        RegistrationsController-->>Student: TempData["ErrorMessage"] + Redirect to Events/Details
    else Check time and deadline
        RegistrationService->>AppClock: Read AppClock.Now (Egypt time)
        alt EventDate <= now or now > RegistrationDeadline
            RegistrationService-->>RegistrationsController: RegistrationResult.ValidationError
            RegistrationsController-->>Student: TempData["ErrorMessage"] + Redirect to Events/Details
        else Eligible time window
            RegistrationService->>RegistrationRepository: GetByEventAndStudentAsync(eventId, studentId)
            RegistrationRepository-->>RegistrationService: existingRegistration (or null)

            alt existingRegistration.Status == Confirmed or RemainingSeats <= 0
                RegistrationService-->>RegistrationsController: RegistrationResult.ValidationError
                RegistrationsController-->>Student: TempData["ErrorMessage"] + Redirect to Events/Details
            else Eligible to register
                RegistrationService->>RegistrationService: campusEvent.RemainingSeats -= 1
                alt existingRegistration != null (Cancelled)
                    RegistrationService->>RegistrationService: Reactivate Status = Confirmed, CancelledAt = null
                else New registration
                    RegistrationService->>RegistrationRepository: AddAsync(new EventRegistration)
                end
                RegistrationService->>RegistrationRepository: SaveChangesAsync()
                RegistrationRepository->>AppDbContext: Commit Event and EventRegistration changes
                RegistrationService-->>RegistrationsController: RegistrationResult.Success
                RegistrationsController-->>Student: TempData["SuccessMessage"] + Redirect to Events/Details
            end
        end
    end
```

---

## 5. Class Diagram

```mermaid
classDiagram
    class EventStatus {
        <<enumeration>>
        Draft = 0
        Published = 1
        Cancelled = 2
    }

    class RegistrationStatus {
        <<enumeration>>
        Confirmed = 0
        Cancelled = 1
    }

    class Role {
        +int Id
        +string Name
        +ICollection~User~ Users
    }

    class User {
        +int Id
        +string FullName
        +string Email
        +string PasswordHash
        +bool IsActive
        +DateTime CreatedAt
        +int RoleId
        +Role Role
        +ICollection~Event~ OrganizedEvents
        +ICollection~EventRegistration~ Registrations
    }

    class Category {
        +int Id
        +string Name
        +string Description
        +ICollection~Event~ Events
    }

    class Event {
        +int Id
        +string Title
        +string Description
        +DateTime EventDate
        +DateTime? RegistrationDeadline
        +string Venue
        +int TotalCapacity
        +int RemainingSeats
        +EventStatus Status
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +int CategoryId
        +Category Category
        +int OrganizerId
        +User Organizer
        +ICollection~EventRegistration~ Registrations
    }

    class EventRegistration {
        +int Id
        +int EventId
        +Event Event
        +int StudentId
        +User Student
        +DateTime RegisteredAt
        +DateTime? CancelledAt
        +RegistrationStatus Status
    }

    class IAuthService {
        <<interface>>
        +RegisterAsync(fullName, email, password) Task~AuthResult~
        +LoginAsync(email, password) Task~AuthResult~
    }

    class IEventService {
        <<interface>>
        +GetPublishedEventsAsync(searchTerm, categoryId, date, onlyAvailable) Task
        +GetCategoriesAsync() Task
        +GetEventsForManagerAsync(currentUserId, isAdmin) Task
        +GetEventByIdAsync(id) Task
        +CreateEventAsync(command, organizerId) Task~EventResult~
        +UpdateEventAsync(eventId, command, currentUserId, isAdmin) Task~EventResult~
        +PublishEventAsync(eventId, currentUserId, isAdmin) Task~EventResult~
        +CancelEventAsync(eventId, currentUserId, isAdmin) Task~EventResult~
    }

    class IRegistrationService {
        <<interface>>
        +RegisterAsync(eventId, studentId) Task~RegistrationResult~
        +CancelRegistrationAsync(eventId, studentId) Task~RegistrationResult~
        +GetStudentRegistrationsAsync(studentId) Task
        +GetStudentRegistrationForEventAsync(eventId, studentId) Task
        +GetEventRegistrationsAsync(eventId, currentUserId, isAdmin) Task~EventAttendeesResult~
    }

    class IAdminService {
        <<interface>>
        +GetDashboardStatsAsync() Task~AdminDashboardStats~
        +GetAllUsersAsync() Task
        +ToggleUserActiveAsync(targetUserId, currentAdminId) Task~AdminActionResult~
        +ResetUserPasswordAsync(targetUserId, currentAdminId) Task~AdminActionResult~
        +GetAllEventsAsync() Task
        +PublishEventAsync(eventId, currentAdminId) Task~EventResult~
        +CancelEventAsync(eventId, currentAdminId) Task~EventResult~
    }

    Role "1" --> "*" User : assigns
    User "1" --> "*" Event : organizes
    Category "1" --> "*" Event : classifies
    Event "1" --> "*" EventRegistration : has
    User "1" --> "*" EventRegistration : submits
    Event ..> EventStatus : uses
    EventRegistration ..> RegistrationStatus : uses

    IAuthService ..> User : manages
    IEventService ..> Event : manages
    IEventService ..> Category : reads
    IRegistrationService ..> EventRegistration : manages
    IRegistrationService ..> Event : validates
    IAdminService ..> User : moderates
    IAdminService ..> Event : moderates
    IAdminService ..> IEventService : delegates
```
