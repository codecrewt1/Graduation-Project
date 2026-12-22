using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using InternalEmployeePortal.BLL.Common;
using InternalEmployeePortal.BLL.DTOs;
using InternalEmployeePortal.DAL.Constants;
using InternalEmployeePortal.DAL.Entities;
using InternalEmployeePortal.DAL.Repositories;

namespace InternalEmployeePortal.BLL.Services;

public interface IUserService
{
    Task<OperationResult> CreateEmployeeAsync(CreateEmployeeDto dto, ViewerContext viewer);
    Task<OperationResult> ToggleActiveAsync(string userId);
    Task<PagedResultDto<UserListItemDto>> GetAllUsersAsync(string? search, int? departmentId, bool? isActive, int page, int pageSize);
    Task<List<DepartmentDto>> GetDepartmentsAsync();
    Task<List<UserPickDto>> GetManagersAsync();
    Task<List<string>> GetAssignableRolesAsync(ViewerContext viewer);
}

public class UserService : IUserService
{
    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;

    public UserService(IUnitOfWork uow, UserManager<ApplicationUser> userManager)
    {
        _uow = uow;
        _userManager = userManager;
    }

    public async Task<OperationResult> CreateEmployeeAsync(CreateEmployeeDto dto, ViewerContext viewer)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName) || string.IsNullOrWhiteSpace(dto.Email))
        {
            return OperationResult.Fail("Full name and email are required.");
        }

        var allowedRoles = viewer.IsSuperAdmin
            ? RoleNames.Assignable
            : new[] { RoleNames.Employee, RoleNames.DepartmentManager };
        if (!allowedRoles.Contains(dto.Role))
        {
            return OperationResult.Fail("You are not allowed to assign this role.");
        }

        if (await _userManager.FindByEmailAsync(dto.Email) != null)
        {
            return OperationResult.Fail("An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            UserName = dto.Email.Trim(),
            Email = dto.Email.Trim(),
            EmailConfirmed = true,
            FullName = dto.FullName.Trim(),
            PhoneNumber = dto.PhoneNumber,
            JobTitle = dto.JobTitle,
            DepartmentId = dto.DepartmentId,
            DirectManagerId = string.IsNullOrEmpty(dto.DirectManagerId) ? null : dto.DirectManagerId,
            HireDate = dto.HireDate,
            EmploymentType = dto.EmploymentType,
            WorkMode = dto.WorkMode,
            IsActive = true
        };

        var createResult = await _userManager.CreateAsync(user, dto.Password);
        if (!createResult.Succeeded)
        {
            return OperationResult.Fail(string.Join(" ", createResult.Errors.Select(e => e.Description)));
        }

        await _userManager.AddToRoleAsync(user, dto.Role);

        return OperationResult.Ok($"{user.FullName} was added to the system with the {dto.Role} role.", null);
    }

    public async Task<OperationResult> ToggleActiveAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return OperationResult.Fail("Employee was not found.");
        }

        if (await _userManager.IsInRoleAsync(user, RoleNames.SuperAdmin))
        {
            return OperationResult.Fail("The SuperAdmin account cannot be deactivated.");
        }

        user.IsActive = !user.IsActive;
        await _userManager.UpdateAsync(user);

        return OperationResult.Ok(
            user.IsActive ? $"{user.FullName} was activated." : $"{user.FullName} was deactivated — login is now blocked, past data is kept.");
    }

    public async Task<PagedResultDto<UserListItemDto>> GetAllUsersAsync(
        string? search, int? departmentId, bool? isActive, int page, int pageSize)
    {
        search = search?.Trim();

        Expression<Func<ApplicationUser, bool>> predicate = u =>
            (departmentId == null || u.DepartmentId == departmentId)
            && (isActive == null || u.IsActive == isActive)
            && (search == null || u.FullName.Contains(search) || u.Email!.Contains(search));

        var (users, totalCount) = await _uow.Users.GetPagedAsync(
            predicate, page, pageSize, u => u.FullName, false, u => u.Department);

        var items = new List<UserListItemDto>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            items.Add(new UserListItemDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? "",
                JobTitle = user.JobTitle,
                DepartmentName = user.Department?.Name ?? "—",
                RoleName = roles.FirstOrDefault() ?? RoleNames.Employee,
                HireDate = user.HireDate,
                EmploymentType = user.EmploymentType,
                WorkMode = user.WorkMode,
                IsActive = user.IsActive
            });
        }

        return PagedResultDto<UserListItemDto>.Create(items, totalCount, page, pageSize);
    }

    public async Task<List<DepartmentDto>> GetDepartmentsAsync()
    {
        var departments = await _uow.Departments.GetAllAsync();
        return departments
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto
            {
                Id = d.Id,
                Name = d.Name,
                WorkStartTime = d.WorkStartTime,
                WorkEndTime = d.WorkEndTime
            })
            .ToList();
    }

    public async Task<List<UserPickDto>> GetManagersAsync()
    {
        var managers = new List<ApplicationUser>();
        foreach (var roleName in new[] { RoleNames.DepartmentManager, RoleNames.SuperAdmin })
        {
            managers.AddRange(await _userManager.GetUsersInRoleAsync(roleName));
        }

        return managers
            .Where(u => u.IsActive)
            .DistinctBy(u => u.Id)
            .OrderBy(u => u.FullName)
            .Select(u => new UserPickDto
            {
                Id = u.Id,
                FullName = u.FullName,
                Extra = u.JobTitle
            })
            .ToList();
    }

    public Task<List<string>> GetAssignableRolesAsync(ViewerContext viewer)
    {
        var roles = viewer.IsSuperAdmin
            ? RoleNames.Assignable.ToList()
            : new List<string> { RoleNames.Employee, RoleNames.DepartmentManager };
        return Task.FromResult(roles);
    }
}
