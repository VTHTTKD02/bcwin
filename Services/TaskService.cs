// File: Services/TaskService.cs
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ToDoListApp.Api.Data;
using ToDoListApp.Api.DTOs.Task;
using ToDoListApp.Api.Models;
using ToDoListApp.Api.Services.Interfaces;
using ToDoListApp.Api.Services; // Cần thiết để dùng FcmService
using Task = ToDoListApp.Api.Models.Task;
using System.Security.Claims;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ToDoListApp.Api.Services
{
    public class TaskService : ITaskService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly FcmService _fcmService; // <--- Khai báo FcmService

        // SỬA CONSTRUCTOR ĐỂ TIÊM (INJECT) FcmService
        public TaskService(ApplicationDbContext context, UserManager<User> userManager, FcmService fcmService)
        {
            _context = context;
            _userManager = userManager;
            _fcmService = fcmService; // <--- Gán giá trị
        }

        public async Task<IEnumerable<TaskDto>> GetTasksByProjectIdAsync(int projectId)
        {
            var tasks = await _context.Tasks
                .Where(t => t.ProjectId == projectId)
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
                    ProjectName = t.Project != null ? t.Project.ProjectName : null,
                    ReporterId = t.ReporterId,
                    ReporterName = t.Reporter.FullName,
                    AssigneeId = t.AssigneeId,
                    AssigneeName = t.Assignee != null ? t.Assignee.FullName : "Chưa gán",
                    IsRecurring = t.IsRecurring,
                    RecurrenceRule = t.RecurrenceRule
                })
                .ToListAsync();
            return tasks;
        }

        public async Task<TaskDto> CreateTaskAsync(CreateTaskDto createDto, int reporterId)
        {
            if (createDto.ProjectId != null)
            {
                var projectExists = await _context.Projects.AnyAsync(p => p.ProjectId == createDto.ProjectId.Value);
                if (!projectExists)
                {
                    throw new KeyNotFoundException($"Không tìm thấy dự án với ID: {createDto.ProjectId.Value}");
                }
            }

            var reporterUser = await _userManager.FindByIdAsync(reporterId.ToString());
            if (reporterUser == null) { throw new KeyNotFoundException($"Không tìm thấy người dùng với ID: {reporterId}"); }

            int? actualAssigneeId = createDto.AssigneeId;
            if (createDto.ProjectId == null)
            {
                actualAssigneeId = reporterId;
            }

            var newTask = new Task
            {
                TaskName = createDto.TaskName,
                Description = createDto.Description,
                ProjectId = createDto.ProjectId,
                Status = createDto.Status,
                Priority = createDto.Priority,
                DueDate = createDto.DueDate,
                AssigneeId = actualAssigneeId,
                ReporterId = reporterId,
                CreatedAt = DateTime.UtcNow,
                IsRecurring = createDto.IsRecurring,
                RecurrenceRule = createDto.IsRecurring ? createDto.RecurrenceRule : null
            };

            _context.Tasks.Add(newTask);
            await _context.SaveChangesAsync();

            User? assigneeUser = null;
            if (newTask.AssigneeId != null)
            {
                assigneeUser = await _userManager.FindByIdAsync(newTask.AssigneeId.Value.ToString());
                newTask.Assignee = assigneeUser;
            }
            if (newTask.ProjectId != null)
            {
                await _context.Entry(newTask).Reference(t => t.Project).LoadAsync();
            }

            // --- LOGIC GỬI THÔNG BÁO KHI TẠO TASK ---
            if (newTask.AssigneeId != null && newTask.AssigneeId != reporterId)
            {
                var assignee = await _userManager.FindByIdAsync(newTask.AssigneeId.ToString());

                if (assignee != null && !string.IsNullOrEmpty(assignee.FcmToken))
                {
                    await _fcmService.SendNotification(
                        assignee.FcmToken,
                        "Bạn có việc mới!",
                        $"Đã được giao công việc: {newTask.TaskName}"
                    );
                }
            }
            // ------------------------------------

            return new TaskDto
            {
                TaskId = newTask.TaskId,
                TaskName = newTask.TaskName,
                Description = newTask.Description,
                Status = newTask.Status,
                Priority = newTask.Priority,
                CreatedAt = newTask.CreatedAt,
                DueDate = newTask.DueDate,
                ProjectId = newTask.ProjectId ?? 0,
                ProjectName = newTask.Project?.ProjectName ?? (newTask.ProjectId == null ? "Việc cá nhân" : null),
                ReporterId = newTask.ReporterId,
                ReporterName = reporterUser.FullName,
                AssigneeId = newTask.AssigneeId,
                AssigneeName = assigneeUser?.FullName,
                IsRecurring = newTask.IsRecurring,
                RecurrenceRule = newTask.RecurrenceRule
            };
        }

        public async Task<TaskDto> GetTaskByIdAsync(int taskId)
        {
            var task = await _context.Tasks
                .Include(t => t.Reporter)
                .Include(t => t.Assignee)
                .Include(t => t.Project)
                .FirstOrDefaultAsync(t => t.TaskId == taskId);

            if (task == null) { return null; }

            return new TaskDto
            {
                TaskId = task.TaskId,
                TaskName = task.TaskName,
                Description = task.Description,
                Status = task.Status,
                Priority = task.Priority,
                CreatedAt = task.CreatedAt,
                DueDate = task.DueDate,
                ProjectId = task.ProjectId ?? 0,
                ProjectName = task.Project?.ProjectName ?? (task.ProjectId == null ? "Việc cá nhân" : null),
                ReporterId = task.ReporterId,
                ReporterName = task.Reporter.FullName,
                AssigneeId = task.AssigneeId,
                AssigneeName = task.Assignee?.FullName,
                IsRecurring = task.IsRecurring,
                RecurrenceRule = task.RecurrenceRule
            };
        }

        public async Task<TaskDto> UpdateTaskAsync(int taskId, UpdateTaskDto updateDto, int userId)
        {
            var taskToUpdate = await _context.Tasks.FindAsync(taskId);
            if (taskToUpdate == null) { return null; }

            // 1. Kiểm tra Admin
            var user = await _userManager.FindByIdAsync(userId.ToString());
            var roles = await _userManager.GetRolesAsync(user);
            bool isAdmin = roles.Contains("Admin");

            // 2. Kiểm tra vai trò
            bool isReporter = (taskToUpdate.ReporterId == userId);
            bool isAssignee = (taskToUpdate.AssigneeId == userId);

            // Ghi lại Assignee cũ để so sánh
            int? oldAssigneeId = taskToUpdate.AssigneeId;
            int oldStatus = taskToUpdate.Status;

            if (isAdmin || isReporter)
            {
                // Quyền cao nhất: Sửa được tất cả
                taskToUpdate.TaskName = updateDto.TaskName;
                taskToUpdate.Description = updateDto.Description;
                taskToUpdate.Status = updateDto.Status;
                taskToUpdate.Priority = updateDto.Priority;
                taskToUpdate.DueDate = updateDto.DueDate;
                taskToUpdate.AssigneeId = updateDto.AssigneeId;
                taskToUpdate.IsRecurring = updateDto.IsRecurring;
                taskToUpdate.RecurrenceRule = updateDto.IsRecurring ? updateDto.RecurrenceRule : null;
            }
            else if (isAssignee)
            {
                // Người được giao: Chỉ sửa Status
                taskToUpdate.Status = updateDto.Status;
                // Các trường khác giữ nguyên
            }
            else
            {
                // Người lạ: Cấm sửa
                throw new UnauthorizedAccessException("Bạn không có quyền chỉnh sửa công việc này.");
            }

            await _context.SaveChangesAsync();

            // Load lại thông tin để trả về
            await _context.Entry(taskToUpdate).Reference(t => t.Reporter).LoadAsync();
            User? assigneeUser = null;
            if (taskToUpdate.AssigneeId != null)
            {
                assigneeUser = await _userManager.FindByIdAsync(taskToUpdate.AssigneeId.Value.ToString());
            }
            if (taskToUpdate.ProjectId != null)
            {
                await _context.Entry(taskToUpdate).Reference(t => t.Project).LoadAsync();
            }

            // --- LOGIC GỬI THÔNG BÁO KHI CẬP NHẬT TASK ---
            bool isStatusChanged = oldStatus != taskToUpdate.Status;
            bool isAssigneeChanged = oldAssigneeId != taskToUpdate.AssigneeId;
            bool shouldNotify = (isStatusChanged || isAssigneeChanged) && taskToUpdate.AssigneeId != null;

            if (shouldNotify && taskToUpdate.AssigneeId != userId) // Thông báo cho người được giao (trừ khi người đó là người sửa)
            {
                var assignee = await _userManager.FindByIdAsync(taskToUpdate.AssigneeId.ToString());

                if (assignee != null && !string.IsNullOrEmpty(assignee.FcmToken))
                {
                    string notificationBody = "Đã cập nhật chi tiết công việc.";
                    if (isStatusChanged)
                    {
                        notificationBody = $"Trạng thái: {Enum.GetName(typeof(TaskStatus), taskToUpdate.Status)?.Replace("_", " ")}";
                    }
                    else if (isAssigneeChanged && oldAssigneeId != null)
                    {
                        notificationBody = $"Người nhận đã được thay đổi.";
                    }
                    else if (isAssigneeChanged && oldAssigneeId == null)
                    {
                        notificationBody = $"Bạn vừa được gán công việc.";
                    }

                    await _fcmService.SendNotification(
                        assignee.FcmToken,
                        $"Cập nhật: {taskToUpdate.TaskName}",
                        notificationBody
                    );
                }
            }
            // ------------------------------------

            return new TaskDto
            {
                TaskId = taskToUpdate.TaskId,
                TaskName = taskToUpdate.TaskName,
                Description = taskToUpdate.Description,
                Status = taskToUpdate.Status,
                Priority = taskToUpdate.Priority,
                CreatedAt = taskToUpdate.CreatedAt,
                DueDate = taskToUpdate.DueDate,
                ProjectId = taskToUpdate.ProjectId ?? 0,
                ProjectName = taskToUpdate.Project?.ProjectName ?? (taskToUpdate.ProjectId == null ? "Việc cá nhân" : null),
                ReporterId = taskToUpdate.ReporterId,
                ReporterName = taskToUpdate.Reporter.FullName,
                AssigneeId = taskToUpdate.AssigneeId,
                AssigneeName = assigneeUser?.FullName,
                IsRecurring = taskToUpdate.IsRecurring,
                RecurrenceRule = taskToUpdate.RecurrenceRule
            };
        }

        // --- HÀM DeleteTaskAsync (Bạn có thể tự thêm nếu cần) ---
    }
}