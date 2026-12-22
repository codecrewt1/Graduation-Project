using System.ComponentModel.DataAnnotations;

namespace InternalEmployeePortal.DAL.Entities;

public class Announcement
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = null!;

    [Required, StringLength(4000)]
    public string Content { get; set; } = null!;

    [Required, StringLength(450)]
    public string CreatedById { get; set; } = null!;
    public ApplicationUser CreatedBy { get; set; } = null!;

    public int? TargetDepartmentId { get; set; }
    public Department? TargetDepartment { get; set; }

    public DateTime PublishedAt { get; set; } = DateTime.Now;

    public DateTime? ExpiresAt { get; set; }

    public bool IsActive { get; set; } = true;
}
