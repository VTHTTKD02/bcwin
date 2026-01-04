using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ToDoListApp.Api.Data;
using ToDoListApp.Api.DTOs.Task;
using ToDoListApp.Api.Services.Interfaces;

namespace ToDoListApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TasksController : ControllerBase
    {
        private readonly ITaskService _taskService;
        private readonly ApplicationDbContext _context;

        public TasksController(ITaskService taskService, ApplicationDbContext context)
        {
            _taskService = taskService;
            _context = context;
        }

        [HttpGet("byproject/{projectId:int}")]
        public async Task<ActionResult<IEnumerable<TaskDto>>> GetTasksByProject(int projectId)
        {
            var tasks = await _taskService.GetTasksByProjectIdAsync(projectId);
            return Ok(tasks);
        }

        [HttpPost]
        public async Task<ActionResult<TaskDto>> CreateTask([FromBody] CreateTaskDto createDto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var reporterId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var newTask = await _taskService.CreateTaskAsync(createDto, reporterId);

            return CreatedAtAction(nameof(GetTaskById), new { id = newTask.TaskId }, newTask);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<TaskDto>> GetTaskById(int id)
        {
            var task = await _taskService.GetTaskByIdAsync(id);
            if (task == null) return NotFound(new { Message = "Không tìm thấy công việc" });
            return Ok(task);
        }

        // --- ĐÂY LÀ HÀM CẦN SỬA ---
        [HttpPut("{id:int}")]
        public async Task<ActionResult<TaskDto>> UpdateTask(int id, [FromBody] UpdateTaskDto updateDto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // 1. Lấy ID người dùng hiện tại
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out int userId))
            {
                return Unauthorized(new { Message = "Không xác thực được người dùng" });
            }

            try
            {
                // 2. Truyền userId vào Service (Nhớ là bạn phải sửa cả Interface và Service rồi nhé)
                var updatedTask = await _taskService.UpdateTaskAsync(id, updateDto, userId);

                if (updatedTask == null)
                {
                    return NotFound(new { Message = "Không tìm thấy công việc" });
                }

                return Ok(updatedTask);
            }
            catch (UnauthorizedAccessException ex)
            {
                // 3. Trả về 403 Forbidden nếu vi phạm quyền hạn
                return StatusCode(403, new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = ex.Message });
            }
        }
        // ---------------------------

        [HttpGet("my")]
        public async Task<ActionResult<IEnumerable<TaskDto>>> GetMyTasks()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var myTasks = await _context.Tasks
                .Where(t => t.AssigneeId == userId)
                .Include(t => t.Reporter)
                .Include(t => t.Assignee)
                .Include(t => t.Project)
                .Select(t => new TaskDto
                {
                    TaskId = t.TaskId,
                    TaskName = t.TaskName,
                    Description = t.Description,
                    Status = t.Status,
                    Priority = t.Priority,
                    CreatedAt = t.CreatedAt,
                    DueDate = t.DueDate,
                    ProjectId = t.ProjectId ?? 0,
                    ProjectName = t.Project != null ? t.Project.ProjectName : "Việc cá nhân",
                    ReporterId = t.ReporterId,
                    ReporterName = t.Reporter.FullName,
                    AssigneeId = t.AssigneeId,
                    AssigneeName = t.Assignee.FullName,
                    IsRecurring = t.IsRecurring,
                    RecurrenceRule = t.RecurrenceRule
                })
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return Ok(myTasks);
        }
    }
}