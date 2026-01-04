using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using ToDoListApp.Api.DTOs.Comment; 
using ToDoListApp.Api.Services.Interfaces;

namespace ToDoListApp.Api.Controllers
{
    [Route("api/tasks/{taskId:int}/[controller]")] 
    [ApiController]
    [Authorize] 
    public class CommentsController : ControllerBase
    {
        private readonly ICommentService _commentService;

        public CommentsController(ICommentService commentService)
        {
            _commentService = commentService;
        }

        
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CommentDto>>> GetComments(int taskId)
        {
            try
            {
                var comments = await _commentService.GetCommentsByTaskIdAsync(taskId);
                return Ok(comments);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting comments for task {taskId}: {ex.Message}");
                return StatusCode(500, "Đã xảy ra lỗi khi tải bình luận.");
            }
        }

       
        [HttpPost]
        public async Task<ActionResult<CommentDto>> CreateComment(int taskId, [FromBody] CreateCommentDto createDto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdString, out var userId)) return Unauthorized("Không thể xác định người dùng.");

            try
            {
                var newComment = await _commentService.CreateCommentAsync(taskId, createDto, userId);
                return Ok(newComment); 
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating comment for task {taskId}: {ex.Message}");
                return StatusCode(500, "Đã xảy ra lỗi khi tạo bình luận.");
            }
        }

        
        [HttpPut("{id:int}")]
        public async Task<ActionResult<CommentDto>> UpdateComment(int taskId, int id, [FromBody] UpdateCommentDto updateDto) 
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdString, out var userId)) return Unauthorized("Không thể xác định người dùng.");

            try
            {
                
                var updatedComment = await _commentService.UpdateCommentAsync(id, updateDto.Content, userId);
                return Ok(updatedComment); 
            }
            catch (KeyNotFoundException ex)
            {
                
                return NotFound(new { Message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                
                return Forbid(); 
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating comment {id} for task {taskId}: {ex.Message}");
                return StatusCode(500, "Lỗi khi cập nhật bình luận.");
            }
        }
        

        
       
        [HttpDelete("{id:int}")] 
        public async Task<IActionResult> DeleteComment(int taskId, int id)
        {
            
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdString, out var userId)) return Unauthorized("Không thể xác định người dùng.");

            try
            {
                
                bool success = await _commentService.DeleteCommentAsync(id, userId);
                if (success)
                {
                    return NoContent(); 
                }
                else
                {
                    
                    return NotFound(new { Message = "Không tìm thấy bình luận để xóa." });
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                
                return Forbid(); 
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting comment {id} for task {taskId}: {ex.Message}");
                return StatusCode(500, "Lỗi khi xóa bình luận.");
            }
        }
        
    }
}