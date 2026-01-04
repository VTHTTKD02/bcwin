using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using ToDoListApp.Api.Data;
using ToDoListApp.Api.DTOs.User;
using ToDoListApp.Api.Models;
using ToDoListApp.Api.Models.DTOs;

namespace ToDoListApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class UserController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;
        private readonly ApplicationDbContext _context;

        public UserController(
            UserManager<User> userManager,
            RoleManager<IdentityRole<int>> roleManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        // ==========================================
        // 1. GET: Lấy danh sách User (Full Info)
        // ==========================================
        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            // Sử dụng _context để Include bảng Department lấy tên phòng ban
            var users = await _context.Users
                                      .Include(u => u.Department)
                                      .ToListAsync();

            var userDtos = new List<UserDto>();

            foreach (var user in users)
            {
                // Lấy danh sách quyền của user này
                var roles = await _userManager.GetRolesAsync(user);

                userDtos.Add(new UserDto
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    UserName = user.UserName,
                    PhoneNumber = user.PhoneNumber,

                    // Thêm thông tin Password và Phòng ban để hiển thị lên WinForms
                    PasswordHash = user.PasswordHash,
                    DepartmentId = user.DepartmentId,
                    // Sửa dòng này trong hàm GetAllUsers
                    DepartmentName = user.Department != null ? user.Department.DepartmentName : "Chưa phân phòng",

                    Roles = roles,
                    Status = user.Status
                });
            }

            return Ok(userDtos);
        }

        // ==========================================
        // 2. POST: Tạo User mới
        // ==========================================
        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            if (await _userManager.FindByEmailAsync(model.Email) != null)
                return BadRequest("Email đã tồn tại.");
            if (await _userManager.FindByNameAsync(model.UserName) != null)
                return BadRequest("Username đã tồn tại.");

            var newUser = new User
            {
                UserName = model.UserName,
                Email = model.Email,
                FullName = model.FullName,
                PhoneNumber = model.PhoneNumber,
                EmailConfirmed = true,
                Status = "Active",
                DepartmentId = model.DepartmentId
            };

            var result = await _userManager.CreateAsync(newUser, model.Password);

            if (result.Succeeded)
            {
                // Nếu có Role gửi kèm thì gán luôn
                if (!string.IsNullOrEmpty(model.Role))
                {
                    if (await _roleManager.RoleExistsAsync(model.Role))
                    {
                        await _userManager.AddToRoleAsync(newUser, model.Role);
                    }
                }
                return Ok(new { message = "Tạo thành công!" });
            }
            return BadRequest(result.Errors);
        }

        // ==========================================
        // 3. PUT: Cập nhật thông tin User
        // ==========================================
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] ToDoListApp.Api.DTOs.UpdateUserDto model)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null) return NotFound(new { message = "Không tìm thấy nhân viên." });

            // Cập nhật thông tin cơ bản
            user.FullName = model.FullName;
            user.DepartmentId = model.DepartmentId;
            user.Status = model.Status;

            // Xử lý cập nhật Role (Quyền)
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (!currentRoles.Contains(model.Role))
            {
                // Xóa quyền cũ và thêm quyền mới
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (await _roleManager.RoleExistsAsync(model.Role))
                {
                    await _userManager.AddToRoleAsync(user, model.Role);
                }
            }

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded) return Ok(new { message = "Cập nhật thành công!" });

            return BadRequest(new { message = "Lỗi cập nhật." });
        }

        // ==========================================
        // 4. DELETE: Xóa User (Transaction an toàn)
        // ==========================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());
            if (user == null) return NotFound("Không tìm thấy nhân viên.");

            if (User.Identity.Name == user.UserName)
                return BadRequest("Không thể tự xóa chính mình.");

            // Bắt đầu giao dịch
            using var transaction = _context.Database.BeginTransaction();
            try
            {
                // A. DỌN DẸP DỮ LIỆU LIÊN QUAN

                // 1. Xóa khỏi dự án
                var memberships = await _context.ProjectMembers.Where(pm => pm.UserId == id).ToListAsync();
                if (memberships.Any()) _context.ProjectMembers.RemoveRange(memberships);

                // 2. Task được giao (Assignee) -> Set Null
                var assignedTasks = await _context.Tasks.Where(t => t.AssigneeId == id).ToListAsync();
                foreach (var task in assignedTasks) task.AssigneeId = null;

                // 3. Task do người này tạo (Reporter) -> Chuyển cho Admin hiện tại
                var reportedTasks = await _context.Tasks.Where(t => t.ReporterId == id).ToListAsync();
                if (reportedTasks.Any())
                {
                    var adminIdString = _userManager.GetUserId(User);
                    if (int.TryParse(adminIdString, out int adminId))
                    {
                        foreach (var task in reportedTasks) task.ReporterId = adminId;
                    }
                    else
                    {
                        _context.Tasks.RemoveRange(reportedTasks); // Fallback: Xóa nếu không tìm thấy Admin ID
                    }
                }

                // 4. Xóa Comment
                var comments = await _context.Comments.Where(c => c.UserId == id).ToListAsync();
                if (comments.Any()) _context.Comments.RemoveRange(comments);

                await _context.SaveChangesAsync();

                // B. XÓA USER
                var result = await _userManager.DeleteAsync(user);

                if (result.Succeeded)
                {
                    await transaction.CommitAsync();
                    return Ok(new { message = "Đã xóa vĩnh viễn nhân viên." });
                }
                else
                {
                    await transaction.RollbackAsync();
                    return BadRequest(result.Errors);
                }
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { message = "Lỗi Server: " + ex.Message });
            }
        }

        // ==========================================
        // 5. GET: Lấy danh sách tất cả Role (MỚI)
        // ==========================================
        [HttpGet("roles")]
        public async Task<IActionResult> GetRoles()
        {
            var roles = await _roleManager.Roles.ToListAsync();
            // Trả về danh sách tên quyền để hiển thị lên ComboBox
            return Ok(roles.Select(r => new { r.Id, r.Name }));
        }

        // ==========================================
        // 6. POST: Gán quyền cho User (MỚI)
        // ==========================================
        // [POST] api/user/assign-role
        [HttpPost("assign-role")]
        public async Task<IActionResult> AssignRole([FromBody] AssignRoleDto model)
        {
            var user = await _userManager.FindByNameAsync(model.UserName);
            if (user == null) return NotFound("Không tìm thấy User.");

            if (!await _roleManager.RoleExistsAsync(model.RoleName))
                return BadRequest($"Quyền '{model.RoleName}' không tồn tại.");

            // --- ĐOẠN CODE SỬA LẠI: XÓA QUYỀN CŨ -> THÊM QUYỀN MỚI ---

            // 1. Lấy danh sách quyền hiện tại của User
            var currentRoles = await _userManager.GetRolesAsync(user);

            // 2. Nếu User đang có quyền này rồi thì không làm gì cả
            if (currentRoles.Contains(model.RoleName))
            {
                return Ok(new { message = "User đã có quyền này rồi." });
            }

            // 3. Xóa hết quyền cũ (Để đảm bảo User chỉ có 1 quyền duy nhất theo logic App của bạn)
            var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                return BadRequest("Lỗi khi xóa quyền cũ.");
            }

            // 4. Thêm quyền mới
            var addResult = await _userManager.AddToRoleAsync(user, model.RoleName);

            if (addResult.Succeeded)
                return Ok(new { message = $"Cập nhật quyền thành công: {model.RoleName}" });

            return BadRequest(addResult.Errors);
        }

        // DTO phụ trợ cho chức năng Gán Quyền
        public class AssignRoleDto
        {
            public string UserName { get; set; }
            public string RoleName { get; set; }
        }
    }
}