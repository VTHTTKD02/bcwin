
using System.ComponentModel.DataAnnotations;

namespace ToDoListApp.Api.DTOs.ProjectMember
{
    public class AddMemberDto
    {
        public int? UserId { get; set; }

        [EmailAddress]
        public string Email { get; set; } 
    }
}