# Campus Events & Activities Platform — Project Specification

> **Program:** DEPI (Digital Egypt Pioneers Initiative) — Student Capstone Project  
> **Track:** .NET Full Stack / SQL  
> **Project Scope:** Beginner-to-Intermediate MVP (Minimum Viable Product)

---

## 1. Project Overview

A web application where a university or student community can publish, discover, and register for student events such as workshops, competitions, and meetups. Students browse and register for events, organizers manage their own events and attendance, and administrators oversee the platform.

---

## 2. Technology Stack & Engineering Expectations

| Layer | Technology / Approach |
| :--- | :--- |
| **Frontend** | HTML5, CSS3, JavaScript (responsive pages; `fetch`/AJAX for API communication). Bootstrap only if covered/approved. |
| **Backend** | C# with ASP.NET Core (MVC or Web API based on course approach). Clear separation of Controllers, Services/Business Logic, and Data Access. |
| **Database** | Microsoft SQL Server (relational tables, PK/FK, constraints, proper normalization). |
| **Data Access** | Entity Framework Core (or course-approved SQL approach). |
| **Security** | Framework-supported password hashing, Role-Based Authorization (RBAC), server-side input validation, secrets stored in configuration/`user-secrets`. |
| **Testing** | xUnit (or approved .NET test framework) for unit-testing services and business rules, mocking dependencies where practical. |
| **API Documentation** | Swagger/OpenAPI (for Web API) documenting endpoints, request/response examples, and error codes. |

---

## 3. Suggested Solution Layout

```text
/
├── src/        # Web application / API (Controllers, Services, Data Access, Frontend)
├── tests/      # Unit tests (xUnit + Mocking)
└── docs/       # Diagrams (ERD, Architecture) and project documentation
```

---

## 4. Project Scope Boundaries

- **Out of Scope:** Do **not** add online payment, real-time chat, AI recommendations, or complex third-party integrations unless explicitly approved.
- **Data Privacy:** Use realistic sample/seed data only; do not use real personal or medical information.
- **Quality over Quantity:** A polished, reliable, and fully tested MVP is preferred over many unfinished features.
- **Team Readiness:** Each team member must be able to explain the database design, API/controller flow, key business rules, and unit tests.

---

## 5. User Roles

1. **Administrator:** Manages users, views basic platform counts, and oversees/moderates all events.
2. **Organizer:** Creates, edits, publishes, cancels, and manages registrations for their own events.
3. **Student:** Browses, searches, and filters events; registers for events or cancels their own registrations.

---

## 6. Core Features (MVP)

- **Authentication & Authorization:** Register, log in, and log out with role-based access control.
- **Event Discovery:** Browse and search events; filter by category, date, or seat availability.
- **Event Details:** View event title, description, venue, date, total capacity, and remaining seats.
- **Organizer Management:** Create, edit, publish, cancel events, and view the attendee/registration list.
- **Student Registration:** Register for an event, cancel a registration, and view clear registration status.
- **Admin Dashboard:** View basic platform statistics (counts) and moderate events/users.

---

## 7. Business Rules & Validations

- **Required Fields:** Event `Title`, `Description`, `Date`, and `Venue` are strictly required.
- **Registration Eligibility:** Registration is blocked if the event is:
  - Full (`RemainingSeats == 0`)
  - Cancelled
  - Already ended (`EventDate < CurrentDate`)
- **No Duplicate Registrations:** A student cannot register for the same event more than once.
- **Ownership & Authorization:** Only the event owner (Organizer) or an Administrator can modify or cancel an event.

---

## 8. Core Data Entities

- `Role`
- `User`
- `Category`
- `Event`
- `EventRegistration`

---

## 9. Example User Flow

1. A **Student** signs in and navigates to the events list.
2. The student filters events (e.g., by category or availability) and opens a specific event details page.
3. The student clicks **Register**; the backend validates capacity, event status/date, and checks for duplicate registration.
4. The **Organizer** views the updated attendee list and updates the event status if needed.