using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InternalEmployeePortal.BLL.DTOs;
using InternalEmployeePortal.BLL.Services;
using InternalEmployeePortal.Web.Infrastructure;
using InternalEmployeePortal.Web.Models;

namespace InternalEmployeePortal.Web.Controllers;

[Authorize]
public class AnnouncementsController : Controller
{
    private readonly IAnnouncementService _announcementService;
    private readonly IUserService _userService;

    public AnnouncementsController(IAnnouncementService announcementService, IUserService userService)
    {
        _announcementService = announcementService;
        _userService = userService;
    }

    public async Task<IActionResult> Index()
    {
        var viewer = User.ToViewer();
        var departmentId = User.GetDepartmentIdValue();

        ViewBag.CanCreate = viewer.IsHrAdmin || viewer.IsManager;
        return View(await _announcementService.GetActiveForUserAsync(departmentId));
    }

    [Authorize(Roles = "HrSpecialist,HrManager,SuperAdmin,DepartmentManager")]
    public async Task<IActionResult> Create()
    {
        return View(await BuildCreateViewModelAsync());
    }

    [HttpPost]
    [Authorize(Roles = "HrSpecialist,HrManager,SuperAdmin,DepartmentManager")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AnnouncementCreateViewModel model)
    {
        var viewer = User.ToViewer();
        var ownDepartmentId = User.GetDepartmentIdValue();

        if (!ModelState.IsValid)
        {
            return View(await BuildCreateViewModelAsync(model));
        }

        var result = await _announcementService.CreateAsync(new CreateAnnouncementDto
        {
            Title = model.Title,
            Content = model.Content,
            CreatedById = viewer.UserId,
            TargetDepartmentId = viewer.IsHrAdmin ? model.TargetDepartmentId : ownDepartmentId,
            ExpiresAt = model.ExpiresAt
        }, viewer);

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not publish the announcement.");
            return View(await BuildCreateViewModelAsync(model));
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "HrManager,SuperAdmin")]
    public async Task<IActionResult> Manage(int page = 1)
    {
        return View(await _announcementService.GetAllAsync(page, 10));
    }

    [HttpPost]
    [Authorize(Roles = "HrManager,SuperAdmin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        this.SetResultMessage(await _announcementService.ToggleActiveAsync(id));
        return RedirectToAction(nameof(Manage));
    }

    private async Task<AnnouncementCreateViewModel> BuildCreateViewModelAsync(AnnouncementCreateViewModel? existing = null)
    {
        var model = existing ?? new AnnouncementCreateViewModel();
        var viewer = User.ToViewer();
        model.Departments = await _userService.GetDepartmentsAsync();
        model.LockedToOwnDepartment = !viewer.IsHrAdmin && viewer.IsManager;

        if (model.LockedToOwnDepartment)
        {
            var departmentId = User.GetDepartmentIdValue();
            model.TargetDepartmentId = departmentId;
            model.OwnDepartmentName = model.Departments.FirstOrDefault(d => d.Id == departmentId)?.Name;
        }

        return model;
    }
}
