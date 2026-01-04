
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities; 
using System.Security.Claims;
using System.Text;                   
using System.Text.Encodings.Web;    
using ToDoListApp.Api.DTOs.Auth;
using ToDoListApp.Api.Models;
using ToDoListApp.Api.Services.Interfaces;


namespace ToDoListApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    
    public class AuthController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly ITokenService _tokenService;
        private readonly IEmailSender _emailSender; 

        
        public AuthController(
            UserManager<User> userManager,
            ITokenService tokenService,
            IEmailSender emailSender) 
        {
            _userManager = userManager;
            _tokenService = tokenService;
            _emailSender = emailSender; 
        }
        

        
        [HttpPost("register")]
        [AllowAnonymous] 
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            
            var existingUserByEmail = await _userManager.FindByEmailAsync(model.Email);
            if (existingUserByEmail != null) { return BadRequest(new { Message = "Email đã được sử dụng." }); }
            var existingUserByUsername = await _userManager.FindByNameAsync(model.Username);
            if (existingUserByUsername != null) { return BadRequest(new { Message = "Tên tài khoản đã tồn tại." }); }

            var user = new User
            {
                FullName = model.FullName,
                Email = model.Email,
                UserName = model.Username,
                PhoneNumber = model.PhoneNumber
            };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded) { return BadRequest(result.Errors); }
            return Ok(new { Message = "Đăng ký thành công!" });
        }


        // [POST] api/auth/login
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            // 1. Tìm user
            var user = await _userManager.FindByNameAsync(model.Username);

            // 2. Kiểm tra password
            if (user == null || !await _userManager.CheckPasswordAsync(user, model.Password))
            {
                return Unauthorized(new { Message = "Tên tài khoản hoặc mật khẩu không đúng." });
            }

            // 3. Tạo Token
            var token = await _tokenService.CreateTokenAsync(user);

            // --- ĐOẠN CODE CẦN THÊM VÀO ĐÂY ---
            // 4. Lấy danh sách quyền (Role) của user
            var roles = await _userManager.GetRolesAsync(user);
            string userRole = roles.FirstOrDefault() ?? "User"; // Lấy quyền đầu tiên, nếu không có thì mặc định là User
                                                                // ----------------------------------

            // 5. Trả về kết quả (Kèm theo Role)
            return Ok(new
            {
                Message = "Đăng nhập thành công!",
                Token = token,

                // Thêm dòng này để WinForms đọc được
                Role = userRole,

                Username = user.UserName,
                Email = user.Email,
                FullName = user.FullName
            });
        }


        [HttpPost("change-password")]
        [Authorize] 
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto model)
        {
            if (!ModelState.IsValid) { return BadRequest(ModelState); }
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) { return Unauthorized(); }
            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded) { return BadRequest(result.Errors); }
            return Ok(new { Message = "Đổi mật khẩu thành công!" });
        }

        
        [HttpPost("forgot-password")]
        [AllowAnonymous] 
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
               
                return Ok(new { Message = "Nếu email của bạn tồn tại, một email đặt lại mật khẩu đã được gửi." });
            }

            
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

            
            var resetLink = $"https://your-frontend-domain/reset-password?email={UrlEncoder.Default.Encode(user.Email)}&token={encodedToken}";

          
            try
            {
                await _emailSender.SendEmailAsync(
                    user.Email,
                    "Yêu cầu đặt lại mật khẩu",
                    $"Nhấn vào link sau để đặt lại mật khẩu: <a href='{resetLink}'>Đặt lại mật khẩu</a>. Link có hiệu lực trong thời gian ngắn."
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR sending password reset email to {user.Email}: {ex.Message}");
                
                return Ok(new { Message = "Yêu cầu đã được xử lý. Vui lòng kiểm tra email (kể cả thư mục spam)." });
            }

            return Ok(new { Message = "Nếu email của bạn tồn tại, một email đặt lại mật khẩu đã được gửi." });
        }
        

        
        [HttpPost("reset-password")]
        [AllowAnonymous] 
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto model)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                return BadRequest(new { Message = "Yêu cầu đặt lại mật khẩu không hợp lệ." });
            }

            
            string decodedToken;
            try
            {
                byte[] tokenBytes = WebEncoders.Base64UrlDecode(model.Token);
                decodedToken = Encoding.UTF8.GetString(tokenBytes);
            }
            catch (FormatException)
            {
                return BadRequest(new { Message = "Mã đặt lại mật khẩu không hợp lệ." });
            }

            
            var result = await _userManager.ResetPasswordAsync(user, decodedToken, model.NewPassword);

            if (!result.Succeeded)
            {
              
                List<string> errors = new List<string>();
                foreach (var error in result.Errors)
                {
                    if (error.Code == "InvalidToken") { errors.Add("Yêu cầu đặt lại mật khẩu không hợp lệ hoặc đã hết hạn."); }
                    else { errors.Add(error.Description); }
                }
                return BadRequest(new { Errors = errors });
            }

            return Ok(new { Message = "Đặt lại mật khẩu thành công!" });
        }
        
    }
}