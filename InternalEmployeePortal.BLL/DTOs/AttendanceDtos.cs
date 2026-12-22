using InternalEmployeePortal.DAL.Enums;

namespace InternalEmployeePortal.BLL.DTOs;

public class AttendanceRecordDto
{
    public int Id { get; set; }
    public string EmployeeId { get; set; } = "";
    public string EmployeeName { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public DateOnly Date { get; set; }
    public DateTime? CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }

    public AttendanceStatus? Status { get; set; }
    public int LateMinutes { get; set; }
    public string? Notes { get; set; }

    public bool IsAdjusted { get; set; }
}

public class AttendanceSummaryDto
{
    public int PresentDays { get; set; }
    public int LateDays { get; set; }
    public int HalfDays { get; set; }
    public int AbsentDays { get; set; }
    public int MissingCheckouts { get; set; }
    public int TotalLateMinutes { get; set; }
}

public class AdjustAttendanceDto
{
    public int RecordId { get; set; }
    public DateTime? CheckInTime { get; set; }
    public DateTime? CheckOutTime { get; set; }
    public AttendanceStatus Status { get; set; } = AttendanceStatus.Present;
    public string Note { get; set; } = "";
}
