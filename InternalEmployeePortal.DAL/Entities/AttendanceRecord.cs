using System.ComponentModel.DataAnnotations;
using InternalEmployeePortal.DAL.Enums;

namespace InternalEmployeePortal.DAL.Entities;

public class AttendanceRecord
{
    public int Id { get; set; }

    [Required, StringLength(450)]
    public string EmployeeId { get; set; } = null!;
    public ApplicationUser Employee { get; set; } = null!;

    public DateOnly Date { get; set; }

    public DateTime? CheckInTime { get; set; }

    public DateTime? CheckOutTime { get; set; }

    public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;

    public int LateMinutes { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [StringLength(450)]
    public string? ModifiedByHrId { get; set; }
    public ApplicationUser? ModifiedByHr { get; set; }
}
