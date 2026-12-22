namespace InternalEmployeePortal.DAL.Constants;

public static class RoleNames
{
    public const string Employee = "Employee";
    public const string DepartmentManager = "DepartmentManager";
    public const string ItSupport = "ItSupport";
    public const string ItManager = "ItManager";
    public const string HrSpecialist = "HrSpecialist";
    public const string HrManager = "HrManager";
    public const string SuperAdmin = "SuperAdmin";

    public static readonly string[] Assignable = { Employee, DepartmentManager, ItSupport, ItManager, HrSpecialist, HrManager };

    public static readonly string[] All = { Employee, DepartmentManager, ItSupport, ItManager, HrSpecialist, HrManager, SuperAdmin };

    public static readonly string[] HrAdmins = { HrSpecialist, HrManager, SuperAdmin };

    public static readonly string[] HrStaff = { HrSpecialist, HrManager };

    public static readonly string[] ItStaff = { ItSupport, ItManager };

    public static readonly string[] TicketStaff = { ItSupport, ItManager, HrSpecialist, HrManager };

}
