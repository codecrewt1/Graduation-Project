using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using InternalEmployeePortal.DAL.Enums;

namespace InternalEmployeePortal.DAL.Entities;

public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = null!;

    [StringLength(100)]
    public string? JobTitle { get; set; }

    public EmploymentType EmploymentType { get; set; } = EmploymentType.FullTime;

    public WorkMode WorkMode { get; set; } = WorkMode.OnSite;

    public DateOnly HireDate { get; set; } = DateOnly.FromDateTime(DateTime.Now);

    public bool IsActive { get; set; } = true;

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public string? DirectManagerId { get; set; }
    public ApplicationUser? DirectManager { get; set; }
    public ICollection<ApplicationUser> DirectReports { get; set; } = new List<ApplicationUser>();

    public ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();
    public ICollection<AttendanceRecord> AdjustedAttendanceRecords { get; set; } = new List<AttendanceRecord>();
    public ICollection<Ticket> CreatedTickets { get; set; } = new List<Ticket>();
    public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();
    public ICollection<TicketMessage> TicketMessages { get; set; } = new List<TicketMessage>();
    public ICollection<Announcement> Announcements { get; set; } = new List<Announcement>();
}
