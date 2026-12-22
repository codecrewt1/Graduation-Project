using System.ComponentModel.DataAnnotations;
using InternalEmployeePortal.BLL.Common;
using InternalEmployeePortal.BLL.DTOs;
using InternalEmployeePortal.DAL.Constants;
using InternalEmployeePortal.DAL.Enums;

namespace InternalEmployeePortal.Web.Models;

public class LoginViewModel
{
    [Required, EmailAddress]
    [Display(Name = "Email")]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password)]
    [Display(Name = "Current password")]
    public string OldPassword { get; set; } = "";

    [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 8)]
    [Display(Name = "New password")]
    public string NewPassword { get; set; } = "";

    [Required, DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "The new passwords do not match.")]
    [Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = "";
}

public class CreateUserViewModel
{
    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Phone]
    [Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }

    [StringLength(100)]
    [Display(Name = "Job title")]
    public string? JobTitle { get; set; }

    [Required]
    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Direct manager")]
    public string? DirectManagerId { get; set; }

    [Required]
    [Display(Name = "Hire date")]
    [DataType(DataType.Date)]
    public DateOnly HireDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);

    [Required]
    [Display(Name = "Employment type")]
    public EmploymentType EmploymentType { get; set; } = EmploymentType.FullTime;

    [Required]
    [Display(Name = "Work mode")]
    public WorkMode WorkMode { get; set; } = WorkMode.OnSite;

    [Required]
    [Display(Name = "System role")]
    public string Role { get; set; } = RoleNames.Employee;

    [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 8)]
    [Display(Name = "Initial password")]
    public string Password { get; set; } = "";

    [Required, DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = "";

    public List<DepartmentDto> Departments { get; set; } = new();
    public List<UserPickDto> Managers { get; set; } = new();
    public List<string> Roles { get; set; } = new();
}

public class UserIndexViewModel
{
    public string? Search { get; set; }
    public int? DepartmentId { get; set; }

    public bool? Status { get; set; }
    public PagedResultDto<UserListItemDto> Users { get; set; } = new();
    public List<DepartmentDto> Departments { get; set; } = new();
    public bool CanAssignStaffRoles { get; set; }
}

public class AttendanceAdjustViewModel
{
    public int RecordId { get; set; }

    [Display(Name = "Check-in time")]
    public DateTime? CheckInTime { get; set; }

    [Display(Name = "Check-out time")]
    public DateTime? CheckOutTime { get; set; }

    [Required]
    [Display(Name = "Status")]
    public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;

    [Required, StringLength(500, MinimumLength = 3)]
    [Display(Name = "Audit note (required)")]
    public string Note { get; set; } = "";
}

public class MyAttendanceViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public List<AttendanceRecordDto> Records { get; set; } = new();
    public AttendanceSummaryDto Summary { get; set; } = new();
}

public class TeamAttendanceViewModel
{
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public List<AttendanceRecordDto> Rows { get; set; } = new();
}

public class ManageAttendanceViewModel
{
    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Now);
    public int? DepartmentId { get; set; }
    public AttendanceStatus? Status { get; set; }
    public string? Search { get; set; }
    public PagedResultDto<AttendanceRecordDto> Records { get; set; } = new();
    public List<DepartmentDto> Departments { get; set; } = new();
}

public class AttendanceWidgetViewModel
{
    public AttendanceRecordDto? Record { get; set; }
    public TimeOnly? WorkStartTime { get; set; }
    public TimeOnly? WorkEndTime { get; set; }
    public DateOnly Today { get; set; } = DateOnly.FromDateTime(DateTime.Now);
}

public class TicketCreateViewModel
{
    [Required, StringLength(200)]
    public string Title { get; set; } = "";

    [Required]
    [Display(Name = "Category")]
    public TicketCategory Category { get; set; } = TicketCategory.ItSupport;

    [Required]
    [Display(Name = "Priority")]
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    [Display(Name = "Mark as confidential")]
    public bool IsConfidential { get; set; }

    [Required, StringLength(4000)]
    [Display(Name = "Description")]
    [DataType(DataType.MultilineText)]
    public string Description { get; set; } = "";

    [Display(Name = "Attachments")]
    public List<IFormFile>? Attachments { get; set; }
}

public class TicketMessageViewModel
{
    public int TicketId { get; set; }

    [Required, StringLength(4000)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Reply")]
    public string MessageBody { get; set; } = "";

    [Display(Name = "Internal note (hidden from the requester)")]
    public bool IsInternalNote { get; set; }

    public List<IFormFile>? Attachments { get; set; }
}

public class TicketRateViewModel
{
    public int TicketId { get; set; }

    [Required, Range(1, 5)]
    public int Rating { get; set; }

    [StringLength(1000)]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Feedback (optional)")]
    public string? Feedback { get; set; }
}

public class TicketIndexViewModel
{
    public TicketCategory? Category { get; set; }
    public TicketStatus? Status { get; set; }
    public TicketPriority? Priority { get; set; }
    public string? Search { get; set; }
    public PagedResultDto<TicketListItemDto> Tickets { get; set; } = new();
}

public class TicketDetailsViewModel
{
    public TicketDetailDto Ticket { get; set; } = new();
    public bool IsStaff { get; set; }
    public bool IsCreator { get; set; }
    public List<TicketStatus> AllowedStatuses { get; set; } = new();
    public List<UserPickDto> AssignableStaff { get; set; } = new();
}

public class AnnouncementCreateViewModel
{
    [Required, StringLength(200)]
    public string Title { get; set; } = "";

    [Required, StringLength(4000)]
    [DataType(DataType.MultilineText)]
    public string Content { get; set; } = "";

    [Display(Name = "Target audience")]
    public int? TargetDepartmentId { get; set; }

    [Display(Name = "Expires on (optional)")]
    [DataType(DataType.Date)]
    public DateTime? ExpiresAt { get; set; }

    public List<DepartmentDto> Departments { get; set; } = new();

    public bool LockedToOwnDepartment { get; set; }
    public string? OwnDepartmentName { get; set; }
}

public class DashboardViewModel
{
    public AttendanceWidgetViewModel Widget { get; set; } = new();
    public List<AnnouncementDto> Announcements { get; set; } = new();
    public string FullName { get; set; } = "";
}
