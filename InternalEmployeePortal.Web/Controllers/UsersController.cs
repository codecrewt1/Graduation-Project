using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using InternalEmployeePortal.BLL.DTOs;
using InternalEmployeePortal.BLL.Services;
using InternalEmployeePortal.DAL.Constants;
using InternalEmployeePortal.Web.Infrastructure;
using InternalEmployeePortal.Web.Models;

namespace InternalEmployeePortal.Web.Controllers;

[Authorize(Roles = "HrSpecialist,HrManager,SuperAdmin")]
public class UsersController : Controller
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService) => _userService = userService;

    public async Task<IActionResult> Index(string? search, int? departmentId, bool? status, int page = 1)
    {
        var model = new UserIndexViewModel
        {
            Search = search,
            DepartmentId = departmentId,
            Status = status,
            CanAssignStaffRoles = User.ToViewer().IsSuperAdmin,
            Departments = await _userService.GetDepartmentsAsync(),
            Users = await _userService.GetAllUsersAsync(search, departmentId, status, page, 10)
        };
        return View(model);
    }

    public async Task<IActionResult> Create()
    {
        return View(await BuildCreateViewModelAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(await BuildCreateViewModelAsync(model));
        }

        var result = await _userService.CreateEmployeeAsync(new CreateEmployeeDto
        {
            FullName = model.FullName,
            Email = model.Email,
            PhoneNumber = model.PhoneNumber,
            JobTitle = model.JobTitle,
            DepartmentId = model.DepartmentId,
            DirectManagerId = model.DirectManagerId,
            HireDate = model.HireDate,
            EmploymentType = model.EmploymentType,
            WorkMode = model.WorkMode,
            Role = model.Role,
            Password = model.Password
        }, User.ToViewer());

        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not create the employee.");
            return View(await BuildCreateViewModelAsync(model));
        }

        TempData["SuccessMessage"] = result.SuccessMessage;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(string id)
    {
        this.SetResultMessage(await _userService.ToggleActiveAsync(id));
        return RedirectToAction(nameof(Index));
    }

    private async Task<CreateUserViewModel> BuildCreateViewModelAsync(CreateUserViewModel? existing = null)
    {
        var model = existing ?? new CreateUserViewModel();
        model.Departments = await _userService.GetDepartmentsAsync();
        model.Managers = await _userService.GetManagersAsync();
        model.Roles = await _userService.GetAssignableRolesAsync(User.ToViewer());
        return model;
    }
}
