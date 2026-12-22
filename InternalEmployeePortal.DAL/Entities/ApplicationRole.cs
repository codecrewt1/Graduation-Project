using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace InternalEmployeePortal.DAL.Entities;

public class ApplicationRole : IdentityRole
{
    public ApplicationRole() { }

    public ApplicationRole(string roleName) : base(roleName) { }

    [StringLength(200)]
    public string? Description { get; set; }
}
