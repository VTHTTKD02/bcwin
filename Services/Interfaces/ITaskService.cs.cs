// File: Services/Interfaces/ITaskService.cs
using ToDoListApp.Api.DTOs.Task;

namespace ToDoListApp.Api.Services.Interfaces
{
    public interface ITaskService
    {
        // Lấy tất cả công việc của 1 dự án
        Task<IEnumerable<TaskDto>> GetTasksByProjectIdAsync(int projectId);

        // Tạo công việc mới
        Task<TaskDto> CreateTaskAsync(CreateTaskDto createDto, int reporterId);

        Task<TaskDto> GetTaskByIdAsync(int taskId);

        // --- SỬA DÒNG NÀY ---
        // Thêm tham số userId để phục vụ việc phân quyền
        Task<TaskDto> UpdateTaskAsync(int taskId, UpdateTaskDto updateDto, int userId);
    }
}