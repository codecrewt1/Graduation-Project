namespace InternalEmployeePortal.BLL.DTOs;

public class AnnouncementDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string AuthorName { get; set; } = "";
    public string TargetName { get; set; } = "All Company";
    public DateTime PublishedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsActive { get; set; }
}

public class CreateAnnouncementDto
{
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string CreatedById { get; set; } = "";
    public int? TargetDepartmentId { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
