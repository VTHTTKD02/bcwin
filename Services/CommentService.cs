
using Microsoft.AspNetCore.Identity; 
using Microsoft.EntityFrameworkCore; 
using System;
using System.Collections.Generic; 
using System.Linq; 
using System.Threading.Tasks; 
using ToDoListApp.Api.Data;
using ToDoListApp.Api.DTOs.Comment;
using ToDoListApp.Api.Models; 
using ToDoListApp.Api.Services.Interfaces;

namespace ToDoListApp.Api.Services
{
    public class CommentService : ICommentService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public CommentService(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        
        public async Task<IEnumerable<CommentDto>> GetCommentsByTaskIdAsync(int taskId)
        {
            var comments = await _context.Comments
                .Where(c => c.TaskId == taskId) 
                .Include(c => c.User) 
                .OrderByDescending(c => c.CreatedAt) 
                .Select(c => new CommentDto 
                {
                    CommentId = c.CommentId,
                    Content = c.Content,
                    CreatedAt = c.CreatedAt,
                    TaskId = c.TaskId,
                    UserId = c.UserId,
                    UserFullName = c.User.FullName,
                    UserName = c.User.UserName
                })
                .ToListAsync();

            return comments;
        }

        
        public async Task<CommentDto> CreateCommentAsync(int taskId, CreateCommentDto createDto, int userId)
        {
            var taskExists = await _context.Tasks.AnyAsync(t => t.TaskId == taskId);
            if (!taskExists)
            {
                throw new KeyNotFoundException($"Không tìm thấy công việc với ID: {taskId}");
            }

            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null)
            {
                throw new KeyNotFoundException($"Không tìm thấy người dùng với ID: {userId}"); 
            }

            var newComment = new Comment
            {
                Content = createDto.Content,
                TaskId = taskId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow 
            };

            
            _context.Comments.Add(newComment);
            await _context.SaveChangesAsync();

            
            return new CommentDto
            {
                CommentId = newComment.CommentId,
                Content = newComment.Content,
                CreatedAt = newComment.CreatedAt,
                TaskId = newComment.TaskId,
                UserId = newComment.UserId,
                UserFullName = user.FullName, 
                UserName = user.UserName
            };
        }
        public async Task<CommentDto> UpdateCommentAsync(int commentId, string content, int userId)
        {
            
            var commentToUpdate = await _context.Comments
                                        .Include(c => c.User) 
                                        .FirstOrDefaultAsync(c => c.CommentId == commentId);

            if (commentToUpdate == null)
            {
                throw new KeyNotFoundException($"Không tìm thấy bình luận với ID: {commentId}");
            }

            if (commentToUpdate.UserId != userId)
            {
                throw new UnauthorizedAccessException("Bạn không có quyền sửa bình luận này.");
            }

            commentToUpdate.Content = content;

            await _context.SaveChangesAsync();

            return new CommentDto
            {
                CommentId = commentToUpdate.CommentId,
                Content = commentToUpdate.Content,
                CreatedAt = commentToUpdate.CreatedAt,
                TaskId = commentToUpdate.TaskId,
                UserId = commentToUpdate.UserId,
                UserFullName = commentToUpdate.User.FullName,
                UserName = commentToUpdate.User.UserName
            };
        }

        public async Task<bool> DeleteCommentAsync(int commentId, int userId)
        {
            var commentToDelete = await _context.Comments
                                        .FirstOrDefaultAsync(c => c.CommentId == commentId);

            if (commentToDelete == null)
            {
                return false;
            }

            if (commentToDelete.UserId != userId)
            {
                throw new UnauthorizedAccessException("Bạn không có quyền xóa bình luận này.");
            }

            
            _context.Comments.Remove(commentToDelete);
            int affectedRows = await _context.SaveChangesAsync();

            return affectedRows > 0;
        }
    }
}
