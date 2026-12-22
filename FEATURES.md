# Internal Employee Portal — Feature Summary

**Internal Employee Portal, Attendance & IT/HR Help Desk**
ASP.NET Core MVC (.NET 9) · 3-Tier Architecture · Custom Identity · EF Core 9 / SQL Server

---

## 1. Feature Overview

### 1.1 Authentication & Account

| Feature | Description |
|---|---|
| Custom login screen | Branded card layout — no public sign-up; accounts exist only when HR creates them |
| Deactivation guard | Deactivated employees cannot sign in; a clear message is shown, their data stays intact |
| Brute-force protection | Account locks for 15 minutes after 5 failed attempts |
| Password policy | Minimum 8 characters with upper/lower/digit/symbol enforced by Identity |
| Change password | Self-service screen for every signed-in user |
| Logout | Clears the session cookie and returns to the login page |
| Access control UX | Unauthenticated → Login page; unauthorized → Access Denied page |
| Session identity | Top bar shows the user's real name + role badge (carried as claims) |

### 1.2 Attendance

| Feature | Description |
|---|---|
| Dashboard widget | One-click **Check In / Check Out** with live state: not started → checked in (since HH:mm + late badge) → done for today (in/out times + final status) |
| Late calculation | Check-in after the department's `WorkStartTime` → status **Late** with exact late minutes |
| Half-day detection | Checkout leaving less than half the scheduled shift worked → **Half Day** |
| Missing checkout display | Past days with an open check-in show **Missing Checkout** (derived, stored data untouched) |
| One record per day | Enforced by a unique (employee, date) index; duplicate check-in/out rejected with toasts |
| My Attendance | Monthly log with counters (present / late / half-day / absent / total late minutes) |
| Team Attendance | Department managers see their **direct reports only**, for any date, including "no record" rows |
| Manage Attendance (HR) | All records for a day with department/status/employee filters and paging |
| Audited HR corrections | Edit modal requires a **mandatory audit note**; editor identity stored (`ModifiedByHrId`); row flagged as adjusted; late minutes recalculated from the department schedule |

### 1.3 Help Desk (IT Support & HR Complaints)

| Feature | Description |
|---|---|
| Two routed queues | **IT Support** tickets go to IT staff; **HR Complaints** go to HR staff — enforced in the service layer, not just the UI |
| Priority levels | Low / Medium / High / Urgent with colored badges |
| Status workflow | Open → In Progress → Waiting for User → Resolved → Closed, with a validated transition map (illegal moves rejected; Closed is terminal) |
| Confidential complaints | Only HR complaints can be confidential; visible **only** to the creator, HR Manager and SuperAdmin — hidden even from HR Specialists |
| Assignment | Staff assign tickets to any active member of the ticket's queue; assignment auto-advances Open → In Progress |
| Escalation | Staff flag a ticket for the queue manager (⚡ badge) and clear it when handled |
| Message thread | Requester ↔ staff conversation with timestamps and sender names |
| Internal notes | Staff-only notes rendered in an amber style with an "Internal Note" tag — **never visible to the requester** |
| Smart transitions | Staff reply on an Open ticket → In Progress; creator reply on a Waiting-for-User ticket → back to In Progress |
| Attachments | Up to 5 files per message (5 MB each), whitelisted types (pdf/doc/xls/images/txt/zip), stored per-year/month with original names and sizes |
| Rating & close | After **Resolved**, the creator sees a 1–5 star form with feedback; submitting records the rating, closes the ticket and stamps the close time |
| Ticket inbox | Filters (search, status, priority, category), paging, badges for escalation/confidentiality/rating |

### 1.4 Announcements

| Feature | Description |
|---|---|
| Company-wide notices | HR roles publish to everyone |
| Department targeting | HR can target one department; **DepartmentManagers publish to their own department only** (server ignores spoofed targets) |
| Automatic expiry | Optional expiry date — expired notices vanish from all feeds |
| Relevant feed | Users see company-wide notices plus their own department's; dashboard shows the 5 latest |
| Publish/unpublish | HR Managers + SuperAdmin toggle any notice from a management list |

### 1.5 HR User Administration

| Feature | Description |
|---|---|
| Create employee | Full profile: name, email, phone, job title, department, direct manager, hire date, employment type, work mode, system role, initial password |
| Role guardrails | HR assigns only Employee / DepartmentManager; SuperAdmin assigns all queue roles |
| Employee directory | Search + department/status filters + paging, role and status badges |
| Deactivate / Activate | Blocks login without deleting any history; the SuperAdmin account cannot be deactivated |

### 1.6 Dashboard & Shell

| Feature | Description |
|---|---|
| Sidebar shell | Role-filtered navigation (each role sees only its modules), off-canvas on mobile |
| Top bar | Page title, avatar initial, user name, role badge, password/logout menu |
| Toasts | Every action reports success/error via auto-hiding toasts |
| Confirm dialogs | Destructive actions (deactivate, unpublish) ask for confirmation |
| Status badges | Consistent colored pills for every domain status |

---

## 2. Role Permission Matrix

**EM** = Employee · **DM** = DepartmentManager · **ITS** = ItSupport · **ITM** = ItManager · **HRS** = HrSpecialist · **HRM** = HrManager · **SA** = SuperAdmin

| Capability | EM | DM | ITS | ITM | HRS | HRM | SA |
|---|:-:|:-:|:-:|:-:|:-:|:-:|:-:|
| Sign in, change password, logout | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| Dashboard + announcements feed | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| Check in / check out | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| My Attendance (own log) | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| Team Attendance (direct reports) | — | ✓ | — | — | — | — | ✓ |
| Manage Attendance + HR edits | — | — | — | — | ✓ | ✓ | ✓ |
| Create tickets (IT or HR) | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| View own tickets, reply, attach files | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| IT queue (work IT tickets) | — | — | ✓ | ✓ | — | — | ✓ |
| HR queue (work HR complaints) | — | — | — | — | ✓ | ✓ | ✓ |
| Assign / status / escalate / internal notes | — | — | ✓ IT | ✓ IT | ✓ HR | ✓ HR | ✓ both |
| See confidential complaints | creator | — | — | — | — | ✓ | ✓ |
| Rate & close own resolved ticket | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| Create employees (Employee, DeptMgr roles) | — | — | — | — | ✓ | ✓ | ✓ (all 6 roles) |
| Deactivate / activate employees | — | — | — | — | ✓ | ✓ | ✓ |
| Publish company announcements | — | — | — | — | ✓ | ✓ | ✓ |
| Publish department announcements (own dept) | — | ✓ | — | — | ✓ (any dept) | ✓ (any dept) | ✓ (any dept) |
| Manage/unpublish announcements | — | — | — | — | — | ✓ | ✓ |
| View/manage announcements list | ✓ read | ✓ read | ✓ read | ✓ read | ✓ read | ✓ full | ✓ full |

---

## 3. Screens Inventory

| Module | Screens | Partials |
|---|---|---|
| Shared | — | `_Layout` (dashboard shell), `_AuthLayout` (centered card), `_Sidebar`, `_TopNavbar`, `_NotificationToast`, `_StatusBadge`, `_Pagination`, `_ConfirmModal` |
| Account | Login, Change Password, Access Denied | — |
| Dashboard | Dashboard | `_AttendanceWidget`, `_AnnouncementsFeed` |
| Attendance | My Attendance, Team Attendance, Manage Attendance | `_EditAttendanceModal` |
| Tickets | Ticket List, Create Ticket, Ticket Details | `_TicketMessageItem`, `_TicketActionPanel`, `_TicketRatingForm` |
| Users (HR) | Employees, Create Employee | — |
| Announcements | Feed, Create, Manage | — |

---

## 4. Domain Reference

**System roles (7):** Employee, DepartmentManager, ItSupport, ItManager, HrSpecialist, HrManager, SuperAdmin

**Attendance statuses:** Present · Late · Absent · Half Day · Missing Checkout (derived display)

**Ticket categories:** IT Support · HR Complaint  **Priorities:** Low · Medium · High · Urgent

**Ticket statuses:** Open · In Progress · Waiting for User · Resolved · Closed (terminal)

**Ticket workflow transitions:**

| From | Allowed to |
|---|---|
| Open | In Progress, Waiting for User, Resolved |
| In Progress | Waiting for User, Resolved |
| Waiting for User | In Progress, Resolved |
| Resolved | Closed, In Progress (reopen) |
| Closed | — (terminal) |

**Employment types:** Full Time · Part Time · Intern · Contractor  **Work modes:** On-Site · Remote · Hybrid

---

## 5. Known Scope Boundaries (v1.0)

- Departments are seeded starter data (no department CRUD module).
- No email/push notifications — in-app toasts and feeds only.
- Attendance times rely on the server clock; no timezone-conversion layer.
- Attachment previews are download-only.
