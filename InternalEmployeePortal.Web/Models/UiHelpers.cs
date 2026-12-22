using System.Text.RegularExpressions;
using InternalEmployeePortal.DAL.Enums;

namespace InternalEmployeePortal.Web.Models;

public static class EnumDisplay
{
    public static string Text(Enum value) => value switch
    {
        TicketStatus.Open => "Open",
        TicketStatus.InProgress => "In Progress",
        TicketStatus.WaitingForUser => "Waiting for User",
        TicketStatus.Resolved => "Resolved",
        TicketStatus.Closed => "Closed",

        TicketCategory.ItSupport => "IT Support",
        TicketCategory.HrComplaint => "HR Complaint",

        TicketPriority.Low => "Low",
        TicketPriority.Medium => "Medium",
        TicketPriority.High => "High",
        TicketPriority.Urgent => "Urgent",

        AttendanceStatus.Present => "Present",
        AttendanceStatus.Late => "Late",
        AttendanceStatus.Absent => "Absent",
        AttendanceStatus.HalfDay => "Half Day",
        AttendanceStatus.MissingCheckout => "Missing Checkout",

        EmploymentType.FullTime => "Full Time",
        EmploymentType.PartTime => "Part Time",
        EmploymentType.Intern => "Intern",
        EmploymentType.Contractor => "Contractor",

        WorkMode.OnSite => "On-Site",
        WorkMode.Remote => "Remote",
        WorkMode.Hybrid => "Hybrid",

        _ => Humanize(value.ToString())
    };

    public static string Role(string roleName) => roleName switch
    {
        "SuperAdmin" => "Super Admin",
        "DepartmentManager" => "Department Manager",
        "ItSupport" => "IT Support",
        "ItManager" => "IT Manager",
        "HrSpecialist" => "HR Specialist",
        "HrManager" => "HR Manager",
        _ => Humanize(roleName)
    };

    private static string Humanize(string name) =>
        Regex.Replace(name, "([a-z])([A-Z])", "$1 $2");
}

public static class BadgeColors
{
    public static string For(string displayText) => displayText switch
    {
        "Present" => "success",
        "Late" => "warning",
        "Absent" => "danger",
        "Half Day" => "info",
        "Missing Checkout" => "secondary",

        "Open" => "primary",
        "In Progress" => "info",
        "Waiting for User" => "warning",
        "Resolved" => "success",
        "Closed" => "secondary",

        "Low" => "secondary",
        "Medium" => "info",
        "High" => "warning",
        "Urgent" => "danger",

        _ => "secondary"
    };

    public static string ForActive(bool isActive) => isActive ? "success" : "secondary";
}
