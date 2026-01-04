// File: Data/DbSeeder.cs
using Microsoft.AspNetCore.Identity;
using ToDoListApp.Api.Models;
using System;

namespace ToDoListApp.Api.Data
{
    public static class DbSeeder
    {
        public static async System.Threading.Tasks.Task SeedRolesAndAdminAsync(IServiceProvider service)
        {
            var userManager = service.GetService<UserManager<User>>();
            var roleManager = service.GetService<RoleManager<IdentityRole<int>>>();

            // 1. Tạo 3 Role: Admin, Manager, Member
            await CreateRoleAsync(roleManager, "Admin");   // Quản trị hệ thống
            await CreateRoleAsync(roleManager, "Manager"); // Quản lý dự án
            await CreateRoleAsync(roleManager, "Member");  // Nhân viên (Đổi User -> Member cho chuẩn)

            // 2. Tạo Admin mặc định
            var adminEmail = "admin@wework.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                var newAdmin = new User { UserName = "admin", Email = adminEmail, FullName = "System Administrator", EmailConfirmed = true };
                await userManager.CreateAsync(newAdmin, "Admin@123");
                await userManager.AddToRoleAsync(newAdmin, "Admin");
            }

            // 3. (Tùy chọn) Tạo thử 1 ông Manager để test
            var managerEmail = "manager@wework.com";
            if (await userManager.FindByEmailAsync(managerEmail) == null)
            {
                var newManager = new User { UserName = "manager", Email = managerEmail, FullName = "Project Manager", EmailConfirmed = true };
                await userManager.CreateAsync(newManager, "Manager@123");
                await userManager.AddToRoleAsync(newManager, "Manager");
            }
        }

        private static async System.Threading.Tasks.Task CreateRoleAsync(RoleManager<IdentityRole<int>> roleManager, string roleName)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole<int> { Name = roleName });
            }
        }
    }
}