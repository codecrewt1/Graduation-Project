# Software Requirements Specification — Internal Employee Portal

**Internal Employee Portal, Attendance & IT/HR Help Desk**

| | |
|---|---|
| **Product name** | Internal Employee Portal |
| **Version** | 1.0 |
| **Date** | November 2026 |
| **Platform** | ASP.NET Core MVC (.NET 10), SQL Server |
| **Architecture** | 3-Tier (Presentation → Business Logic → Data Access) |


---


## 1. Introduction

### 1.1 Purpose

This document specifies the functional and non-functional requirements of **Internal Employee Portal**, an internal web application that brings daily employee check-ins/check-outs, IT technical support tickets, HR complaints, and company announcements together in one secure place. It is intended for the development team, testers, and project stakeholders as the authoritative reference for what the system must do.

### 1.2 Scope

Internal Employee Portal serves one organization and provides:

- **Attendance** — one-click check-in/check-out from the dashboard, automatic late-minute calculation against the department's work schedule, personal logs with monthly summaries, manager view of direct reports, and an HR management screen with an audited correction workflow.
- **Help Desk** — a ticket system split into two queues: **IT Support** (technical issues) and **HR Complaints** (workplace issues), with priorities, status workflow, escalation, staff replies, private internal notes, file attachments, and a creator rating after resolution.
- **Announcements** — company-wide and department-targeted notices with automatic expiry.
- **User administration** — HR-only creation of employee accounts (no public sign-up), role assignment, and account deactivation that blocks login while preserving history.

Out of scope for version 1.0: department CRUD management, payroll, leave/vacation requests, real-time notifications (email/push), multi-language UI, and public sign-up.

### 1.3 Definitions and Acronyms

| Term | Meaning |
|---|---|
| **BLL / DAL** | Business Logic Layer / Data Access Layer |
| **EF Core** | Entity Framework Core (ORM) |
| **Identity** | ASP.NET Core Identity — membership system used for accounts, passwords and roles |
| **Internal Note** | A ticket reply written by staff that is invisible to the requester |
| **Queue** | The subset of tickets a staff role can see and work on (IT queue, HR queue) |
| **Confidential complaint** | An HR complaint flagged so only the creator, the HR Manager and the SuperAdmin can see it |
| **SRS** | Software Requirements Specification |

### 1.4 References

- Implementation Plan: Internal Employee Portal (Internal Employee Portal) — project charter document
- ASP.NET Core Identity documentation, Entity Framework Core documentation
- IEEE Std 830-1998 — Recommended Practice for Software Requirements Specifications (structure adapted)

---

## 2. Overall Description

### 2.1 Product Perspective

Internal Employee Portal is a self-contained internal portal for a single organization. It replaces ad-hoc processes (paper attendance, chat-based IT requests, verbal complaints) with a single auditable system. It runs on the company's infrastructure against a SQL Server database and is accessed with a browser from desktop or mobile.

### 2.2 Product Functions (High Level)

1. **Secure sign-in** — email + password with lockout protection; deactivated accounts are refused.
2. **Employee dashboard** — today's attendance widget and the latest announcements at a glance.
3. **Attendance tracking** — automatic lateness computation, monthly personal reports, team oversight for managers, HR corrections with mandatory audit notes.
4. **Help desk** — categorized tickets routed to the correct queue, staff workflow (assign, status, escalate), requester communication with attachments, and satisfaction rating.
5. **Company communication** — targeted announcements with expiry and publisher accountability.
6. **HR administration** — employee account lifecycle from creation to deactivation.

### 2.3 User Classes and Characteristics

| Role | Description | Typical usage |
|---|---|---|
| **Employee** | Regular staff member | Checks in/out, views own attendance, opens tickets, reads announcements |
| **DepartmentManager** | Leads a department | Everything an employee does, plus team attendance and department announcements |
| **ItSupport** | IT queue agent | Works IT tickets (reply, assign, status, escalate, internal notes) |
| **ItManager** | IT queue manager | Same as ItSupport, with team oversight |
| **HrSpecialist** | HR agent | Creates employees, manages attendance, handles non-confidential HR complaints |
| **HrManager** | HR manager | Full HR access **including confidential complaints** and announcement management |
| **SuperAdmin** | System owner | Full access to every module and both queues; seeds the system; creates any role |

### 2.4 Operating Environment

- **Server:** Windows with .NET 10 runtime; SQL Server 2019+ / SQL Server LocalDB for development
- **Client:** any modern browser (Chrome, Edge, Firefox, Safari); responsive layout down to phone widths
- **File storage:** local `wwwroot/uploads` folder for ticket attachments

### 2.5 Design and Implementation Constraints

- **3-Tier architecture is mandatory**: Presentation (InternalEmployeePortal.Web) → Business Logic (InternalEmployeePortal.BLL) → Data Access (InternalEmployeePortal.DAL). Each layer references only the layer directly below it.
- **Custom ASP.NET Core Identity** without the default `Identity.UI` package — every login/users screen is custom-built Razor UI.
- **No public sign-up** — accounts exist only when HR (or SuperAdmin) creates them.
- Controllers must stay thin: no database access or business rules inside controllers; all rules live in BLL services; all persistence goes through repositories/Unit of Work.
- One attendance record per employee per day (enforced by a unique database index).

### 2.6 Assumptions and Dependencies

- The organization deploys one instance; employees are known in advance and onboarded by HR.
- The server clock is trusted for check-in/check-out times and lateness computation.
- Department work schedules (start/end times) are configured by the seeded departments.

---

## 3. Functional Requirements

Requirement IDs: `FR-<module>.<number>`. Priority: **M** = Must, **S** = Should.

### 3.1 Authentication and Account (AUTH)

| ID | Requirement | Pri |
|---|---|---|
| FR-AUTH.1 | The system shall authenticate users with email + password via a custom Login page; there shall be **no public registration**. | M |
| FR-AUTH.2 | The system shall refuse sign-in for accounts with `IsActive = false`, with the message "Your account has been deactivated. Please contact HR." | M |
| FR-AUTH.3 | The system shall lock an account for 15 minutes after 5 consecutive failed sign-in attempts. | M |
| FR-AUTH.4 | Passwords shall be at least 8 characters and contain upper-case, lower-case, digit and symbol. | M |
| FR-AUTH.5 | Email addresses shall be unique across accounts. | M |
| FR-AUTH.6 | The system shall provide a **Change Password** screen for any signed-in user (old password required, confirmation required). | M |
| FR-AUTH.7 | The system shall provide **Logout** that clears the session cookie and returns the user to the login page. | M |
| FR-AUTH.8 | Unauthenticated requests to protected pages shall be redirected to `/Account/Login`; requests a user is not authorized for shall land on `/Account/AccessDenied`. | M |
| FR-AUTH.9 | The signed-in identity shall carry the user's full name and department so the UI shows personal context without extra lookups. | S |

### 3.2 User Management (HR) (USR)

| ID | Requirement | Pri |
|---|---|---|
| FR-USR.1 | Only HrSpecialist, HrManager and SuperAdmin shall access the Employees module. | M |
| FR-USR.2 | HR shall create employee accounts providing: full name, email, phone, job title, department, direct manager, hire date, employment type (Full-Time/Part-Time/Intern/Contractor), work mode (On-Site/Remote/Hybrid), system role, and an initial password. | M |
| FR-USR.3 | HrSpecialist and HrManager may only assign the roles **Employee** and **DepartmentManager**; the SuperAdmin may additionally assign **ItSupport, ItManager, HrSpecialist, HrManager**. SuperAdmin is never assignable from the UI. | M |
| FR-USR.4 | The employees list shall support search (name/email), department filter, status filter (Active/Deactivated) and paging (10 per page). | M |
| FR-USR.5 | HR shall **deactivate/reactivate** accounts. Deactivation blocks login immediately but preserves all past attendance and tickets. | M |
| FR-USR.6 | The SuperAdmin account shall never be deactivatable. | M |

### 3.3 Attendance (ATT)

| ID | Requirement | Pri |
|---|---|---|
| FR-ATT.1 | The dashboard shall provide one-click **Check In** and **Check Out** and display today's state (not started / checked in since HH:mm / completed). | M |
| FR-ATT.2 | The system shall store one attendance record per employee per day (check-in time, check-out time, status, late minutes). | M |
| FR-ATT.3 | A check-in after the employee's department `WorkStartTime` shall mark the day **Late** with `LateMinutes` = minutes past the start time; on-time check-ins are **Present**. | M |
| FR-ATT.4 | A second check-in (or second check-out) on the same day shall be rejected with a clear message. | M |
| FR-ATT.5 | On check-out: if the day is already Late it stays Late; otherwise, if the worked duration is less than half the scheduled shift the status becomes **HalfDay**, else **Present**. | S |
| FR-ATT.6 | Past days with a check-in but no check-out shall be **displayed** as *Missing Checkout* without rewriting stored data. | S |
| FR-ATT.7 | **My Attendance** shall show a monthly log (date, check-in, check-out, status, late minutes, notes) with counters for present/late/half/absent days and total late minutes. | M |
| FR-ATT.8 | **Team Attendance** (DepartmentManager, SuperAdmin) shall list the manager's direct reports for a chosen date with their check-in/out, status and lateness, including reports with no record ("No record"). | M |
| FR-ATT.9 | **Manage Attendance** (HR) shall list all records for a day with department, status and employee-name filters, plus paging. | M |
| FR-ATT.10 | HR shall correct a record (check-in time, check-out time, status) **only with a mandatory audit note**; the system shall store which HR user made the change (`ModifiedByHrId`) and mark the row as adjusted in the UI. | M |
| FR-ATT.11 | When HR sets the status to Late with a check-in time, the system shall recalculate late minutes from the department schedule; non-late statuses reset late minutes to 0. | S |

### 3.4 Help Desk / Tickets (TKT)

| ID | Requirement | Pri |
|---|---|---|
| FR-TKT.1 | Any signed-in user shall create a ticket choosing: title, **category** (IT Support or HR Complaint), **priority** (Low/Medium/High/Urgent), description, and optional attachments. New tickets start **Open** and unassigned. | M |
| FR-TKT.2 | **Routing:** IT tickets shall be visible/workable to ItSupport, ItManager and SuperAdmin; HR complaints to HrSpecialist, HrManager and SuperAdmin. Other users see only their own tickets. | M |
| FR-TKT.3 | The **confidential** flag shall be allowed only on HR complaints (attempting it on an IT ticket is rejected). A confidential complaint is visible only to its creator, HrManager and SuperAdmin — hidden from HrSpecialist. | M |
| FR-TKT.4 | Ticket statuses: **Open → In Progress → Waiting for User → Resolved → Closed**, with the allowed transitions: Open → {In Progress, Waiting for User, Resolved}; In Progress → {Waiting for User, Resolved}; Waiting for User → {In Progress, Resolved}; Resolved → {Closed, In Progress}; Closed is terminal. Invalid transitions shall be rejected with a clear message. | M |
| FR-TKT.5 | Only queue staff may change status; the **creator** may close their own ticket while it is Resolved. | M |
| FR-TKT.6 | Staff may **assign** a ticket to any active member of the ticket's queue; assignment on an Open ticket moves it to In Progress. | M |
| FR-TKT.7 | Staff may **escalate** a ticket (visible ⚡ badge) and clear the escalation. | S |
| FR-TKT.8 | Any participant may **reply** with a message and optional attachments; staff may mark a reply as an **Internal Note**, which is never rendered for the requester. Employees cannot post internal notes. | M |
| FR-TKT.9 | A staff reply on an Open ticket shall move it to In Progress; a creator reply on a Waiting-for-User ticket shall move it back to In Progress. Closed tickets accept no further replies. | S |
| FR-TKT.10 | Attachments: up to 5 files per submission, 5 MB each, allowed types pdf/doc(x)/xls(x)/png/jpg/jpeg/gif/txt/zip; stored with original filename, size and upload time. | M |
| FR-TKT.11 | When a ticket is **Resolved**, the creator shall see a 1–5 star rating form with optional feedback; submitting it records the rating, **closes** the ticket and stamps the close time. | M |
| FR-TKT.12 | The ticket list shall support search (title / ticket number), status, priority and category filters, paging, and show badges for status, priority, escalation, confidentiality and rating. | M |

### 3.5 Announcements (ANN)

| ID | Requirement | Pri |
|---|---|---|
| FR-ANN.1 | All signed-in users shall see an announcements feed and the 5 most recent notices on the dashboard. | M |
| FR-ANN.2 | HR roles shall publish announcements targeting **All Company** or a specific department; DepartmentManagers shall publish **only to their own department** (the UI locks the selector and the server ignores a spoofed target). | M |
| FR-ANN.3 | An announcement shall have title, content, publisher, target, publish time and optional **expiry date**. | M |
| FR-ANN.4 | The feed shall show only announcements that are active, already published, and not expired; expired/unpublished ones disappear automatically. | M |
| FR-ANN.5 | HrManager and SuperAdmin shall **unpublish/republish** any announcement from a management list. | M |
| FR-ANN.6 | Employees and IT staff shall not create or manage announcements. | M |

### 3.6 Dashboard (DSH)

| ID | Requirement | Pri |
|---|---|---|
| FR-DSH.1 | The dashboard shall show the attendance widget reflecting one of three states: no record today → Check In button; checked in → Check Out button with check-in time and late badge; finished → today's in/out times and final status. | M |
| FR-DSH.2 | The dashboard shall show the employee's department work hours and the 5 latest announcements relevant to them (company-wide or their department). | M |

---

## 4. Non-Functional Requirements

| ID | Category | Requirement |
|---|---|---|
| NFR-1 | **Security** | Authentication via signed, HttpOnly, SameSite=Lax cookies (8-hour sliding expiry). Passwords hashed by ASP.NET Core Identity (never stored in plain text). All state-changing POSTs require a valid antiforgery token. All authorization enforced server-side (role attributes + service-level viewer checks), never by hiding UI only. |
| NFR-2 | **Authorization integrity** | Permission checks exist at three levels: page-level role attributes, service-level visibility rules (queue/confidential logic), and database relationship constraints. Confidential data cannot leak through direct URL access. |
| NFR-3 | **Auditability** | HR attendance corrections store the editor identity and a mandatory note. Tickets keep full timestamps (created/updated/closed), the assignee, escalation state and rating. |
| NFR-4 | **Data integrity** | One attendance record per employee/day enforced by a unique index; FK relationships use Restrict/SetNull rules preventing orphaned or cascading-loss of history; deactivation never deletes data. |
| NFR-5 | **Usability** | Responsive Bootstrap 5 UI with role-filtered sidebar, confirmation dialogs for destructive actions, toast feedback for every action result, colored status badges, and empty states for all lists. |
| NFR-6 | **Performance** | List screens are server-side paged (10 rows). Queries run against indexed columns; common lookups (user by email/id) use indexed Identity columns. |
| NFR-7 | **Maintainability** | Strict 3-tier separation; controllers contain no business logic; repositories isolate persistence; enums/constants centralize domain vocabulary; nullable reference types enabled. |
| NFR-8 | **Testability** | Every module and permission rule is verifiable manually per role: the application boots against a seeded database and all flows are exercised through the UI (login, attendance, tickets, announcements, HR administration). |
| NFR-9 | **Portability (dev)** | Works with SQL Server LocalDB out of the box; connection string and SuperAdmin credentials are configuration, not code. |

---

## 5. External Interfaces

### 5.1 User Interfaces

- **Auth layout** — centered card used by Login and Access Denied.
- **Application layout** — fixed sidebar (role-filtered navigation, off-canvas on mobile), top bar (page title, user name, role badge, change password, logout), content area, toast notifications, shared confirm modal.
- Screens: Login, AccessDenied, ChangePassword, Dashboard, My Attendance, Team Attendance, Manage Attendance, My Tickets, Ticket Create, Ticket Details, Employees, Employee Create, Announcements, Announcement Create, Manage Announcements.

### 5.2 Data Interfaces

- SQL Server database `InternalEmployeePortalDb` (tables for Identity + departments, attendance records, tickets, ticket messages, ticket attachments, announcements).
- Local file system for ticket attachments under `wwwroot/uploads/tickets/<year>/<month>/`.

### 5.3 Startup Seeding (first run)

- Applies all EF Core migrations automatically.
- Creates the 7 system roles, the SuperAdmin account (from configuration), and 6 starter departments (Information Technology, Human Resources, Finance, Sales, Operations, Marketing) so HR can onboard immediately.

---

## 6. Key Use Cases

| # | Use case | Primary actor | Summary |
|---|---|---|---|
| UC-1 | Sign in | All | Employee authenticates; deactivated/locked accounts are refused |
| UC-2 | Check in / out | All | One-click daily attendance from the dashboard |
| UC-3 | View my attendance | All | Monthly log + summary counters |
| UC-4 | Review team attendance | DepartmentManager | Direct reports' status for a date |
| UC-5 | Correct attendance | HrSpecialist/HrManager | Edit times/status with mandatory audit note |
| UC-6 | Create employee | HR | New account with department, manager, role, initial password |
| UC-7 | Deactivate employee | HR | Block login, keep history |
| UC-8 | Open IT ticket | All | Report a technical issue into the IT queue |
| UC-9 | Open HR complaint | All | File a workplace complaint (optionally confidential) |
| UC-10 | Work a ticket | IT/HR staff | Reply, assign, change status, escalate, internal notes |
| UC-11 | Rate resolved ticket | Ticket creator | 1–5 stars + feedback; ticket closes |
| UC-12 | Publish announcement | HR / DepartmentManager | Company-wide or department notice with optional expiry |
| UC-13 | Manage announcements | HrManager/SuperAdmin | Unpublish/republish notices |
| UC-14 | Change password | All | Self-service credential update |

---

## 7. Verification

The system was verified manually per role against the seeded database: sign-in rules (wrong password, deactivated account), attendance check-in/out and HR corrections with audit notes, the full ticket lifecycle including queue and confidential-visibility rules, and announcement targeting/expiry — all exercised through the real UI over HTTP.
