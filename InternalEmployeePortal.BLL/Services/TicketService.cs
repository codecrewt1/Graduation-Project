using Microsoft.AspNetCore.Identity;
using System.Linq.Expressions;
using InternalEmployeePortal.BLL.Common;
using InternalEmployeePortal.BLL.DTOs;
using InternalEmployeePortal.DAL.Constants;
using InternalEmployeePortal.DAL.Entities;
using InternalEmployeePortal.DAL.Enums;
using InternalEmployeePortal.DAL.Repositories;

namespace InternalEmployeePortal.BLL.Services;

public interface ITicketService
{
    Task<OperationResult> CreateAsync(TicketCreateDto dto, List<TicketAttachment>? attachments = null);
    Task<PagedResultDto<TicketListItemDto>> GetVisibleTicketsAsync(ViewerContext viewer, TicketFilterDto filter);
    Task<TicketDetailDto?> GetTicketDetailsAsync(int ticketId, ViewerContext viewer);
    Task<OperationResult> AddMessageAsync(TicketMessageCreateDto dto, ViewerContext viewer, List<TicketAttachment>? attachments = null);
    Task<OperationResult> ChangeStatusAsync(int ticketId, TicketStatus newStatus, ViewerContext viewer);
    Task<OperationResult> AssignAsync(int ticketId, string assignToId, ViewerContext viewer);
    Task<OperationResult> SetEscalatedAsync(int ticketId, bool escalated, ViewerContext viewer);
    Task<OperationResult> RateAsync(TicketRateDto dto);
    IReadOnlyList<TicketStatus> GetAllowedTransitions(TicketStatus current);
    Task<List<UserPickDto>> GetAssignableStaffAsync(TicketCategory category);
}

public class TicketService : ITicketService
{
    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;

    public TicketService(IUnitOfWork uow, UserManager<ApplicationUser> userManager)
    {
        _uow = uow;
        _userManager = userManager;
    }

    private static readonly Dictionary<TicketStatus, TicketStatus[]> AllowedTransitions = new()
    {
        [TicketStatus.Open] = [TicketStatus.InProgress, TicketStatus.WaitingForUser, TicketStatus.Resolved],
        [TicketStatus.InProgress] = [TicketStatus.WaitingForUser, TicketStatus.Resolved],
        [TicketStatus.WaitingForUser] = [TicketStatus.InProgress, TicketStatus.Resolved],
        [TicketStatus.Resolved] = [TicketStatus.Closed, TicketStatus.InProgress],
        [TicketStatus.Closed] = []
    };

    public async Task<OperationResult> CreateAsync(TicketCreateDto dto, List<TicketAttachment>? attachments = null)
    {
        if (string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrWhiteSpace(dto.Description))
        {
            return OperationResult.Fail("Title and description are required.");
        }

        if (dto.IsConfidential && dto.Category != TicketCategory.HrComplaint)
        {
            return OperationResult.Fail("Only HR complaints can be marked confidential.");
        }

        var ticket = new Ticket
        {
            Title = dto.Title.Trim(),
            Description = dto.Description.Trim(),
            Category = dto.Category,
            Priority = dto.Priority,
            Status = TicketStatus.Open,
            IsConfidential = dto.IsConfidential,
            CreatedById = dto.CreatedById,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now
        };

        if (attachments != null)
        {
            foreach (var attachment in attachments)
            {
                attachment.Ticket = ticket;
            }
            await _uow.TicketAttachments.AddRangeAsync(attachments);
        }

        await _uow.Tickets.AddAsync(ticket);
        await _uow.SaveChangesAsync();

        return OperationResult.Ok("Ticket submitted successfully.", ticket.Id);
    }

    public async Task<PagedResultDto<TicketListItemDto>> GetVisibleTicketsAsync(ViewerContext viewer, TicketFilterDto filter)
    {
        filter.Search = filter.Search?.Trim();

        Expression<Func<Ticket, bool>> predicate = t =>
            (viewer.IsSuperAdmin
                || t.CreatedById == viewer.UserId
                || (t.Category == TicketCategory.ItSupport && viewer.IsItStaff)
                || (t.Category == TicketCategory.HrComplaint && viewer.IsHrStaff && !t.IsConfidential)
                || (t.Category == TicketCategory.HrComplaint && t.IsConfidential && viewer.IsHrManager))
            && (filter.Category == null || t.Category == filter.Category)
            && (filter.Status == null || t.Status == filter.Status)
            && (filter.Priority == null || t.Priority == filter.Priority)
            && (filter.Search == null || t.Title.Contains(filter.Search) || t.Id.ToString() == filter.Search);

        var (tickets, totalCount) = await _uow.Tickets.GetPagedAsync(
            predicate, filter.Page, filter.PageSize, t => t.UpdatedAt, true,
            t => t.CreatedBy, t => t.AssignedTo);

        var items = tickets.Select(MapListItem).ToList();
        return PagedResultDto<TicketListItemDto>.Create(items, totalCount, filter.Page, filter.PageSize);
    }

    public async Task<TicketDetailDto?> GetTicketDetailsAsync(int ticketId, ViewerContext viewer)
    {
        var ticket = await _uow.Tickets.FirstOrDefaultWithPathAsync(
            t => t.Id == ticketId,
            "CreatedBy", "AssignedTo", "Messages.Sender", "Messages.Attachments", "Attachments");

        if (ticket == null || !CanSeeTicket(ticket, viewer))
        {
            return null;
        }

        var detail = new TicketDetailDto
        {
            Id = ticket.Id,
            Title = ticket.Title,
            Description = ticket.Description,
            Category = ticket.Category,
            Priority = ticket.Priority,
            Status = ticket.Status,
            IsConfidential = ticket.IsConfidential,
            IsEscalated = ticket.IsEscalated,
            CreatedById = ticket.CreatedById,
            CreatedByName = ticket.CreatedBy?.FullName ?? "—",
            AssignedToId = ticket.AssignedToId,
            AssignedToName = ticket.AssignedTo?.FullName,
            CreatedAt = ticket.CreatedAt,
            UpdatedAt = ticket.UpdatedAt,
            ClosedAt = ticket.ClosedAt,
            Rating = ticket.Rating,
            RatingFeedback = ticket.RatingFeedback,
            TicketAttachments = ticket.Attachments
                .Where(a => a.TicketMessageId == null)
                .Select(MapAttachment)
                .ToList()
        };

        var messages = viewer.IsTicketStaff
            ? ticket.Messages
            : ticket.Messages.Where(m => !m.IsInternalNote);

        detail.Messages = messages
            .OrderBy(m => m.CreatedAt)
            .Select(m => new TicketMessageDto
            {
                Id = m.Id,
                SenderId = m.SenderId,
                SenderName = m.Sender?.FullName ?? "—",
                MessageBody = m.MessageBody,
                IsInternalNote = m.IsInternalNote,
                CreatedAt = m.CreatedAt,
                Attachments = m.Attachments.Select(MapAttachment).ToList()
            })
            .ToList();

        return detail;
    }

    public async Task<OperationResult> AddMessageAsync(TicketMessageCreateDto dto, ViewerContext viewer, List<TicketAttachment>? attachments = null)
    {
        if (string.IsNullOrWhiteSpace(dto.MessageBody))
        {
            return OperationResult.Fail("Message cannot be empty.");
        }

        var ticket = await _uow.Tickets.FirstOrDefaultWithPathAsync(t => t.Id == dto.TicketId, "CreatedBy");
        if (ticket == null || !CanSeeTicket(ticket, viewer))
        {
            return OperationResult.Fail("Ticket was not found or you don't have access to it.");
        }

        if (dto.IsInternalNote && !viewer.IsTicketStaff)
        {
            return OperationResult.Fail("Only support staff can post internal notes.");
        }
        if (ticket.Status == TicketStatus.Closed)
        {
            return OperationResult.Fail("This ticket is closed — no further replies are possible.");
        }

        var message = new TicketMessage
        {
            TicketId = ticket.Id,
            SenderId = dto.SenderId,
            MessageBody = dto.MessageBody.Trim(),
            IsInternalNote = dto.IsInternalNote,
            CreatedAt = DateTime.Now
        };

        if (attachments != null)
        {
            foreach (var attachment in attachments)
            {
                attachment.TicketMessage = message;
            }
            await _uow.TicketAttachments.AddRangeAsync(attachments);
        }

        await _uow.TicketMessages.AddAsync(message);

        if (ticket.Status == TicketStatus.WaitingForUser && dto.SenderId == ticket.CreatedById && !dto.IsInternalNote)
        {
            ticket.Status = TicketStatus.InProgress;
        }
        else if (ticket.Status == TicketStatus.Open && viewer.IsTicketStaff && !dto.IsInternalNote)
        {
            ticket.Status = TicketStatus.InProgress;
        }

        ticket.UpdatedAt = DateTime.Now;
        await _uow.SaveChangesAsync();

        return OperationResult.Ok("Reply posted.");
    }

    public async Task<OperationResult> ChangeStatusAsync(int ticketId, TicketStatus newStatus, ViewerContext viewer)
    {
        var (ticket, error) = await GetVisibleTicketOrFailAsync(ticketId, viewer);
        if (ticket == null) return error!;

        if (!viewer.IsTicketStaff)
        {
            if (!(viewer.UserId == ticket.CreatedById && ticket.Status == TicketStatus.Resolved && newStatus == TicketStatus.Closed))
            {
                return OperationResult.Fail("You are not allowed to change this ticket's status.");
            }
        }

        if (!AllowedTransitions[ticket.Status].Contains(newStatus))
        {
            return OperationResult.Fail($"Cannot move a ticket from {ticket.Status} to {newStatus}.");
        }

        ticket.Status = newStatus;
        ticket.UpdatedAt = DateTime.Now;
        if (newStatus == TicketStatus.Closed)
        {
            ticket.ClosedAt = DateTime.Now;
        }

        await _uow.SaveChangesAsync();
        return OperationResult.Ok($"Ticket moved to {newStatus}.");
    }

    public async Task<OperationResult> AssignAsync(int ticketId, string assignToId, ViewerContext viewer)
    {
        if (!viewer.IsTicketStaff)
        {
            return OperationResult.Fail("Only support staff can assign tickets.");
        }

        var (ticket, error) = await GetVisibleTicketOrFailAsync(ticketId, viewer);
        if (ticket == null) return error!;

        var staff = await GetAssignableStaffAsync(ticket.Category);
        if (!staff.Any(s => s.Id == assignToId))
        {
            return OperationResult.Fail("The selected user is not part of this ticket's support team.");
        }

        ticket.AssignedToId = assignToId;
        ticket.UpdatedAt = DateTime.Now;
        if (ticket.Status == TicketStatus.Open)
        {
            ticket.Status = TicketStatus.InProgress;
        }

        await _uow.SaveChangesAsync();
        return OperationResult.Ok("Ticket assigned.");
    }

    public async Task<OperationResult> SetEscalatedAsync(int ticketId, bool escalated, ViewerContext viewer)
    {
        if (!viewer.IsTicketStaff)
        {
            return OperationResult.Fail("Only support staff can escalate tickets.");
        }

        var (ticket, error) = await GetVisibleTicketOrFailAsync(ticketId, viewer);
        if (ticket == null) return error!;

        ticket.IsEscalated = escalated;
        ticket.UpdatedAt = DateTime.Now;
        await _uow.SaveChangesAsync();

        return OperationResult.Ok(escalated ? "Ticket escalated to the queue manager." : "Escalation cleared.");
    }

    public async Task<OperationResult> RateAsync(TicketRateDto dto)
    {
        if (dto.Rating is < 1 or > 5)
        {
            return OperationResult.Fail("Rating must be between 1 and 5 stars.");
        }

        var ticket = await _uow.Tickets.GetByIdAsync(dto.TicketId);
        if (ticket == null)
        {
            return OperationResult.Fail("Ticket was not found.");
        }
        if (ticket.CreatedById != dto.UserId)
        {
            return OperationResult.Fail("Only the ticket creator can rate it.");
        }
        if (ticket.Status != TicketStatus.Resolved)
        {
            return OperationResult.Fail("You can rate the ticket once it is resolved.");
        }

        ticket.Rating = dto.Rating;
        ticket.RatingFeedback = string.IsNullOrWhiteSpace(dto.Feedback) ? null : dto.Feedback.Trim();
        ticket.Status = TicketStatus.Closed;
        ticket.ClosedAt = DateTime.Now;
        ticket.UpdatedAt = DateTime.Now;

        await _uow.SaveChangesAsync();
        return OperationResult.Ok("Thanks for your feedback!");
    }

    public async Task<List<UserPickDto>> GetAssignableStaffAsync(TicketCategory category)
    {
        var roleNames = category == TicketCategory.ItSupport ? RoleNames.ItStaff : RoleNames.HrStaff;
        var staff = new List<ApplicationUser>();
        foreach (var roleName in roleNames)
        {
            staff.AddRange(await _userManager.GetUsersInRoleAsync(roleName));
        }

        return staff
            .Where(u => u.IsActive)
            .DistinctBy(u => u.Id)
            .OrderBy(u => u.FullName)
            .Select(u => new UserPickDto { Id = u.Id, FullName = u.FullName })
            .ToList();
    }

    public IReadOnlyList<TicketStatus> GetAllowedTransitions(TicketStatus current) =>
        AllowedTransitions[current].ToList();

    private async Task<(Ticket? Ticket, OperationResult? Error)> GetVisibleTicketOrFailAsync(int ticketId, ViewerContext viewer)
    {
        var ticket = await _uow.Tickets.GetByIdAsync(ticketId);
        return ticket == null || !CanSeeTicket(ticket, viewer)
            ? (null, OperationResult.Fail("Ticket was not found or you don't have access to it."))
            : (ticket, null);
    }

    private static bool CanSeeTicket(Ticket ticket, ViewerContext viewer)
    {
        if (viewer.IsSuperAdmin || ticket.CreatedById == viewer.UserId)
        {
            return true;
        }
        if (ticket.Category == TicketCategory.ItSupport)
        {
            return viewer.IsItStaff;
        }
        if (ticket.Category == TicketCategory.HrComplaint)
        {
            if (ticket.IsConfidential)
            {
                return viewer.IsHrManager;
            }
            return viewer.IsHrStaff;
        }
        return false;
    }

    private static TicketListItemDto MapListItem(Ticket t) => new()
    {
        Id = t.Id,
        Title = t.Title,
        Category = t.Category,
        Priority = t.Priority,
        Status = t.Status,
        IsConfidential = t.IsConfidential,
        IsEscalated = t.IsEscalated,
        CreatedByName = t.CreatedBy?.FullName ?? "—",
        AssignedToName = t.AssignedTo?.FullName,
        CreatedAt = t.CreatedAt,
        UpdatedAt = t.UpdatedAt,
        Rating = t.Rating
    };

    private static TicketAttachmentDto MapAttachment(TicketAttachment a) => new()
    {
        Id = a.Id,
        FileName = a.FileName,
        FilePath = a.FilePath,
        FileSize = a.FileSize
    };
}
