using JobPortal.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace JobPortal.Data;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Employer = "Employer";
    public const string Candidate = "Candidate";
}

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<ApplicationDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var config = sp.GetRequiredService<IConfiguration>();

        if (!await db.Database.CanConnectAsync())
            throw new InvalidOperationException(
                "Không kết nối được database JobPortal. Kiểm tra chuỗi kết nối và tên server.");

        // 1) Ba vai trò
        foreach (var role in new[] { Roles.Admin, Roles.Employer, Roles.Candidate })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 2) Tài khoản Admin (seed, không đăng ký được).
        //    Đặt bằng User Secrets, không hard-code mật khẩu thật vào repo:
        //    dotnet user-secrets set "Seed:AdminEmail" "admin@jobportal.local"
        //    dotnet user-secrets set "Seed:AdminPassword" "<mật khẩu mạnh>"
        var adminEmail = config["Seed:AdminEmail"] ?? "admin@jobportal.local";
        var adminPassword = config["Seed:AdminPassword"] ?? "Admin@12345";

        if (await userManager.FindByEmailAsync(adminEmail) is null)
        {
            var admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "Quản trị viên",
                IsActive = true
            };
            var result = await userManager.CreateAsync(admin, adminPassword);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, Roles.Admin);
            else
                throw new InvalidOperationException(
                    "Không tạo được tài khoản Admin: " +
                    string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        // 3) Danh mục mẫu
        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(
                new Category { Name = "Công nghệ thông tin" },
                new Category { Name = "Kế toán - Kiểm toán" },
                new Category { Name = "Kinh doanh - Bán hàng" },
                new Category { Name = "Marketing" },
                new Category { Name = "Nhân sự" },
                new Category { Name = "Thiết kế" },
                new Category { Name = "Giáo dục" });
        }

        if (!await db.Locations.AnyAsync())
        {
            db.Locations.AddRange(
                new Location { Name = "TP. Hồ Chí Minh" },
                new Location { Name = "Hà Nội" },
                new Location { Name = "Đà Nẵng" },
                new Location { Name = "Cần Thơ" },
                new Location { Name = "Bình Dương" },
                new Location { Name = "Làm việc từ xa" });
        }

        await db.SaveChangesAsync();
    }
}
