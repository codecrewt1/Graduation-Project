using System.ComponentModel.DataAnnotations;
using InternalEmployeePortal.DAL.Enums;

namespace InternalEmployeePortal.DAL.Entities;

public class Ticket
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = null!;

    [Required, StringLength(4000)]
    public string Description { get; set; } = null!;

    public TicketCategory Category { get; set; }

    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    public TicketStatus Status { get; set; } = TicketStatus.Open;

    public bool IsConfidential { get; set; }

    public bool IsEscalated { get; set; }

    [Required, StringLength(450)]
    public string CreatedById { get; set; } = null!;
    public ApplicationUser CreatedBy { get; set; } = null!;

    [StringLength(450)]
    public string? AssignedToId { get; set; }
    public ApplicationUser? AssignedTo { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public DateTime? ClosedAt { get; set; }

    public int? Rating { get; set; }

    [StringLength(1000)]
    public string? RatingFeedback { get; set; }

    public ICollection<TicketMessage> Messages { get; set; } = new List<TicketMessage>();
    public ICollection<TicketAttachment> Attachments { get; set; } = new List<TicketAttachment>();
}
