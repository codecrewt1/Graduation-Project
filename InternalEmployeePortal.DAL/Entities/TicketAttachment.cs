using System.ComponentModel.DataAnnotations;

namespace InternalEmployeePortal.DAL.Entities;

public class TicketAttachment
{
    public int Id { get; set; }

    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;

    public int? TicketMessageId { get; set; }
    public TicketMessage? TicketMessage { get; set; }

    [Required, StringLength(260)]
    public string FileName { get; set; } = null!;

    [Required, StringLength(400)]
    public string FilePath { get; set; } = null!;

    public long FileSize { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.Now;
}
