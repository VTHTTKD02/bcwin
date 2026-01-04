namespace ToDoListApp.Api.DTOs.Stats
{
    // Thống kê tổng quan (Số lượng)
    public class GeneralStatsDto
    {
        public int TotalUsers { get; set; }
        public int TotalDepartments { get; set; }
        public int TotalProjects { get; set; }
        public int TotalTasks { get; set; }
    }

    // Thống kê Trạng thái công việc (để vẽ biểu đồ tròn)
    public class TaskStatusStatsDto
    {
        public int ToDo { get; set; }       // Status 0
        public int InProgress { get; set; } // Status 1
        public int Done { get; set; }       // Status 2
    }
}
