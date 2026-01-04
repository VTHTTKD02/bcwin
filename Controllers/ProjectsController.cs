using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToDoListApp.Api.Data;
using ToDoListApp.Api.DTOs.Project;
using ToDoListApp.Api.Models;
using ToDoListApp.Api.Services.Interfaces;
using System.Security.Claims;

namespace ToDoListApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ProjectsController : ControllerBase
    {
        private readonly IProjectService _projectService;
        private readonly UserManager<User> _userManager;
        private readonly ApplicationDbContext _context;

        public ProjectsController(
            IProjectService projectService,
            UserManager<User> userManager,
            ApplicationDbContext context)
        {
            _projectService = projectService;
            _userManager = userManager;
            _context = context;
        }

        // 1. Lấy danh sách dự án
        [HttpGet]
        public async Task<IActionResult> GetProjects()
        {
            try
            {
                var userIdStr = _userManager.GetUserId(User);
                if (userIdStr == null) return Unauthorized();
                int userId = int.Parse(userIdStr);

                var user = await _userManager.FindByIdAsync(userIdStr);
                var roles = await _userManager.GetRolesAsync(user);

                if (roles.Contains("Admin"))
                {
                    // === ADMIN ===
                    var projects = await _context.Projects
                        .Include(p => p.Department)
                        .OrderByDescending(p => p.ProjectId)
                        .Select(p => new ProjectDto
                        {
                            ProjectId = p.ProjectId,
                            ProjectName = p.ProjectName,
                            Description = p.Description,
                            StartDate = p.StartDate,
                            EndDate = p.EndDate,
                            DepartmentId = p.DepartmentId,

                            // SỬA LỖI TẠI ĐÂY: DepartmentName thay vì Name
                            DepartmentName = p.Department != null ? p.Department.DepartmentName : "Chưa phân loại",
                            CurrentUserRole = "Admin"
                        })
                        .ToListAsync();

                    return Ok(projects);
                }
                else
                {
                    // === USER ===
                    var myProjects = await _context.ProjectMembers
                        .Where(pm => pm.UserId == userId)
                        .Include(pm => pm.Project)
                            .ThenInclude(p => p.Department)
                        .OrderByDescending(pm => pm.ProjectId)
                        .Select(pm => new ProjectDto
                        {
                            ProjectId = pm.Project.ProjectId,
                            ProjectName = pm.Project.ProjectName,
                            Description = pm.Project.Description,
                            StartDate = pm.Project.StartDate,
                            EndDate = pm.Project.EndDate,
                            DepartmentId = pm.Project.DepartmentId,

                            // SỬA LỖI TẠI ĐÂY: DepartmentName thay vì Name
                            DepartmentName = pm.Project.Department != null ? pm.Project.Department.DepartmentName : "Chưa phân loại",
                            CurrentUserRole = pm.Role
                        })
                        .ToListAsync();

                    return Ok(myProjects);
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Lỗi Server: {ex.Message}");
            }
        }

        // 2. Tạo dự án mới
        [HttpPost]
        public async Task<ActionResult<ProjectDto>> CreateProject([FromBody] CreateProjectDto createDto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var newProjectDto = await _projectService.CreateProjectAsync(createDto);

                var userIdStr = _userManager.GetUserId(User);
                int userId = int.Parse(userIdStr);

                var member = new ProjectMember
                {
                    ProjectId = newProjectDto.ProjectId,
                    UserId = userId,
                    Role = "Leader",
                    JoinedAt = DateTime.Now
                };

                _context.ProjectMembers.Add(member);
                await _context.SaveChangesAsync();

                newProjectDto.CurrentUserRole = "Leader";

                return CreatedAtAction(nameof(GetProjects), new { id = newProjectDto.ProjectId }, newProjectDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        // 3. DELETE: Xóa dự án
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProject(int id)
        {
            var project = await _context.Projects.FindAsync(id);
            if (project == null) return NotFound(new { message = "Không tìm thấy dự án." });

            var userIdStr = _userManager.GetUserId(User);
            var user = await _userManager.FindByIdAsync(userIdStr);
            var roles = await _userManager.GetRolesAsync(user);

            // === SỬA ĐOẠN NÀY: Cho phép Admin HOẶC Leader xóa ===
            bool isAllowed = false;
            if (roles.Contains("Admin"))
            {
                isAllowed = true;
            }
            else
            {
                // Kiểm tra xem user có phải Leader của dự án này không
                var isLeader = await _context.ProjectMembers
                    .AnyAsync(pm => pm.ProjectId == id && pm.UserId == int.Parse(userIdStr) && pm.Role == "Leader");

                if (isLeader) isAllowed = true;
            }

            if (!isAllowed)
            {
                return StatusCode(403, new { message = "Bạn không có quyền xóa dự án này." });
            }

            try
            {
                // (Giữ nguyên đoạn xóa thành viên và tasks bên dưới...)
                var members = await _context.ProjectMembers.Where(pm => pm.ProjectId == id).ToListAsync();
                if (members.Any()) _context.ProjectMembers.RemoveRange(members);

                var tasks = await _context.Tasks.Where(t => t.ProjectId == id).ToListAsync();
                if (tasks.Any()) _context.Tasks.RemoveRange(tasks);

                _context.Projects.Remove(project);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Đã xóa dự án thành công." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Lỗi khi xóa: " + ex.Message });
            }
        }

        // 4. GET: Lấy chi tiết
        [HttpGet("{id}")]
        public async Task<IActionResult> GetProject(int id)
        {
            var project = await _context.Projects
                .Include(p => p.Department)
                .FirstOrDefaultAsync(p => p.ProjectId == id);

            if (project == null) return NotFound();

            var userIdStr = _userManager.GetUserId(User);
            int userId = int.Parse(userIdStr);
            var user = await _userManager.FindByIdAsync(userIdStr);
            var roles = await _userManager.GetRolesAsync(user);

            string myRole = "None";

            if (roles.Contains("Admin"))
            {
                myRole = "Admin";
            }
            else
            {
                var member = await _context.ProjectMembers
                    .FirstOrDefaultAsync(pm => pm.ProjectId == id && pm.UserId == userId);

                if (member == null) return Forbid();
                myRole = member.Role;
            }

            var projectDto = new ProjectDto
            {
                ProjectId = project.ProjectId,
                ProjectName = project.ProjectName,
                Description = project.Description,
                StartDate = project.StartDate,
                EndDate = project.EndDate,
                DepartmentId = project.DepartmentId,
                // SỬA LỖI TẠI ĐÂY: DepartmentName
                DepartmentName = project.Department != null ? project.Department.DepartmentName : "Chưa phân loại",
                CurrentUserRole = myRole
            };

            return Ok(projectDto);
        }

        // 5. PUT: Sửa dự án
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateProject(int id, [FromBody] CreateProjectDto updateDto)
        {
            var project = await _context.Projects.FindAsync(id);
            if (project == null) return NotFound(new { message = "Không tìm thấy dự án" });

            var userIdStr = _userManager.GetUserId(User);
            var user = await _userManager.FindByIdAsync(userIdStr);
            var roles = await _userManager.GetRolesAsync(user);

            bool isAllowed = false;
            if (roles.Contains("Admin")) isAllowed = true;
            else
            {
                var isLeader = await _context.ProjectMembers
                    .AnyAsync(pm => pm.ProjectId == id && pm.UserId == int.Parse(userIdStr) && pm.Role == "Leader");
                if (isLeader) isAllowed = true;
            }

            if (!isAllowed)
            {
                return StatusCode(403, new { message = "Chỉ Admin hoặc Leader mới được sửa dự án." });
            }

            project.ProjectName = updateDto.ProjectName;
            project.Description = updateDto.Description;
            project.StartDate = updateDto.StartDate;
            project.EndDate = updateDto.EndDate;
            project.DepartmentId = updateDto.DepartmentId;

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new { message = "Cập nhật dự án thành công!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}