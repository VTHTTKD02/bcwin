
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ToDoListApp.Api.Controllers
{
    [Route("api/[controller]")] 
    [ApiController]
    [Authorize(Roles = "Admin")] 
    public class AdminController : ControllerBase
    {
        
        [HttpGet("admin-only")] 
        public IActionResult AdminOnlyData()
        {
            
            return Ok(new { Message = "Chào mừng Admin! (Từ AdminController)" });
        }

    }
}
