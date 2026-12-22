using System.ComponentModel.DataAnnotations;

namespace InternalEmployeePortal.DAL.Entities;

public class TicketMessage
{
    public int Id { get; set; }

    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;

    [Required, StringLength(450)]
    public string SenderId { get; set; } = null!;
    public ApplicationUser Sender { get; set; } = null!;

    [Required, StringLength(4000)]
    public string MessageBody { get; set; } = null!;

    public bool IsInternalNote { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<TicketAttachment> Attachments { get; set; } = new List<TicketAttachment>();
}
