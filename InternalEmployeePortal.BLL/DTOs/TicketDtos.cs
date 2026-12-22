using InternalEmployeePortal.DAL.Enums;

namespace InternalEmployeePortal.BLL.DTOs;

public class TicketListItemDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public TicketCategory Category { get; set; }
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; }
    public bool IsConfidential { get; set; }
    public bool IsEscalated { get; set; }
    public string CreatedByName { get; set; } = "";
    public string? AssignedToName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int? Rating { get; set; }
}

public class TicketAttachmentDto
{
    public int Id { get; set; }
    public string FileName { get; set; } = "";
    public string FilePath { get; set; } = "";
    public long FileSize { get; set; }
}

public class TicketMessageDto
{
    public int Id { get; set; }
    public string SenderName { get; set; } = "";
    public string SenderId { get; set; } = "";
    public string MessageBody { get; set; } = "";
    public bool IsInternalNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<TicketAttachmentDto> Attachments { get; set; } = new();
}

public class TicketDetailDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public TicketCategory Category { get; set; }
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; }
    public bool IsConfidential { get; set; }
    public bool IsEscalated { get; set; }
    public string CreatedById { get; set; } = "";
    public string CreatedByName { get; set; } = "";
    public string? AssignedToId { get; set; }
    public string? AssignedToName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public int? Rating { get; set; }
    public string? RatingFeedback { get; set; }
    public List<TicketAttachmentDto> TicketAttachments { get; set; } = new();
    public List<TicketMessageDto> Messages { get; set; } = new();
}

public class TicketCreateDto
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public TicketCategory Category { get; set; }
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public bool IsConfidential { get; set; }
    public string CreatedById { get; set; } = "";
}

public class TicketMessageCreateDto
{
    public int TicketId { get; set; }
    public string SenderId { get; set; } = "";
    public string MessageBody { get; set; } = "";
    public bool IsInternalNote { get; set; }
}

public class TicketRateDto
{
    public int TicketId { get; set; }
    public string UserId { get; set; } = "";
    public int Rating { get; set; }
    public string? Feedback { get; set; }
}

public class TicketFilterDto
{
    public TicketCategory? Category { get; set; }
    public TicketStatus? Status { get; set; }
    public TicketPriority? Priority { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
