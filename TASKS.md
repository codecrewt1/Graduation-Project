# توزيع مهام العمل — مشروع Internal Employee Portal

**اسم المشروع:** Internal Employee Portal (Internal Employee Portal, Attendance & IT/HR Help Desk)  
**التقنيات:** ASP.NET Core MVC (.NET 9) — Entity Framework Core — SQL Server — ASP.NET Core Identity  
**قائد الفريق:** Salah  
**أعضاء الفريق:** Salah, Yousab, Azza, Alshaimaa, Tamer  

---

## ملخص توزيع الأدوار

| الاسم | النطاق المسؤول عنه |
|---|---|
| **Salah (Team Leader)** | تأسيس المعمارية (3-Tier)، إعداد طبقة قاعدة البيانات (`InternalEmployeePortal.DAL`)، الـ Repositories وUnit of Work، الـ Seeding، إعداد SQL Server، وإدارة الدمج |
| **Yousab** | نظام الحسابات والهوية (`Account` & `Claims`)، الأدوات المشتركة (`BLL/Common`)، ووحدة الحضور والانصراف (`Attendance`) كاملة |
| **Azza** | وحدة مكتب الدعم الفني وشكاوى الموظفين (`Help Desk / Tickets`) كاملة |
| **Alshaimaa** | وحدة إدارة الموظفين (`HR Users`) ووحدة الإعلانات الداخلية (`Announcements`) |
| **Tamer** | الواجهة العامة والـ Layouts، الـ Shared Partials، وحدة الداشبورد (`Dashboard`)، الاختبار (`QA`)، والتوثيق |

---

## 1. Salah (Team Leader) — المعمارية وطبقة قاعدة البيانات (`DAL`)

### 1.1 تأسيس المشروع والربط (`Solution & Composition Root`)
- إنشاء الحل `InternalEmployeePortal.slnx` وتقسيمه إلى ثلاث طبقات (`InternalEmployeePortal.Web`، `InternalEmployeePortal.BLL`، `InternalEmployeePortal.DAL`) وضبط المراجع (`ProjectReferences`) باتجاه واحد فقط (`Web -> BLL -> DAL`).
- إعداد `InternalEmployeePortal.Web/Program.cs`:
  - ربط `ApplicationDbContext` بقاعدة بيانات SQL Server عبر `appsettings.json`.
  - تسجيل `IUnitOfWork` وخدمات الطبقة الوسطى (`IAttendanceService`, `ITicketService`, `IAnnouncementService`, `IUserService`) بنطاق `Scoped`.
  - إعداد خيارات ASP.NET Core Identity (سياسة كلمة المرور، البريد الفريد، قفل الحساب بعد 5 محاولات لمدة 15 دقيقة) وإعدادات Cookie الجلسة (`InternalEmployeePortal.Auth`).
  - ضبط ترتيب الـ Middleware Pipeline واستدعاء `DbSeeder.SeedAsync` عند التشغيل.

### 1.2 قاعدة البيانات وطبقة الوصول للبيانات (`InternalEmployeePortal.DAL`)
- `Data/ApplicationDbContext.cs`:
  - تعريف الجداول (`Departments`, `AttendanceRecords`, `Tickets`, `TicketMessages`, `TicketAttachments`, `Announcements`).
  - كتابة قواعد Fluent API في `OnModelCreating`:
    - تحديد قواعد الحذف (`Restrict`, `SetNull`, `Cascade`) لمنع فقدان البيانات التاريخية أو حدوث تضارب في مسارات الحذف داخل SQL Server.
    - إنشاء فهرس فريد مركب (`Unique Index`) على `(EmployeeId, Date)` في جدول الحضور لمنع تكرار التسجيل في نفس اليوم.
- `Repositories/`:
  - `IGenericRepository.cs` و`GenericRepository.cs`: تنفيذ دوال القراءة (`GetByIdAsync`, `GetAllAsync`, `FindAllAsync`, `FirstOrDefaultAsync`, `AnyAsync`, `CountAsync`) مع استخدام `AsNoTracking()` لتحسين الأداء، ودوال الربط (`Include` بالخصائص وبالمسارات النصية)، ودالة `GetPagedAsync` لتقسيم الصفحات (`Skip/Take`).
  - `IUnitOfWork.cs` و`UnitOfWork.cs`: تجميع مستودعات الجداول السبعة على نفس الـ `DbContext` وتوفير نقطة حفظ موحدة (`SaveChangesAsync`).
- `Seeding/DbSeeder.cs` و`Migrations/`:
  - توليد الـ Migration الأولى (`InitialCreate`) وتشغيل `Database.MigrateAsync()` تلقائياً.
  - زرع الأدوار السبعة (`RoleNames.All`)، وحساب `SuperAdmin` الافتراضي، والأقسام الستة المبدئية بمواعيد عملها.
- `Constants/RoleNames.cs` و`Entities/ApplicationRole.cs`:
  - تعريف ثوابت الأدوار السبعة ومجموعاتها (`Assignable`, `All`, `HrAdmins`, `HrStaff`, `ItStaff`, `TicketStaff`) وتوسيع `IdentityRole` بحقل `Description`.

### 1.3 القيادة ومراجعة الكود
- توزيع المهام، مراجعة الكود قبل الدمج، تشغيل قاعدة البيانات (`MSSQLLocalDB`) على الجهاز الرئيسي، وإعداد ملف `ARCHITECTURE.md`.

---

## 2. Yousab — نظام الحسابات والأمان، الأدوات المشتركة، ووحدة الحضور والانصراف

### 2.1 نظام الحسابات والأمان (`Authentication, Claims & Errors`)
- `InternalEmployeePortal.Web/Infrastructure/Claims.cs`:
  - `AppClaimsPrincipalFactory`: حقن `FullName` و`DepartmentId` داخل الـ Cookie وقت تسجيل الدخول لتقليل استعلامات قاعدة البيانات.
  - `ClaimsPrincipalExtensions`: دوال `GetFullName()`, `GetDepartmentIdValue()`, و`ToViewer()` لبناء كائن الصلاحيات `ViewerContext`.
  - `ControllerExtensions`: دالة `SetResultMessage` لتمرير رسائل النجاح والخطأ إلى `TempData`.
- `InternalEmployeePortal.Web/Controllers/AccountController.cs` و`ErrorController.cs`:
  - `Login` (GET/POST): التحقق من تفعيل الحساب (`IsActive`) قبل السماح بالدخول، وتطبيق قفل الحساب عند تكرار الخطأ.
  - `Logout` (POST مع `ValidateAntiForgeryToken`)، و`ChangePassword` (GET/POST مع تحديث الجلسة عبر `RefreshSignInAsync`)، و`AccessDenied`.
- شاشات `Views/Account/` (`Login.cshtml`, `ChangePassword.cshtml`, `AccessDenied.cshtml`) و`Views/Shared/Error.cshtml`.

### 2.2 الأدوات المشتركة في طبقة المنطق (`InternalEmployeePortal.BLL/Common`)
- `OperationResult.cs`: تغليف نتيجة أي عملية (`Success`, `SuccessMessage`, `ErrorMessage`, `ResultId`).
- `PagedResultDto.cs`: نموذج موحد لنتائج الصفحات (`Items`, `Page`, `PageSize`, `TotalCount`, `TotalPages`, `HasPrevious`, `HasNext`).
- `ViewerContext.cs`: تمثيل المستخدم الحالي وأدواره للتحقق من الصلاحيات داخل الخدمات (`IsSuperAdmin`, `IsManager`, `IsHrManager`, `IsHrAdmin`, `IsHrStaff`, `IsItStaff`, `IsTicketStaff`).

### 2.3 وحدة الحضور والانصراف (`Attendance Module`)
- **طبقة البيانات:** `Enums/AttendanceStatus.cs` (`Present`, `Late`, `Absent`, `HalfDay`, `MissingCheckout`)، `Entities/Department.cs`، و`Entities/AttendanceRecord.cs`.
- **طبقة المنطق (`BLL`):** `DTOs/AttendanceDtos.cs` و`Services/AttendanceService.cs`:
  - `CheckInAsync` و`CheckOutAsync`: التحقق من عدم التكرار، حساب دقائق التأخير مقارنة بـ `WorkStartTime` للقسم، وحساب `HalfDay` عند الانصراف قبل نصف مدة الشيفت.
  - `GetTodayRecordAsync` و`GetMyAttendanceAsync`: استخراج السجل الشهري وحساب العدادات (`PresentDays`, `LateDays`, `HalfDays`, `AbsentDays`, `MissingCheckouts`, `TotalLateMinutes`).
  - `GetTeamAttendanceAsync`: عرض حالة حضور المرؤوسين المباشرين للمدير في تاريخ محدد شاملة من لم يسجل حضوراً.
  - `GetAllAttendanceAsync` و`AdjustAttendanceAsync`: شاشة إدارة الحضور للـ HR مع الفلترة والـ Paging، وإلزامية كتابة `Note` للتدقيق وتسجيل `ModifiedByHrId` وإعادة حساب التأخير.
  - `GetDisplayStatus`: استنتاج حالة `MissingCheckout` عند العرض للأيام السابقة المفتوحة دون تعديل السجل المخزن.
- **طبقة العرض (`Web`):** `Controllers/AttendanceController.cs` وشاشات `Views/Attendance/` (`MyAttendance.cshtml`, `TeamAttendance.cshtml`, `ManageAttendance.cshtml`, `Partials/_EditAttendanceModal.cshtml`).

---

## 3. Azza — وحدة مكتب الدعم الفني وشكاوى الموظفين (`Help Desk / Tickets`)

### 3.1 نموذج البيانات والـ Enums (`DAL`)
- `Enums/TicketCategory.cs` (`ItSupport`, `HrComplaint`)، `TicketPriority.cs` (`Low`, `Medium`, `High`, `Urgent`)، و`TicketStatus.cs` (`Open`, `InProgress`, `WaitingForUser`, `Resolved`, `Closed`).
- `Entities/Ticket.cs`: بيانات التذكرة، التصعيد (`IsEscalated`)، السرية (`IsConfidential`)، التقييم (`Rating`, `RatingFeedback`)، وتواريخ الإنشاء والتحديث والإغلاق.
- `Entities/TicketMessage.cs`: ردود المحادثة والملاحظات الداخلية (`IsInternalNote`).
- `Entities/TicketAttachment.cs`: بيانات الملفات المرفقة بالتذكرة أو بالردود.

### 3.2 منطق عمل التذاكر (`BLL`)
- `DTOs/TicketDtos.cs`: عقود البيانات (`TicketListItemDto`, `TicketDetailDto`, `TicketCreateDto`, `TicketMessageCreateDto`, `TicketRateDto`, `TicketFilterDto`).
- `Services/TicketService.cs`:
  - **توجيه الصفوف والسرية:** قصر تذاكر IT على `ItStaff`، وشكاوى HR على `HrStaff`، وحجب الشكاوى السرية عن `HrSpecialist` (متاحة للمنشئ و`HrManager` و`SuperAdmin` فقط).
  - **إدارة الحالات (`AllowedTransitions`):** منع الانتقالات غير الصالحة وقفل التذكرة نهائياً عند `Closed`.
  - **المحادثة والملاحظات:** حجب `IsInternalNote` عن منشئ التذكرة، والأتمتة التلقائية عند التعيين أو الرد (`Open -> InProgress`, `WaitingForUser -> InProgress`).
  - **التعيين والتصعيد والتقييم:** التحقق من تبعية الموظف للفريق المختص عند التعيين، وإتاحة التقييم (1–5 نجوم) للمنشئ عند حالة `Resolved` مع إغلاق التذكرة تلقائياً.

### 3.3 الكنترولر والشاشات ومعالجة الملفات (`Web`)
- `Controllers/TicketsController.cs`:
  - إجراءات العرض والإدارة (`Index`, `Create`, `Details`, `AddMessage`, `ChangeStatus`, `Assign`, `Escalate`, `Rate`).
  - دالة `SaveAttachmentsAsync`: التحقق من الحد الأقصى للملفات (5 ملفات)، الحجم (5 MB)، والامتدادات المسموحة، وتخزينها بأسماء `GUID` في `wwwroot/uploads/tickets/{yyyy}/{MM}/`.
- شاشات `Views/Tickets/` (`Index.cshtml`, `Create.cshtml`, `Details.cshtml`) والـ Partials (`_TicketActionPanel.cshtml`, `_TicketMessageItem.cshtml`, `_TicketRatingForm.cshtml`).

---

## 4. Alshaimaa — إدارة الموظفين (`HR Users`) والإعلانات الداخلية (`Announcements`)

### 4.1 وحدة إدارة الموظفين (`HR Users`)
- **طبقة البيانات (`DAL`):**
  - `Enums/EmploymentType.cs` (`FullTime`, `PartTime`, `Intern`, `Contractor`) و`Enums/WorkMode.cs` (`OnSite`, `Remote`, `Hybrid`).
  - `Entities/ApplicationUser.cs`: توسيع `IdentityUser` ببيانات الموظف (`FullName`, `JobTitle`, `HireDate`, `IsActive`, `DepartmentId`) وعلاقة الـ Self-Reference مع المدير المباشر (`DirectManagerId`).
- **طبقة المنطق (`BLL`):** `DTOs/UserDtos.cs` و`Services/UserService.cs`:
  - `CreateEmployeeAsync`: التحقق من عدم تكرار البريد، وتطبيق قيود الأدوار (الـ HR ينشئ `Employee` و`DepartmentManager` فقط، والـ `SuperAdmin` ينشئ كافة الأدوار القابلة للتعيين).
  - `ToggleActiveAsync`: تفعيل وتعطيل الحساب مع حماية حساب `SuperAdmin` من التعطيل والحفاظ على سجل الموظف التاريخي.
  - `GetAllUsersAsync`, `GetDepartmentsAsync`, `GetManagersAsync`, `GetAssignableRolesAsync`.
- **طبقة العرض (`Web`):** `Controllers/UsersController.cs` (مقيد لأدوار `HrSpecialist, HrManager, SuperAdmin`) وشاشات `Views/Users/` (`Index.cshtml`, `Create.cshtml`).

### 4.2 وحدة الإعلانات الداخلية (`Announcements`)
- **طبقة البيانات (`DAL`):** `Entities/Announcement.cs` (عنوان، محتوى، ناشر، القسم المستهدف `TargetDepartmentId`، تاريخ النشر، تاريخ الانتهاء `ExpiresAt`، وحالة التفعيل `IsActive`).
- **طبقة المنطق (`BLL`):** `DTOs/AnnouncementDtos.cs` و`Services/AnnouncementService.cs`:
  - `CreateAsync`: السماح لـ HR بالنشر العام أو لقسم محدد، وقصر `DepartmentManager` على قسمه فقط مع التحقق من ذلك في السيرفر.
  - `GetActiveForUserAsync`: فلترة الإعلانات النشطة وغير المنتهية الموجهة للشركة أو لقسم المستخدم.
  - `GetAllAsync` و`ToggleActiveAsync` لإدارة النشر والإيقاف.
- **طبقة العرض (`Web`):** `Controllers/AnnouncementsController.cs` وشاشات `Views/Announcements/` (`Index.cshtml`, `Create.cshtml`, `Manage.cshtml`).

---

## 5. Tamer — الواجهة العامة، الداشبورد، المكونات المشتركة، والاختبار (`UI/UX, Dashboard & QA`)

### 5.1 التصميم والـ Layouts (`Shell, CSS & JS`)
- `Views/Shared/_Layout.cshtml` و`_AuthLayout.cshtml` و`_ViewImports.cshtml` و`_ViewStart.cshtml` و`_ValidationScriptsPartial.cshtml`.
- `wwwroot/css/site.css` و`wwwroot/js/site.js`: تنسيق القائمة الجانبية (`Sidebar`) المتجاوبة مع الشاشات الصغيرة، الشريط العلوي، الكروت، وإدارة إشعارات الـ Toast ونوافذ التأكيد.

### 5.2 الـ ViewModels ومساعدات العرض (`Models`)
- `InternalEmployeePortal.Web/Models/ViewModels.cs`: بناء كافة الـ ViewModels لشاشات الحسابات، الموظفين، الحضور، التذاكر، الإعلانات، والداشبورد مع قواعد التحقق (`Data Annotations`).
- `InternalEmployeePortal.Web/Models/UiHelpers.cs` و`ErrorViewModel.cs`: تنسيق أسماء الـ Enums والأدوار (`EnumDisplay`) وتوحيد ألوان الشارات (`BadgeColors`).

### 5.3 المكونات المشتركة (`Views/Shared/Partials/`)
- `_Sidebar.cshtml`: بناء القائمة الجانبية وتصفية الروابط حسب صلاحيات الدور الحالي.
- `_TopNavbar.cshtml`: عرض عنوان الصفحة واسم المستخدم وشارة الدور وقائمة الحساب.
- `_NotificationToast.cshtml`, `_StatusBadge.cshtml`, `_Pagination.cshtml`, و`_ConfirmModal.cshtml`.

### 5.4 وحدة الداشبورد (`Dashboard`)
- `Controllers/DashboardController.cs`: تجميع حالة الحضور اليومية، مواعيد عمل القسم، وأحدث 5 إعلانات ذات صلة بالمستخدم.
- شاشات `Views/Dashboard/` (`Index.cshtml`, `Partials/_AttendanceWidget.cshtml`, `Partials/_AnnouncementsFeed.cshtml`).

### 5.5 الاختبار والتوثيق (`QA & Documentation`)
- اختبار كافة السيناريوهات يدوياً عبر المتصفح على مستوى الأدوار السبعة والتحقق من صلاحيات الوصول ومنع الثغرات.
- إعداد ومراجعة مستندات `FEATURES.md` و`SRS.md`.

