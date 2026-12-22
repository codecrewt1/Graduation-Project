using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InternalEmployeePortal.BLL.DTOs;
using InternalEmployeePortal.BLL.Services;
using InternalEmployeePortal.DAL.Enums;
using InternalEmployeePortal.Web.Infrastructure;
using InternalEmployeePortal.Web.Models;

namespace InternalEmployeePortal.Web.Controllers;

[Authorize]
public class AttendanceController : Controller
{
    private readonly IAttendanceService _attendanceService;
    private readonly IUserService _userService;

    public AttendanceController(IAttendanceService attendanceService, IUserService userService)
    {
        _attendanceService = attendanceService;
        _userService = userService;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn()
    {
        this.SetResultMessage(await _attendanceService.CheckInAsync(User.ToViewer().UserId));
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut()
    {
        this.SetResultMessage(await _attendanceService.CheckOutAsync(User.ToViewer().UserId));
        return RedirectToAction("Index", "Dashboard");
    }

    public async Task<IActionResult> MyAttendance(int? year, int? month)
    {
        var now = DateTime.Now;
        var model = new MyAttendanceViewModel
        {
            Year = year ?? now.Year,
            Month = month ?? now.Month
        };

        (model.Records, model.Summary) = await _attendanceService.GetMyAttendanceAsync(User.ToViewer().UserId, model.Year, model.Month);
        return View(model);
    }

    [Authorize(Roles = "DepartmentManager,SuperAdmin")]
    public async Task<IActionResult> TeamAttendance(DateOnly? date)
    {
        var model = new TeamAttendanceViewModel { Date = date ?? DateOnly.FromDateTime(DateTime.Now) };
        model.Rows = await _attendanceService.GetTeamAttendanceAsync(User.ToViewer().UserId, model.Date);
        return View(model);
    }

    [Authorize(Roles = "HrSpecialist,HrManager,SuperAdmin")]
    public async Task<IActionResult> ManageAttendance(DateOnly? date, int? departmentId, AttendanceStatus? status, string? search, int page = 1)
    {
        var model = new ManageAttendanceViewModel
        {
            Date = date ?? DateOnly.FromDateTime(DateTime.Now),
            DepartmentId = departmentId,
            Status = status,
            Search = search,
            Departments = await _userService.GetDepartmentsAsync(),
            Records = await _attendanceService.GetAllAttendanceAsync(
                date ?? DateOnly.FromDateTime(DateTime.Now), departmentId, status, search, page, 10)
        };
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = "HrSpecialist,HrManager,SuperAdmin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(AttendanceAdjustViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "The audit note is required to adjust an attendance record.";
            return RedirectToAction(nameof(ManageAttendance));
        }

        var result = await _attendanceService.AdjustAttendanceAsync(new AdjustAttendanceDto
        {
            RecordId = model.RecordId,
            CheckInTime = model.CheckInTime,
            CheckOutTime = model.CheckOutTime,
            Status = model.Status,
            Note = model.Note
        }, User.ToViewer().UserId);

        this.SetResultMessage(result);
        return RedirectToAction(nameof(ManageAttendance));
    }
}
