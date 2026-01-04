// File: DTOs/Project/ProjectDto.cs
namespace ToDoListApp.Api.DTOs.Project
{
    public class ProjectDto
    {
        public int ProjectId { get; set; }
        public string ProjectName { get; set; }
        public string Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int? DepartmentId { get; set; }

        // === THÊM 2 DÒNG NÀY ===
        public string DepartmentName { get; set; } // Thêm tên phòng ban
        public string CurrentUserRole { get; set; } // Role của user (Leader/Member)
    }
}