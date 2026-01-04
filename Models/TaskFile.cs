using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ToDoListApp.Api.Models
{
    public class TaskFile
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string FileName { get; set; } // Tên gốc của file (vd: tailieu.pdf)

        [Required]
        public string FilePath { get; set; } // Đường dẫn lưu trên server (vd: /uploads/abc-123.pdf)

        public DateTime UploadedAt { get; set; } = DateTime.Now;

        public int TaskId { get; set; }
        [ForeignKey("TaskId")]
        public virtual Task Task { get; set; }

        public int UploadedById { get; set; } // Ai là người up
        [ForeignKey("UploadedById")]
        public virtual User UploadedBy { get; set; }
    }
}