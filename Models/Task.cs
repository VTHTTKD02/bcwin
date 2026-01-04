
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ToDoListApp.Api.Models
{
    public class Task
    {
        [Key]
        public int TaskId { get; set; }

        [Required]
        [StringLength(200)]
        public string TaskName { get; set; }

        public string? Description { get; set; }

        public int Status { get; set; } = 0;

        public int Priority { get; set; } = 1;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? DueDate { get; set; }

        public int? ProjectId { get; set; }
        [ForeignKey("ProjectId")]
        public virtual Project? Project { get; set; }

        public int? AssigneeId { get; set; }
        [ForeignKey("AssigneeId")]
        public virtual User? Assignee { get; set; }

        [Required]
        public int ReporterId { get; set; } 
        [ForeignKey("ReporterId")]
        public virtual User Reporter { get; set; }

        public bool IsRecurring { get; set; } = false; 
        public string? RecurrenceRule { get; set; } 
    }
}