
using System.ComponentModel.DataAnnotations;

namespace ToDoListApp.Api.DTOs.Department
{
    
    public class CreateDepartmentDto
    {
        [Required(ErrorMessage = "Tên phòng ban là bắt buộc")]
        [StringLength(100)]
        public string DepartmentName { get; set; }

        public string Description { get; set; }
    }
}