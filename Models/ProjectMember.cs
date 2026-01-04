// File: Models/ProjectMember.cs
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ToDoListApp.Api.Models
{
    public class ProjectMember
    {
        [Key]
        public int Id { get; set; }

        public int ProjectId { get; set; }
        [ForeignKey("ProjectId")]
        public Project Project { get; set; }

        public int UserId { get; set; }
        [ForeignKey("UserId")]
        public User User { get; set; }

        // === THÊM CỘT NÀY ===
        public string Role { get; set; } = "Member"; // Mặc định là Member
        public DateTime JoinedAt { get; set; } = DateTime.Now;
    }
}