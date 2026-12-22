# Internal Employee Portal

**Internal Employee Portal, Smart Attendance & IT/HR Help Desk**  
ASP.NET Core MVC (.NET 9) · 3-Tier Architecture · ASP.NET Core Identity · EF Core 9 / SQL Server

---

## ⭐ Main Presentation (22 Slides — Primary)

- **[Internal_Employee_Portal_Presentation_Final.pptx](Internal_Employee_Portal_Presentation_Final.pptx)** — **Primary Graduation Project Presentation (22 Slides)**

### Presentation Video
- [Watch Presentation Video](https://drive.google.com/file/d/1B_L3wEujanq3HQ4NLvFbOwC-x6bI_gD1/view?usp=sharing)

### Additional Materials & Summary Version
- [Internal_Employee_Portal_Presentation_15Slides.pptx](Internal_Employee_Portal_Presentation_15Slides.pptx) — Condensed summary deck (15 slides, PowerPoint)
- [Internal_Employee_Portal_Presentation_15Slides.pdf](Internal_Employee_Portal_Presentation_15Slides.pdf) — Condensed summary deck (15 slides, PDF)
- [Internal_Employee_Portal_Project_Booklet.pdf](Internal_Employee_Portal_Project_Booklet.pdf) — Project booklet
- [Internal_Employee_Portal_Infographic_1920x1080.png](Internal_Employee_Portal_Infographic_1920x1080.png) — Project infographic
- [Internal_Employee_Portal_Simple_v18.docx](Internal_Employee_Portal_Simple_v18.docx) — Project documentation (Word)
- [Internal_Employee_Portal_Tasks.pdf](Internal_Employee_Portal_Tasks.pdf) — Tasks breakdown (PDF)
- [ARCHITECTURE.md](ARCHITECTURE.md) · [SRS.md](SRS.md) · [FEATURES.md](FEATURES.md) · [TASKS.md](TASKS.md) · [PRESENTATION-STRENGTHS.md](PRESENTATION-STRENGTHS.md)

---

## Solution Structure

Strict 3-Tier Architecture (`Web → BLL → DAL`):

- **`InternalEmployeePortal.Web`** — ASP.NET Core MVC controllers, ViewModels, Razor views, middleware, DI composition root
- **`InternalEmployeePortal.BLL`** — Business services, DTOs, authorization & workflow rules
- **`InternalEmployeePortal.DAL`** — EF Core `ApplicationDbContext`, Identity entities, repositories, Unit of Work, migrations, seeder

## Quick Start

```bash
dotnet restore InternalEmployeePortal.slnx
dotnet build InternalEmployeePortal.slnx
dotnet run --project InternalEmployeePortal.Web
```

On first startup, the app automatically applies EF Core migrations and seeds the 7 roles, starter departments, and the default SuperAdmin account configured in `InternalEmployeePortal.Web/appsettings.json`:

- **Email:** `superadmin@internalemployeeportal.local`
- **Database:** `InternalEmployeePortalDb` on `(localdb)\MSSQLLocalDB`

---

**DEPI ITC Graduation Project** · Group `ITC_ONL5_SWD5_S2` · Supervised by Eng. Abdelmonem Anwar
