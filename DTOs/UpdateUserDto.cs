using System.ComponentModel.DataAnnotations;

namespace ToDoListApp.Api.DTOs
{
    public class UpdateUserDto
    {
        [Required(ErrorMessage = "Họ tên không được để trống")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Vai trò không được để trống")]
        public string Role { get; set; } // Ví dụ: "Admin", "Manager", "Member"

        public int? DepartmentId { get; set; } // Có thể null nếu không thuộc phòng nào

        public string Status { get; set; } // Quan trọng: Để Admin có thể chuyển từ "Inactive" sang "Active"
    }
}