using InternalEmployeePortal.DAL.Data;
using InternalEmployeePortal.DAL.Entities;

namespace InternalEmployeePortal.DAL.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
        Users = new GenericRepository<ApplicationUser>(context);
        Departments = new GenericRepository<Department>(context);
        AttendanceRecords = new GenericRepository<AttendanceRecord>(context);
        Tickets = new GenericRepository<Ticket>(context);
        TicketMessages = new GenericRepository<TicketMessage>(context);
        TicketAttachments = new GenericRepository<TicketAttachment>(context);
        Announcements = new GenericRepository<Announcement>(context);
    }

    public IGenericRepository<ApplicationUser> Users { get; }
    public IGenericRepository<Department> Departments { get; }
    public IGenericRepository<AttendanceRecord> AttendanceRecords { get; }
    public IGenericRepository<Ticket> Tickets { get; }
    public IGenericRepository<TicketMessage> TicketMessages { get; }
    public IGenericRepository<TicketAttachment> TicketAttachments { get; }
    public IGenericRepository<Announcement> Announcements { get; }

    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();

    public void Dispose() => _context.Dispose();
}
