using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ToDoListApp.Api.Data;
using ToDoListApp.Api.DTOs.Stats;

namespace ToDoListApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")] // Chỉ Admin mới xem được thống kê
    public class StatisticsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public StatisticsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. GET: api/statistics/general (Lấy số liệu tổng quát)
        [HttpGet("general")]
        public async Task<IActionResult> GetGeneralStats()
        {
            try
            {
                var stats = new GeneralStatsDto
                {
                    TotalUsers = await _context.Users.CountAsync(),
                    TotalDepartments = await _context.Departments.CountAsync(),
                    TotalProjects = await _context.Projects.CountAsync(),
                    TotalTasks = await _context.Tasks.CountAsync()
                };

                return Ok(stats);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // 2. GET: api/statistics/tasks (Lấy số liệu vẽ biểu đồ Task)
        [HttpGet("tasks")]
        public async Task<IActionResult> GetTaskStats()
        {
            try
            {
                var tasks = await _context.Tasks.ToListAsync();

                var stats = new TaskStatusStatsDto
                {
                    ToDo = tasks.Count(t => t.Status == 0),
                    InProgress = tasks.Count(t => t.Status == 1),
                    Done = tasks.Count(t => t.Status == 2)
                };

                return Ok(stats);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}