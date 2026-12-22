using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using InternalEmployeePortal.BLL.Common;
using InternalEmployeePortal.DAL.Entities;

namespace InternalEmployeePortal.Web.Infrastructure;

public class AppClaimsPrincipalFactory : UserClaimsPrincipalFactory<ApplicationUser, ApplicationRole>
{
    public AppClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        IOptions<IdentityOptions> optionsAccessor)
        : base(userManager, roleManager, optionsAccessor)
    {
    }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim("FullName", user.FullName));
        identity.AddClaim(new Claim("DepartmentId", user.DepartmentId?.ToString() ?? ""));
        return identity;
    }
}

public static class ClaimsPrincipalExtensions
{
    public static string? GetFullName(this ClaimsPrincipal user) => user.FindFirst("FullName")?.Value;

    public static string? GetDepartmentId(this ClaimsPrincipal user) => user.FindFirst("DepartmentId")?.Value;

    public static int? GetDepartmentIdValue(this ClaimsPrincipal user) =>
        int.TryParse(user.GetDepartmentId(), out var id) ? id : null;

    public static ViewerContext ToViewer(this ClaimsPrincipal user) => new()
    {
        UserId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
        Roles = user.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList()
    };
}

public static class ControllerExtensions
{
    public static void SetResultMessage(this Controller controller, OperationResult result)
    {
        controller.TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] =
            result.Success ? result.SuccessMessage : result.ErrorMessage;
    }
}
