using AspApp.Helpers;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AspApp.Database;

//*************** DataProtection_DbContext ****************
public class DataProtection_DbContext : DbContext, IDataProtectionKeyContext
{
    public DataProtection_DbContext(DbContextOptions<DataProtection_DbContext> options)
    : base(options) { }

    // This maps to the table that stores keys
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; }
}

//*************** Identity_DbContext ****************
public class Identity_DbContext : IdentityDbContext<MyIdentityUser, IdentityRole<Guid>, Guid>
{
    public Identity_DbContext(DbContextOptions<Identity_DbContext> options) : base(options) { }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        //*************************** Index Columns *********************************
        modelBuilder.Entity<MyIdentityUser>()
        .HasIndex(u => u.CreatedAt);
    }
}
public class MyIdentityUser : IdentityUser<Guid>
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

//*************** OpenIddict_DbContext ****************
public class OpenIddict_DbContext : DbContext
{
    public OpenIddict_DbContext(DbContextOptions<OpenIddict_DbContext> options)
        : base(options) { }
}

//*************** Identity_DbContext ****************
public static class IdentityDb_Initializer
{
    public static async Task StartInitializing(
        Identity_DbContext identityDb,
        UserManager<MyIdentityUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        IConfiguration configuration,
        UserAccountManager userAccManager
    )
    {
        string adminEmail = configuration["Identity:AdminEmail"]!;
        string adminUserName = configuration["Identity:AdminUserName"]!;
        string adminPassword = configuration["Identity:AdminPassword"]!;
        string adminRoleName = configuration["Identity:AdminRoleName"]!;

        await identityDb.Database.MigrateAsync();

        //***** Create "admin" Identity *****
        MyIdentityUser? admin = await userManager.FindByNameAsync("admin");
        if (admin == null)
        {
            admin = new MyIdentityUser
            {
                UserName = adminUserName,
                Email = adminEmail,
                EmailConfirmed = true,
            };
            IdentityResult result = await userManager.CreateAsync(admin, adminPassword);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    Console.WriteLine(error.Description);
                    //_logger.LogWarning(error.Description);
                }
                return;
            }

            // send new user to profile manager
            UserAccManager_NewUserModel newUserAccountModel = new()
            {
                Id = admin.Id,
            };
            await userAccManager.CreateNewUser(newUserAccountModel);
        }

        //***** Seed Roles *****
        if (await roleManager.FindByNameAsync(adminRoleName) == null)
        {
            await roleManager.CreateAsync(new IdentityRole<Guid>(adminRoleName));
            await userManager.AddToRoleAsync(admin, adminRoleName);
        }
    }
}
