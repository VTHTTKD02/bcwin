using System.ComponentModel.DataAnnotations;

namespace ToDoListApp.Api.DTOs.Account
{
    public class UpdateProfileDto
    {
        [Required]
        public string FullName { get; set; }

        public string PhoneNumber { get; set; }
    }
}
