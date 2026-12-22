using System.Linq.Expressions;
using InternalEmployeePortal.BLL.Common;
using InternalEmployeePortal.BLL.DTOs;
using InternalEmployeePortal.DAL.Entities;
using InternalEmployeePortal.DAL.Repositories;

namespace InternalEmployeePortal.BLL.Services;

public interface IAnnouncementService
{
    Task<OperationResult> CreateAsync(CreateAnnouncementDto dto, ViewerContext viewer);
    Task<List<AnnouncementDto>> GetActiveForUserAsync(int? departmentId, int? maxCount = null);
    Task<PagedResultDto<AnnouncementDto>> GetAllAsync(int page, int pageSize);
    Task<OperationResult> ToggleActiveAsync(int announcementId);
}

public class AnnouncementService : IAnnouncementService
{
    private readonly IUnitOfWork _uow;

    public AnnouncementService(IUnitOfWork uow) => _uow = uow;

    public async Task<OperationResult> CreateAsync(CreateAnnouncementDto dto, ViewerContext viewer)
    {
        if (string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrWhiteSpace(dto.Content))
        {
            return OperationResult.Fail("Title and content are required.");
        }

        if (!viewer.IsHrAdmin && dto.TargetDepartmentId.HasValue)
        {
            var publisher = await _uow.Users.FirstOrDefaultAsync(u => u.Id == viewer.UserId);
            if (publisher?.DepartmentId != dto.TargetDepartmentId)
            {
                return OperationResult.Fail("Managers can only publish announcements to their own department.");
            }
        }
        else if (!viewer.IsHrAdmin)
        {
            return OperationResult.Fail("You are not allowed to publish company-wide announcements.");
        }

        var announcement = new Announcement
        {
            Title = dto.Title.Trim(),
            Content = dto.Content.Trim(),
            CreatedById = dto.CreatedById,
            TargetDepartmentId = dto.TargetDepartmentId,
            PublishedAt = DateTime.Now,
            ExpiresAt = dto.ExpiresAt,
            IsActive = true
        };

        await _uow.Announcements.AddAsync(announcement);
        await _uow.SaveChangesAsync();

        return OperationResult.Ok("Announcement published.", announcement.Id);
    }

    public async Task<List<AnnouncementDto>> GetActiveForUserAsync(int? departmentId, int? maxCount = null)
    {
        var now = DateTime.Now;

        Expression<Func<Announcement, bool>> predicate = a =>
            a.IsActive
            && a.PublishedAt <= now
            && (a.ExpiresAt == null || a.ExpiresAt > now)
            && (a.TargetDepartmentId == null || a.TargetDepartmentId == departmentId);

        var query = await _uow.Announcements.FindAllWithIncludesAsync(
            predicate, a => a.CreatedBy, a => a.TargetDepartment);

        var announcements = query
            .OrderByDescending(a => a.PublishedAt)
            .AsEnumerable();

        if (maxCount.HasValue)
        {
            announcements = announcements.Take(maxCount.Value);
        }

        return announcements.Select(Map).ToList();
    }

    public async Task<PagedResultDto<AnnouncementDto>> GetAllAsync(int page, int pageSize)
    {
        var (announcements, totalCount) = await _uow.Announcements.GetPagedAsync(
            null, page, pageSize, a => a.PublishedAt, true,
            a => a.CreatedBy, a => a.TargetDepartment);

        var items = announcements.Select(Map).ToList();
        return PagedResultDto<AnnouncementDto>.Create(items, totalCount, page, pageSize);
    }

    public async Task<OperationResult> ToggleActiveAsync(int announcementId)
    {
        var announcement = await _uow.Announcements.GetByIdAsync(announcementId);
        if (announcement == null)
        {
            return OperationResult.Fail("Announcement was not found.");
        }

        announcement.IsActive = !announcement.IsActive;
        await _uow.SaveChangesAsync();

        return OperationResult.Ok(announcement.IsActive ? "Announcement re-published." : "Announcement removed from feeds.");
    }

    private static AnnouncementDto Map(Announcement a) => new()
    {
        Id = a.Id,
        Title = a.Title,
        Content = a.Content,
        AuthorName = a.CreatedBy?.FullName ?? "—",
        TargetName = a.TargetDepartment?.Name ?? "All Company",
        PublishedAt = a.PublishedAt,
        ExpiresAt = a.ExpiresAt,
        IsActive = a.IsActive
    };
}
