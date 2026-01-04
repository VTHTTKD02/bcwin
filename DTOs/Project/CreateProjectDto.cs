
using System.ComponentModel.DataAnnotations;

namespace ToDoListApp.Api.DTOs.Project
{
   
    public class CreateProjectDto
    {
        [Required(ErrorMessage = "Tên dự án là bắt buộc")]
        [StringLength(100)]
        public string ProjectName { get; set; }

        public string Description { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        public DateTime? EndDate { get; set; }

       
        public int? DepartmentId { get; set; }
    }
}