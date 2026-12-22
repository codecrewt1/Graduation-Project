using System.ComponentModel.DataAnnotations;

namespace InternalEmployeePortal.DAL.Entities;

public class Department
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = null!;

    [StringLength(300)]
    public string? Description { get; set; }

    public TimeOnly WorkStartTime { get; set; } = new TimeOnly(9, 0);

    public TimeOnly WorkEndTime { get; set; } = new TimeOnly(17, 0);

    public ICollection<ApplicationUser> Users { get; set; } = new List<ApplicationUser>();
    public ICollection<Announcement> Announcements { get; set; } = new List<Announcement>();
}
