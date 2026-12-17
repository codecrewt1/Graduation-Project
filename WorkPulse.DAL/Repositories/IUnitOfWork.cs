using WorkPulse.DAL.Entities;
using WorkPulse.DAL.Repositories;

namespace WorkPulse.DAL.Repositories;

public interface IUnitOfWork : IDisposable
{
    IGenericRepository<ApplicationUser> Users { get; }
    IGenericRepository<Department> Departments { get; }
    IGenericRepository<AttendanceRecord> AttendanceRecords { get; }
    IGenericRepository<Ticket> Tickets { get; }
    IGenericRepository<TicketMessage> TicketMessages { get; }
    IGenericRepository<TicketAttachment> TicketAttachments { get; }
    IGenericRepository<Announcement> Announcements { get; }

    Task<int> SaveChangesAsync();
}
