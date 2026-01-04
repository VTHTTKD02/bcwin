using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToDoListApp.Api.Data;
using ToDoListApp.Api.DTOs.Department; // <--- Import file DTO bạn vừa gửi
using ToDoListApp.Api.Models;

namespace ToDoListApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin,Manager")]
    public class DepartmentsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DepartmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. GET: api/departments (Lấy danh sách)
        [HttpGet]
        public async Task<IActionResult> GetDepartments()
        {
            // Trả về danh sách phòng ban
            var departments = await _context.Departments
                .Select(d => new
                {
                    d.DepartmentId,
                    d.DepartmentName,
                    d.Description
                })
                .ToListAsync();

            return Ok(departments);
        }

        // 2. POST: api/departments (Tạo mới - Dùng CreateDepartmentDto)
        [HttpPost]
        public async Task<IActionResult> CreateDepartment([FromBody] CreateDepartmentDto dto)
        {
            // 1. Validate dữ liệu theo các rules trong DTO (Required, StringLength...)
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // 2. Map từ DTO sang Entity
            var dept = new Department
            {
                DepartmentName = dto.DepartmentName,
                Description = dto.Description
            };

            _context.Departments.Add(dept);
            await _context.SaveChangesAsync();

            return Ok(dept);
        }

        // 3. PUT: api/departments/{id} (Cập nhật - Dùng CreateDepartmentDto)
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDepartment(int id, [FromBody] CreateDepartmentDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var existingDept = await _context.Departments.FindAsync(id);
            if (existingDept == null) return NotFound("Không tìm thấy phòng ban");

            // Cập nhật thông tin từ DTO
            existingDept.DepartmentName = dto.DepartmentName;
            existingDept.Description = dto.Description;

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { message = "Cập nhật thành công" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // 4. DELETE: api/departments/{id} (Xóa an toàn)
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDepartment(int id)
        {
            var dept = await _context.Departments.FindAsync(id);
            if (dept == null) return NotFound("Không tìm thấy phòng ban");

            try
            {
                // Gỡ nhân viên ra khỏi phòng ban
                var usersInDept = await _context.Users.Where(u => u.DepartmentId == id).ToListAsync();
                foreach (var user in usersInDept) user.DepartmentId = null;

                // Gỡ dự án ra khỏi phòng ban
                var projectsInDept = await _context.Projects.Where(p => p.DepartmentId == id).ToListAsync();
                foreach (var project in projectsInDept) project.DepartmentId = null;

                await _context.SaveChangesAsync();

                // Xóa phòng ban
                _context.Departments.Remove(dept);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Đã xóa phòng ban thành công" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi xóa: " + ex.Message });
            }
        }
    }
}