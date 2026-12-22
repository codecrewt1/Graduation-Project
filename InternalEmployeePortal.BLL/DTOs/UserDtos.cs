using InternalEmployeePortal.DAL.Enums;

namespace InternalEmployeePortal.BLL.DTOs;

public class CreateEmployeeDto
{
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? PhoneNumber { get; set; }
    public string? JobTitle { get; set; }
    public int? DepartmentId { get; set; }
    public string? DirectManagerId { get; set; }
    public DateOnly HireDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public EmploymentType EmploymentType { get; set; } = EmploymentType.FullTime;
    public WorkMode WorkMode { get; set; } = WorkMode.OnSite;
    public string Role { get; set; } = "";
    public string Password { get; set; } = "";
}

public class UserListItemDto
{
    public string Id { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? JobTitle { get; set; }
    public string DepartmentName { get; set; } = "—";
    public string RoleName { get; set; } = "";
    public DateOnly HireDate { get; set; }
    public EmploymentType EmploymentType { get; set; }
    public WorkMode WorkMode { get; set; }
    public bool IsActive { get; set; }
}

public class UserPickDto
{
    public string Id { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Extra { get; set; }
}

public class DepartmentDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public TimeOnly WorkStartTime { get; set; }
    public TimeOnly WorkEndTime { get; set; }
}
