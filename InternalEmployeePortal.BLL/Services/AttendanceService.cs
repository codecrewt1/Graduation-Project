using System.Linq.Expressions;
using InternalEmployeePortal.BLL.Common;
using InternalEmployeePortal.BLL.DTOs;
using InternalEmployeePortal.DAL.Entities;
using InternalEmployeePortal.DAL.Enums;
using InternalEmployeePortal.DAL.Repositories;

namespace InternalEmployeePortal.BLL.Services;

public interface IAttendanceService
{
    Task<OperationResult> CheckInAsync(string employeeId);
    Task<OperationResult> CheckOutAsync(string employeeId);
    Task<AttendanceRecordDto?> GetTodayRecordAsync(string employeeId);
    Task<(List<AttendanceRecordDto> Records, AttendanceSummaryDto Summary)> GetMyAttendanceAsync(string employeeId, int year, int month);
    Task<List<AttendanceRecordDto>> GetTeamAttendanceAsync(string managerId, DateOnly date);
    Task<PagedResultDto<AttendanceRecordDto>> GetAllAttendanceAsync(DateOnly date, int? departmentId, AttendanceStatus? status, string? search, int page, int pageSize);
    Task<AttendanceRecordDto?> GetRecordByIdAsync(int recordId);
    Task<OperationResult> AdjustAttendanceAsync(AdjustAttendanceDto dto, string hrId);
}

public class AttendanceService : IAttendanceService
{
    private readonly IUnitOfWork _uow;

    public AttendanceService(IUnitOfWork uow) => _uow = uow;

    public async Task<OperationResult> CheckInAsync(string employeeId)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var record = await _uow.AttendanceRecords.FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today);

        if (record?.CheckInTime != null)
        {
            return OperationResult.Fail("You have already checked in today.");
        }

        var employee = await _uow.Users.FirstOrDefaultWithIncludesAsync(u => u.Id == employeeId, u => u.Department);
        if (employee == null)
        {
            return OperationResult.Fail("Employee account was not found.");
        }

        var now = DateTime.Now;
        var (status, lateMinutes) = EvaluateCheckIn(employee, now);

        if (record == null)
        {
            record = new AttendanceRecord
            {
                EmployeeId = employeeId,
                Date = today,
                CheckInTime = now,
                Status = status,
                LateMinutes = lateMinutes
            };
            await _uow.AttendanceRecords.AddAsync(record);
        }
        else
        {
            record.CheckInTime = now;
            record.Status = status;
            record.LateMinutes = lateMinutes;
            _uow.AttendanceRecords.Update(record);
        }

        await _uow.SaveChangesAsync();

        return lateMinutes > 0
            ? OperationResult.Ok($"Checked in at {now:HH:mm} — marked Late by {lateMinutes} minute(s).")
            : OperationResult.Ok($"Checked in at {now:HH:mm}. Have a great day!");
    }

    public async Task<OperationResult> CheckOutAsync(string employeeId)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var record = await _uow.AttendanceRecords.FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today);

        if (record?.CheckInTime == null)
        {
            return OperationResult.Fail("You haven't checked in yet today.");
        }
        if (record.CheckOutTime != null)
        {
            return OperationResult.Fail("You have already checked out today.");
        }

        var employee = await _uow.Users.FirstOrDefaultWithIncludesAsync(u => u.Id == employeeId, u => u.Department);
        if (employee == null)
        {
            return OperationResult.Fail("Employee account was not found.");
        }

        record.CheckOutTime = DateTime.Now;

        if (record.Status != AttendanceStatus.Late && employee.Department != null)
        {
            var shiftMinutes = (employee.Department.WorkEndTime - employee.Department.WorkStartTime).TotalMinutes;
            var workedMinutes = (record.CheckOutTime.Value - record.CheckInTime.Value).TotalMinutes;
            record.Status = workedMinutes < shiftMinutes / 2 ? AttendanceStatus.HalfDay : AttendanceStatus.Present;
        }

        _uow.AttendanceRecords.Update(record);
        await _uow.SaveChangesAsync();

        return OperationResult.Ok($"Checked out at {record.CheckOutTime:HH:mm}. See you tomorrow!");
    }

    public async Task<AttendanceRecordDto?> GetTodayRecordAsync(string employeeId)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var record = await _uow.AttendanceRecords.FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today);
        return record == null ? null : Map(record, "", "");
    }

    public async Task<(List<AttendanceRecordDto> Records, AttendanceSummaryDto Summary)> GetMyAttendanceAsync(string employeeId, int year, int month)
    {
        var firstDay = new DateOnly(year, month, 1);
        var lastDay = firstDay.AddMonths(1).AddDays(-1);

        var records = await _uow.AttendanceRecords.FindAllAsync(
            a => a.EmployeeId == employeeId && a.Date >= firstDay && a.Date <= lastDay);

        var summary = new AttendanceSummaryDto();
        foreach (var record in records.OrderByDescending(r => r.Date))
        {
            switch (GetDisplayStatus(record))
            {
                case AttendanceStatus.Present: summary.PresentDays++; break;
                case AttendanceStatus.Late: summary.LateDays++; summary.TotalLateMinutes += record.LateMinutes; break;
                case AttendanceStatus.HalfDay: summary.HalfDays++; break;
                case AttendanceStatus.Absent: summary.AbsentDays++; break;
                case AttendanceStatus.MissingCheckout: summary.MissingCheckouts++; break;
            }
        }

        var dtos = records
            .OrderByDescending(r => r.Date)
            .Select(r => Map(r, "", ""))
            .ToList();

        return (dtos, summary);
    }

    public async Task<List<AttendanceRecordDto>> GetTeamAttendanceAsync(string managerId, DateOnly date)
    {
        var employees = await _uow.Users.FindAllWithIncludesAsync(
            u => u.DirectManagerId == managerId && u.IsActive,
            u => u.Department);

        var employeeIds = employees.Select(e => e.Id).ToList();
        var records = await _uow.AttendanceRecords.FindAllAsync(a => employeeIds.Contains(a.EmployeeId) && a.Date == date);
        var recordsByEmployee = records.ToDictionary(r => r.EmployeeId);

        var rows = new List<AttendanceRecordDto>();
        foreach (var employee in employees.OrderBy(e => e.FullName))
        {
            if (recordsByEmployee.TryGetValue(employee.Id, out var record))
            {
                rows.Add(Map(record, employee.FullName, employee.Department?.Name ?? "—"));
            }
            else
            {
                rows.Add(new AttendanceRecordDto
                {
                    EmployeeId = employee.Id,
                    EmployeeName = employee.FullName,
                    DepartmentName = employee.Department?.Name ?? "—",
                    Date = date,
                    Status = null
                });
            }
        }
        return rows;
    }

    public async Task<PagedResultDto<AttendanceRecordDto>> GetAllAttendanceAsync(
        DateOnly date, int? departmentId, AttendanceStatus? status, string? search, int page, int pageSize)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        search = search?.Trim();

        Expression<Func<AttendanceRecord, bool>> predicate = a =>
            a.Date == date
            && (departmentId == null || a.Employee.DepartmentId == departmentId)
            && (status == null || a.Status == status)
            && (search == null || a.Employee.FullName.Contains(search) || a.Employee.Email!.Contains(search));

        var (records, totalCount) = await _uow.AttendanceRecords.GetPagedAsync(
            predicate, page, pageSize, a => a.Employee.FullName, false,
            a => a.Employee, a => a.Employee.Department, a => a.ModifiedByHr);

        var items = records
            .Select(r => Map(r, r.Employee.FullName, r.Employee.Department?.Name ?? "—", today))
            .ToList();

        return PagedResultDto<AttendanceRecordDto>.Create(items, totalCount, page, pageSize);
    }

    public async Task<AttendanceRecordDto?> GetRecordByIdAsync(int recordId)
    {
        var record = await _uow.AttendanceRecords.FirstOrDefaultWithIncludesAsync(
            a => a.Id == recordId,
            a => a.Employee, a => a.Employee.Department, a => a.ModifiedByHr);

        return record == null
            ? null
            : Map(record, record.Employee.FullName, record.Employee.Department?.Name ?? "—");
    }

    public async Task<OperationResult> AdjustAttendanceAsync(AdjustAttendanceDto dto, string hrId)
    {
        if (string.IsNullOrWhiteSpace(dto.Note))
        {
            return OperationResult.Fail("An audit note explaining the change is required.");
        }

        var record = await _uow.AttendanceRecords.GetByIdAsync(dto.RecordId);
        if (record == null)
        {
            return OperationResult.Fail("Attendance record was not found.");
        }

        if (dto.CheckInTime.HasValue && dto.CheckOutTime.HasValue && dto.CheckOutTime.Value <= dto.CheckInTime.Value)
        {
            return OperationResult.Fail("Check-out time must be after the check-in time.");
        }

        var employee = await _uow.Users.FirstOrDefaultWithIncludesAsync(u => u.Id == record.EmployeeId, u => u.Department);

        record.CheckInTime = dto.CheckInTime;
        record.CheckOutTime = dto.CheckOutTime;
        record.Status = dto.Status;

        record.LateMinutes = 0;
        if (dto.Status == AttendanceStatus.Late && dto.CheckInTime.HasValue && employee?.Department != null)
        {
            record.LateMinutes = Math.Max(0,
                (int)Math.Round((dto.CheckInTime.Value.TimeOfDay - employee.Department.WorkStartTime.ToTimeSpan()).TotalMinutes));
        }

        record.Notes = dto.Note.Trim();
        record.ModifiedByHrId = hrId;

        _uow.AttendanceRecords.Update(record);
        await _uow.SaveChangesAsync();

        return OperationResult.Ok("Attendance record updated and logged.");
    }

    private static (AttendanceStatus Status, int LateMinutes) EvaluateCheckIn(ApplicationUser employee, DateTime checkInTime)
    {
        var workStart = employee.Department?.WorkStartTime.ToTimeSpan();
        if (workStart == null || checkInTime.TimeOfDay <= workStart.Value)
        {
            return (AttendanceStatus.Present, 0);
        }

        var lateMinutes = (int)Math.Round((checkInTime.TimeOfDay - workStart.Value).TotalMinutes);
        return (AttendanceStatus.Late, Math.Max(1, lateMinutes));
    }

    public static AttendanceStatus GetDisplayStatus(AttendanceRecord record, DateOnly? today = null)
    {
        var referenceDate = today ?? DateOnly.FromDateTime(DateTime.Now);
        return record.CheckInTime != null && record.CheckOutTime == null && record.Date < referenceDate
            ? AttendanceStatus.MissingCheckout
            : record.Status;
    }

    private static AttendanceRecordDto Map(AttendanceRecord record, string employeeName, string departmentName, DateOnly? today = null)
    {
        var displayStatus = GetDisplayStatus(record, today);

        return new AttendanceRecordDto
        {
            Id = record.Id,
            EmployeeId = record.EmployeeId,
            EmployeeName = employeeName,
            DepartmentName = departmentName,
            Date = record.Date,
            CheckInTime = record.CheckInTime,
            CheckOutTime = record.CheckOutTime,
            Status = displayStatus,
            LateMinutes = displayStatus == AttendanceStatus.MissingCheckout ? 0 : record.LateMinutes,
            Notes = record.Notes,
            IsAdjusted = record.ModifiedByHrId != null
        };
    }
}
