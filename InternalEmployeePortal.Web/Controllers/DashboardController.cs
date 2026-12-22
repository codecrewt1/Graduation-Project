using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InternalEmployeePortal.BLL.Services;
using InternalEmployeePortal.Web.Infrastructure;
using InternalEmployeePortal.Web.Models;

namespace InternalEmployeePortal.Web.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly IAttendanceService _attendanceService;
    private readonly IAnnouncementService _announcementService;
    private readonly IUserService _userService;

    public DashboardController(
        IAttendanceService attendanceService,
        IAnnouncementService announcementService,
        IUserService userService)
    {
        _attendanceService = attendanceService;
        _announcementService = announcementService;
        _userService = userService;
    }

    public async Task<IActionResult> Index()
    {
        var viewer = User.ToViewer();
        var departmentId = User.GetDepartmentIdValue();

        var record = await _attendanceService.GetTodayRecordAsync(viewer.UserId);

        var widget = new AttendanceWidgetViewModel { Record = record };
        if (departmentId.HasValue)
        {
            var department = (await _userService.GetDepartmentsAsync())
                .FirstOrDefault(d => d.Id == departmentId.Value);
            if (department != null)
            {
                widget.WorkStartTime = department.WorkStartTime;
                widget.WorkEndTime = department.WorkEndTime;
            }
        }

        var model = new DashboardViewModel
        {
            FullName = User.GetFullName() ?? User.Identity?.Name ?? "",
            Widget = widget,
            Announcements = await _announcementService.GetActiveForUserAsync(departmentId, 5)
        };

        return View(model);
    }
}
