
using System.ComponentModel.DataAnnotations;

namespace ToDoListApp.Api.DTOs.Comment
{ 
    public class CreateCommentDto
    {
        [Required(ErrorMessage = "Nội dung bình luận không được để trống")]
        public string Content { get; set; }
    }
}
