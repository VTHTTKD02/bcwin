using System.ComponentModel.DataAnnotations;

namespace ToDoListApp.Api.Models.DTOs
{
    public class CreateUserDto
    {
        [Required]
        public string FullName { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        public string UserName { get; set; }

        [Required]
        [MinLength(6)]
        public string Password { get; set; }

        public string PhoneNumber { get; set; }

        [Required]
        public string Role { get; set; } // Ví dụ: "Manager" hoặc "Member"
        public int? DepartmentId { get; set; }
    }
}