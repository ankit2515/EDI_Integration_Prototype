using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace EDI_Integration_Prototype.Data
{
    public static class DbSeeder
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();

            //Create Roles
            string[] roles = { "Admin", "User", "HRManager" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            //create Admin User
            var adminEmail = "admin@edi.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null) 
            {
                adminUser = new IdentityUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(adminUser, "Admin@123");
                if (result.Succeeded) 
                {
                    //assign Admin and HR Manager roles
                    await userManager.AddToRolesAsync(adminUser, new[] { "Admin", "HRManager" });
                }
            }

            //create regular user for testing
            var userEmail = "User@edi.com";
            var regularUser = await userManager.FindByEmailAsync(userEmail);

            if (regularUser == null)
            {
                regularUser = new IdentityUser
                {
                    UserName = userEmail,
                    Email = userEmail,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(regularUser, "User@123");
                if (result.Succeeded)
                {
                    //assign Admin and HR Manager roles
                    await userManager.AddToRoleAsync(regularUser, "User");
                }
            }
        }
    }
}

//You use IServiceProvider in seeding because you’re outside of normal DI injection (like controllers).
//It gives you access to fully configured Identity services without manually wiring dependencies. That’s what makes seeding clean and reliable.

/* IServiceProvider provides ready-made service instances instead of creating them manually
 
// With IServiceProvider
var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

// Without IServiceProvider
var userManager = new UserManager(
    store,
    options,
    passwordHasher,
    validators,
    ...
);


 */
