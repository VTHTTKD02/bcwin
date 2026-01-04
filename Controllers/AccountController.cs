using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ToDoListApp.Api.DTOs.Auth;
using ToDoListApp.Api.DTOs.Account;
using ToDoListApp.Api.Models;
using System.Security.Claims;

namespace ToDoListApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Ai đăng nhập rồi cũng dùng được
    public class AccountController : ControllerBase
    {
        private readonly UserManager<User> _userManager;

        public AccountController(UserManager<User> userManager)
        {
            _userManager = userManager;
        }

        // 1. GET: api/account/profile (Lấy thông tin cá nhân)
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            // Lấy ID người đang đăng nhập
            var userId = _userManager.GetUserId(User);
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null) return NotFound("Không tìm thấy người dùng.");

            // Trả về thông tin (ẩn mật khẩu)
            return Ok(new
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                UserName = user.UserName,
                PhoneNumber = user.PhoneNumber
            });
        }

        // 2. PUT: api/account/profile (Cập nhật thông tin)
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = _userManager.GetUserId(User);
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null) return NotFound();

            // Cập nhật dữ liệu
            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                return Ok(new { message = "Cập nhật thông tin thành công!" });
            }

            return BadRequest(result.Errors);
        }

        // 3. POST: api/account/change-password (Đổi mật khẩu)
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = _userManager.GetUserId(User);
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null) return NotFound();

            // Hàm ChangePasswordAsync của Identity sẽ tự kiểm tra pass cũ có đúng không
            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);

            if (result.Succeeded)
            {
                return Ok(new { message = "Đổi mật khẩu thành công!" });
            }

            // Trả về lỗi (ví dụ: Sai mật khẩu cũ, Mật khẩu mới không đủ mạnh...)
            return BadRequest(result.Errors);
        }

        [Authorize]
        [HttpPost("fcm-token")]
        public async Task<IActionResult> UpdateFcmToken([FromBody] string token)
        {
            // 1. Lấy ID người dùng hiện tại
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userIdStr == null) return Unauthorized();

            // 2. Tìm User trong DB
            var user = await _userManager.FindByIdAsync(userIdStr);
            if (user != null)
            {
                user.FcmToken = token; // 3. Lưu token vào cột FcmToken trong DB
                await _userManager.UpdateAsync(user);
                return Ok(new { message = "Cập nhật FcmToken thành công" });
            }
            return NotFound();
        }
    }
}

