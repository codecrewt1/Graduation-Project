# Internal Employee Portal — Architecture Document

**Internal Employee Portal, Attendance & IT/HR Help Desk**
ASP.NET Core MVC (.NET 9) · 3-Tier Architecture · Custom ASP.NET Core Identity · EF Core 9 / SQL Server

---

## 1. System Overview

Internal Employee Portal follows a strict **3-Tier Architecture**. Each tier is a separate project in the solution, and each layer may only talk to the layer directly below it (`Web → BLL → DAL`). This keeps controllers thin, business rules centralized and testable, and persistence isolated behind repositories.

```text
┌─────────────────────────────────────────────────────────┐
│  1. Presentation Layer (InternalEmployeePortal.Web)                  │
│     ASP.NET Core Web App (MVC)                          │
│     Controllers · ViewModels · Razor Views · JS/CSS     │
└────────────────────────────┬────────────────────────────┘
                             │ calls services (DI)
                             ▼
┌─────────────────────────────────────────────────────────┐
│  2. Business Logic Layer (InternalEmployeePortal.BLL)                │
│     Class Library                                       │
│     Services · DTOs · business rules · permission logic │
└────────────────────────────┬────────────────────────────┘
                             │ repositories / Unit of Work
                             ▼
┌─────────────────────────────────────────────────────────┐
│  3. Data Access Layer (InternalEmployeePortal.DAL)                   │
│     Class Library                                       │
│     Entities · Enums · DbContext · Repositories · Seeder│
└────────────────────────────┬────────────────────────────┘
                             │ EF Core
                             ▼
                    ┌────────────────┐
                    │  SQL Server    │
                    └────────────────┘
```

### 1.1 Reference Rules

| Project | Type | References |
|---|---|---|
| `InternalEmployeePortal.Web` | ASP.NET Core Web App (MVC) | BLL (+ EF Core *Design* for migrations) |
| `InternalEmployeePortal.BLL` | Class Library | DAL |
| `InternalEmployeePortal.DAL` | Class Library | Identity.EntityFrameworkCore, EF Core SqlServer |

The composition root is `InternalEmployeePortal.Web/Program.cs` — the only place where concrete services are wired to interfaces. BLL and DAL know nothing about HTTP.

---

## 2. Solution Structure

```text
InternalEmployeePortal.sln / InternalEmployeePortal.slnx
├── InternalEmployeePortal.Web/
│   ├── Program.cs                  # composition root: DI, Identity cookies, seeding, middleware
│   ├── Controllers/                # Account, Dashboard, Users, Attendance, Tickets, Announcements, Error
│   ├── Models/                     # ViewModels per screen + UI helpers (enum display, badge colors)
│   ├── Infrastructure/             # claims factory + ClaimsPrincipal extensions (ViewerContext)
│   ├── Views/                      # Razor: 2 layouts, 6 shared partials, module views
│   ├── wwwroot/                    # Bootstrap, site.css, site.js, uploaded ticket files
│   └── appsettings.json            # connection string + SuperAdmin seed credentials
├── InternalEmployeePortal.BLL/
│   ├── Common/                     # OperationResult, PagedResultDto<T>, ViewerContext
│   ├── DTOs/                       # Attendance/Ticket/User/Announcement data contracts
│   └── Services/                   # AttendanceService, TicketService, AnnouncementService, UserService
└── InternalEmployeePortal.DAL/
    ├── Constants/RoleNames.cs      # the 7 system roles + role-group sets
    ├── Enums/                      # EmploymentType, WorkMode, AttendanceStatus, TicketCategory/Priority/Status
    ├── Entities/                   # ApplicationUser, ApplicationRole, Department, AttendanceRecord,
    │                               # Ticket, TicketMessage, TicketAttachment, Announcement
    ├── Data/ApplicationDbContext.cs
    ├── Repositories/               # IGenericRepository/GenericRepository, IUnitOfWork/UnitOfWork
    ├── Seeding/DbSeeder.cs         # migrations + roles + SuperAdmin + starter departments
    └── Migrations/                 # EF Core migrations
```

---

## 3. Layers in Detail

### 3.1 Data Access Layer (InternalEmployeePortal.DAL)

- **Entities** — `ApplicationUser` extends Identity's user with HR profile fields (full name, job title, employment type, work mode, hire date, `IsActive`, department, self-referencing `DirectManagerId`). `ApplicationRole` extends Identity's role with a description.
- **ApplicationDbContext** — `IdentityDbContext<ApplicationUser, ApplicationRole, string>`; configures every relationship explicitly. Delete rules: user-linked FKs are `Restrict` (history is never lost), user→department and announcement→department are `SetNull`, ticket→messages and message→attachments cascade. A **unique index on (EmployeeId, Date)** enforces one attendance record per employee per day. `TimeOnly`/`DateOnly` columns map to SQL `time`/`date`.
- **Repositories & Unit of Work** — a generic repository (`IGenericRepository<T>`) offers tracked/untracked reads, predicate searches, nested `Include` paths (e.g. `"Messages.Sender"`), and `GetPagedAsync` (filter + order + page + total count). `IUnitOfWork` exposes typed repositories over one shared context with a single `SaveChangesAsync` — services never touch the `DbContext` directly.
- **DbSeeder** — on first run: applies migrations, creates the 7 roles, the SuperAdmin account (from configuration) and 6 starter departments.

### 3.2 Business Logic Layer (InternalEmployeePortal.BLL)

- **Services** (registered as scoped, interface + implementation):
  - `AttendanceService` — check-in/out, lateness evaluation, month reports, team view, paged HR view, audited correction.
  - `TicketService` — creation with routing/visibility, paged queues, details with internal-note filtering, replies with light workflow automation, status machine, assignment, escalation, rating, assignable-staff lookup.
  - `AnnouncementService` — publish with targeting rules, active feed per user, paged management, activation toggle.
  - `UserService` — employee creation (role guardrails), activation toggle, paged directory, departments/managers/roles pick lists.
- **DTOs** — the only data shapes crossing into the Web layer.
- **Common** — `OperationResult` (success/error/message/id), `PagedResultDto<T>`, and `ViewerContext` (the acting user's id + roles with helpers like `IsItStaff`, `IsHrManager`, `IsTicketStaff`). Controllers build a `ViewerContext` from the authenticated `ClaimsPrincipal`; services perform **all** permission checks against it.

### 3.3 Presentation Layer (InternalEmployeePortal.Web)

- **Controllers** — thin: build view models, call one or two services, map `OperationResult` to `TempData` toasts, redirect.
- **Identity glue** — `AppClaimsPrincipalFactory` enriches the sign-in cookie with `FullName` and `DepartmentId` claims; `ClaimsPrincipalExtensions.ToViewer()` converts the request user into the BLL's `ViewerContext`.
- **Views** — two layouts (`_Layout` dashboard shell, `_AuthLayout` centered card) and shared partials (`_Sidebar` role-filtered, `_TopNavbar`, `_NotificationToast`, `_StatusBadge`, `_Pagination`, `_ConfirmModal`) plus module partials (attendance widget, announcements feed, edit-attendance modal, ticket message/action panel/rating form).
- **UI helpers** — `EnumDisplay` humanizes enums/roles; `BadgeColors` maps statuses to Bootstrap contextual colors.

---

## 4. Authentication & Security Design

### 4.1 Custom Identity (no Identity.UI)

```text
AddIdentity<ApplicationUser, ApplicationRole>()
  ├── password policy: 8+ chars, upper/lower/digit/symbol
  ├── unique email, lockout 5 attempts → 15 minutes
  └── AddEntityFrameworkStores<ApplicationDbContext>()

ConfigureApplicationCookie()
  ├── LoginPath  = /Account/Login      ← our own Razor page
  ├── LogoutPath = /Account/Logout
  ├── AccessDeniedPath = /Account/AccessDenied
  └── cookie: InternalEmployeePortal.Auth, HttpOnly, SameSite=Lax, 8h sliding
```

There is no public registration: the only entry point for new accounts is the HR **Create Employee** screen. Deactivation is checked explicitly at login (`IsActive == false` ⇒ refused).

### 4.2 Authorization — Three Levels

1. **Route level** — `[Authorize]` on controllers plus `[Authorize(Roles = …)]` on restricted actions (HR pages, team attendance, announcement management).
2. **Service level** — every BLL service receives a `ViewerContext` and enforces data-level rules: ticket queues by category, confidential complaints only for creator/HrManager/SuperAdmin, internal notes staff-only, managers restricted to their direct reports/department, HR role-assignment limits.
3. **Database level** — FK delete rules and the unique attendance index protect data integrity regardless of application bugs.

All state-changing requests are POST + antiforgery-validated; destructive UI actions show a shared confirm dialog.

### 4.3 Audit Trail

- Attendance corrections store `ModifiedByHrId` and a mandatory note; the UI flags adjusted rows.
- Tickets keep created/updated/closed timestamps, assignee, escalation flag, rating and feedback.

---

## 5. Ticket Lifecycle (Business Rules)

```text
            ┌──────────────┐   assign / staff reply   ┌──────────────┐
  create ──▶│     Open     │─────────────────────────▶│  In Progress │
            └──────┬───────┘                          └──────┬───────┘
                   │ staff asks for info                     │
                   ▼                                         ▼
            ┌────────────────────┐   user replied  ┌────────────────────┐
            │  Waiting for User  │◀───────────────▶│  In Progress       │
            └────────────────────┘                 └─────────┬──────────┘
                                                             │ staff fixes
                                                             ▼
                          creator rates 1–5 ────▶  ┌────────────────────┐
                          (closes the ticket)      │      Resolved      │
                                                   └─────────┬──────────┘
                                                             │ creator closes
                                                             ▼
                                                  ┌────────────────────┐
                                                  │   Closed (final)   │
                                                  └────────────────────┘
```

- Allowed transitions are encoded as a map in `TicketService`; illegal moves are rejected with a message ("Cannot move a ticket from Closed to InProgress.").
- Confidentiality: only HR complaints can be confidential; visibility is creator + HrManager + SuperAdmin.
- Attachments: ≤ 5 files, ≤ 5 MB each, extension whitelist, stored under `wwwroot/uploads/tickets/<yyyy>/<MM>/<guid><ext>` with original filename + size recorded.

---

## 6. Data Model

```mermaid
erDiagram
    AspNetUsers ||--o{ AspNetUserRoles : "has"
    AspNetRoles ||--o{ AspNetUserRoles : "assigned_to"
    Departments ||--o{ AspNetUsers : "contains"
    AspNetUsers ||--o{ AspNetUsers : "manages (DirectManagerId)"
    AspNetUsers ||--o{ AttendanceRecords : "logs"
    AspNetUsers ||--o{ AttendanceRecords : "adjusts (ModifiedByHrId)"
    AspNetUsers ||--o{ Tickets : "creates"
    AspNetUsers ||--o{ Tickets : "assigned_to"
    Tickets ||--o{ TicketMessages : "has"
    AspNetUsers ||--o{ TicketMessages : "sends"
    Tickets ||--o{ TicketAttachments : "contains"
    TicketMessages ||--o{ TicketAttachments : "includes"
    AspNetUsers ||--o{ Announcements : "publishes"
    Departments ||--o{ Announcements : "targeted_by"

    AspNetUsers {
        string Id PK
        string FullName
        string Email
        string PhoneNumber
        string JobTitle
        int EmploymentType "FullTime, PartTime, Intern, Contractor"
        int WorkMode "OnSite, Remote, Hybrid"
        date HireDate
        bool IsActive
        int DepartmentId FK "nullable"
        string DirectManagerId FK "nullable, self-reference"
    }
    Departments {
        int Id PK
        string Name
        string Description
        time WorkStartTime "lateness reference"
        time WorkEndTime "half-day reference"
    }
    AttendanceRecords {
        int Id PK
        string EmployeeId FK
        date Date "unique with EmployeeId"
        datetime CheckInTime "nullable"
        datetime CheckOutTime "nullable"
        int Status "Present, Late, Absent, HalfDay, MissingCheckout"
        int LateMinutes
        string Notes "nullable"
        string ModifiedByHrId FK "nullable, audit"
    }
    Tickets {
        int Id PK
        string Title
        string Description
        int Category "ItSupport, HrComplaint"
        int Priority "Low, Medium, High, Urgent"
        int Status "Open..Closed"
        bool IsConfidential
        bool IsEscalated
        string CreatedById FK
        string AssignedToId FK "nullable"
        datetime CreatedAt
        datetime UpdatedAt
        datetime ClosedAt "nullable"
        int Rating "nullable 1-5"
        string RatingFeedback "nullable"
    }
    TicketMessages {
        int Id PK
        int TicketId FK
        string SenderId FK
        string MessageBody
        bool IsInternalNote
        datetime CreatedAt
    }
    TicketAttachments {
        int Id PK
        int TicketId FK
        int TicketMessageId FK "nullable"
        string FileName
        string FilePath
        long FileSize
        datetime UploadedAt
    }
    Announcements {
        int Id PK
        string Title
        string Content
        string CreatedById FK
        int TargetDepartmentId FK "nullable = All Company"
        datetime PublishedAt
        datetime ExpiresAt "nullable"
        bool IsActive
    }
```

---

## 7. Request Flow Example — "Employee checks in"

```text
Browser  →  POST /Attendance/CheckIn  (auth cookie + antiforgery token)
  │
  ▼
AttendanceController.CheckIn()            [Authorize] — thin controller
  │  builds ViewerContext from claims
  ▼
AttendanceService.CheckInAsync(userId)    BLL — all rules live here
  │  load today's record + employee.Department
  │  compare DateTime.Now against Department.WorkStartTime
  │  compute Status = Present|Late and LateMinutes
  │  upsert via IUnitOfWork.AttendanceRecords (one record/day)
  ▼
UnitOfWork.SaveChangesAsync()              DAL — EF Core → SQL Server
  │
  ▼
Controller puts result in TempData → redirect to Dashboard
  ▼
Dashboard renders _AttendanceWidget in the "checked in" state + success toast
```

---

## 8. Technology Summary

| Concern | Choice |
|---|---|
| Framework | ASP.NET Core MVC, .NET 9 |
| Language | C# 13, nullable reference types enabled |
| ORM | Entity Framework Core 9 (code-first, migrations) |
| Database | SQL Server (LocalDB in development) |
| Membership | ASP.NET Core Identity — **custom UI**, no Identity.UI |
| UI | Bootstrap 5 + custom CSS (sidebar shell), vanilla JS |
| Solution format | `.sln` (Visual Studio) & `.slnx` (XML solution) |
