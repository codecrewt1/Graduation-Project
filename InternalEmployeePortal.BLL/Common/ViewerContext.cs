using InternalEmployeePortal.DAL.Constants;

namespace InternalEmployeePortal.BLL.Common;

public class ViewerContext
{
    public string UserId { get; set; } = "";
    public IReadOnlyCollection<string> Roles { get; set; } = Array.Empty<string>();

    public bool IsSuperAdmin => Roles.Contains(RoleNames.SuperAdmin);
    public bool IsManager => Roles.Contains(RoleNames.DepartmentManager);
    public bool IsHrManager => Roles.Contains(RoleNames.HrManager);
    public bool IsHrAdmin => IsSuperAdmin || Roles.Any(r => RoleNames.HrAdmins.Contains(r));
    public bool IsHrStaff => IsSuperAdmin || Roles.Any(r => RoleNames.HrStaff.Contains(r));
    public bool IsItStaff => IsSuperAdmin || Roles.Any(r => RoleNames.ItStaff.Contains(r));
    public bool IsTicketStaff => IsSuperAdmin || Roles.Any(r => RoleNames.TicketStaff.Contains(r));
}
