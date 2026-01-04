using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using ToDoListApp.Api.Data;
using ToDoListApp.Api.Models;

namespace ToDoListApp.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TaskFilesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env; // Để lấy đường dẫn thư mục server

        public TaskFilesController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // 1. Upload file cho Task
        [HttpPost("{taskId}")]
        public async Task<IActionResult> UploadFile(int taskId, IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("Vui lòng chọn file.");

            // Kiểm tra task có tồn tại không
            var task = await _context.Tasks.FindAsync(taskId);
            if (task == null) return NotFound("Không tìm thấy công việc.");

            // Tạo thư mục uploads nếu chưa có
            var uploadPath = Path.Combine(_env.WebRootPath, "uploads");
            if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

            // Tạo tên file duy nhất để tránh trùng (dùng GUID)
            var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
            var filePath = Path.Combine(uploadPath, uniqueFileName);

            // Lưu file vào ổ cứng server
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Lưu thông tin vào Database
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var taskFile = new TaskFile
            {
                FileName = file.FileName,
                FilePath = "/uploads/" + uniqueFileName, // Đường dẫn tương đối để truy cập web
                TaskId = taskId,
                UploadedById = userId,
                UploadedAt = DateTime.Now
            };

            _context.TaskFiles.Add(taskFile);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Upload thành công", filePath = taskFile.FilePath });
        }

        // 2. Lấy danh sách file của Task
        [HttpGet("{taskId}")]
        public async Task<IActionResult> GetFilesByTask(int taskId)
        {
            var files = await _context.TaskFiles
                .Where(f => f.TaskId == taskId)
                .Select(f => new
                {
                    f.Id,
                    f.FileName,
                    f.FilePath, // Frontend dùng cái này ghép với BaseURL để tải
                    f.UploadedAt,
                    UploadedBy = f.UploadedBy.FullName
                })
                .ToListAsync();

            return Ok(files);
        }

        // 3. Xóa file
        [HttpDelete("{fileId}")]
        public async Task<IActionResult> DeleteFile(int fileId)
        {
            var file = await _context.TaskFiles.FindAsync(fileId);
            if (file == null) return NotFound("File không tồn tại.");

            // Xóa file vật lý trên server
            var physicalPath = Path.Combine(_env.WebRootPath, file.FilePath.TrimStart('/'));
            if (System.IO.File.Exists(physicalPath))
            {
                System.IO.File.Delete(physicalPath);
            }

            // Xóa trong DB
            _context.TaskFiles.Remove(file);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Đã xóa file." });
        }
    }
}