using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic; // Cần thiết cho ICollection

namespace ToDoListApp.Api.Models
{
    public class User : IdentityUser<int>
    {
        public string FullName { get; set; }
        public int? DepartmentId { get; set; } // Dấu ? cho phép null (User có thể không thuộc phòng nào)

        [ForeignKey("DepartmentId")]
        public Department Department { get; set; }
        public string Status { get; set; } = "Active";

        // --- BỔ SUNG TRƯỜNG FCM TOKEN ---
        public string? FcmToken { get; set; } // Mã token thiết bị để gửi thông báo

        // --- BỔ SUNG CÁC RELATIONSHIP CŨ (Cần thiết) ---
        public ICollection<Task> TasksAssigned { get; set; } = new List<Task>();
        public ICollection<Task> TasksReported { get; set; } = new List<Task>();
        public ICollection<ProjectMember> ProjectMembers { get; set; } = new List<ProjectMember>();
    }
}