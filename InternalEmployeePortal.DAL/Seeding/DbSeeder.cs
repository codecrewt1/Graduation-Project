using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using InternalEmployeePortal.DAL.Constants;
using InternalEmployeePortal.DAL.Data;
using InternalEmployeePortal.DAL.Entities;

namespace InternalEmployeePortal.DAL.Seeding;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, string superAdminEmail, string superAdminPassword, string superAdminFullName)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        var roleDescriptions = new Dictionary<string, string>
        {
            [RoleNames.Employee] = "Regular staff — check in/out, open tickets, read announcements.",
            [RoleNames.DepartmentManager] = "Manages a department — sees team attendance and posts department notices.",
            [RoleNames.ItSupport] = "IT queue agent — handles IT support tickets.",
            [RoleNames.ItManager] = "IT queue manager — same as ItSupport plus team oversight.",
            [RoleNames.HrSpecialist] = "HR agent — creates employees, manages attendance, handles non-confidential HR complaints.",
            [RoleNames.HrManager] = "HR manager — full HR access including confidential complaints.",
            [RoleNames.SuperAdmin] = "Full system access — every module and every queue."
        };

        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole(roleName)
                {
                    Description = roleDescriptions[roleName]
                });
            }
        }

        if (await userManager.FindByEmailAsync(superAdminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = superAdminEmail,
                Email = superAdminEmail,
                EmailConfirmed = true,
                FullName = superAdminFullName,
                JobTitle = "Super Admin",
                HireDate = DateOnly.FromDateTime(DateTime.Now),
                IsActive = true
            };

            var result = await userManager.CreateAsync(admin, superAdminPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, RoleNames.SuperAdmin);
            }
            else
            {
                throw new InvalidOperationException(
                    "Failed to seed the SuperAdmin account: " + string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await context.Departments.AnyAsync())
        {
            context.Departments.AddRange(
                new Department { Name = "Information Technology", Description = "Infrastructure, development and internal IT support.", WorkStartTime = new TimeOnly(9, 0), WorkEndTime = new TimeOnly(17, 0) },
                new Department { Name = "Human Resources", Description = "Recruitment, employee relations and complaints handling.", WorkStartTime = new TimeOnly(9, 0), WorkEndTime = new TimeOnly(17, 0) },
                new Department { Name = "Finance", Description = "Accounting, payroll and budgeting.", WorkStartTime = new TimeOnly(9, 0), WorkEndTime = new TimeOnly(17, 0) },
                new Department { Name = "Sales", Description = "Client acquisition and account management.", WorkStartTime = new TimeOnly(9, 30), WorkEndTime = new TimeOnly(17, 30) },
                new Department { Name = "Operations", Description = "Day-to-day business operations.", WorkStartTime = new TimeOnly(8, 30), WorkEndTime = new TimeOnly(16, 30) },
                new Department { Name = "Marketing", Description = "Brand, campaigns and communications.", WorkStartTime = new TimeOnly(9, 0), WorkEndTime = new TimeOnly(17, 0) }
            );
            await context.SaveChangesAsync();
        }
    }

}
