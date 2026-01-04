using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ToDoListApp.Api.Data;
using ToDoListApp.Api.DTOs.ProjectMember;
using ToDoListApp.Api.Models;
using ToDoListApp.Api.Services.Interfaces;

namespace ToDoListApp.Api.Services
{
    public class ProjectMemberService : IProjectMemberService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public ProjectMemberService(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IEnumerable<MemberDto>> GetProjectMembersAsync(int projectId)
        {
            var memberIds = await _context.ProjectMembers
                .Where(pm => pm.ProjectId == projectId)
                .Select(pm => pm.UserId)
                .ToListAsync();

            if (!memberIds.Any())
            {
                return Enumerable.Empty<MemberDto>();
            }

            // --- SỬA TẠI ĐÂY ---
            var members = await _userManager.Users
                .Where(u => memberIds.Contains(u.Id))
                .Select(u => new MemberDto
                {
                    Id = u.Id, // <--- Đã đổi từ UserId thành Id
                    FullName = u.FullName,
                    UserName = u.UserName,
                    Email = u.Email
                })
                .ToListAsync();

            return members;
        }

        public async Task<MemberDto> AddMemberToProjectAsync(int projectId, AddMemberDto addMemberDto)
        {
            User userToAdd = null;
            if (!string.IsNullOrEmpty(addMemberDto.Email))
            {
                userToAdd = await _userManager.FindByEmailAsync(addMemberDto.Email);
            }
            else if (addMemberDto.UserId.HasValue)
            {
                userToAdd = await _userManager.FindByIdAsync(addMemberDto.UserId.Value.ToString());
            }

            if (userToAdd == null)
            {
                throw new KeyNotFoundException("Không tìm thấy người dùng.");
            }

            var projectExists = await _context.Projects.AnyAsync(p => p.ProjectId == projectId);
            if (!projectExists)
            {
                throw new KeyNotFoundException("Không tìm thấy dự án.");
            }

            var isAlreadyMember = await _context.ProjectMembers
                .AnyAsync(pm => pm.ProjectId == projectId && pm.UserId == userToAdd.Id);

            if (isAlreadyMember)
            {
                // Nếu đã tồn tại, trả về thông tin user đó luôn (thay vì rỗng)
                return new MemberDto
                {
                    Id = userToAdd.Id, // <--- Đã đổi thành Id
                    FullName = userToAdd.FullName,
                    UserName = userToAdd.UserName,
                    Email = userToAdd.Email
                };
            }

            var newMember = new ProjectMember
            {
                ProjectId = projectId,
                UserId = userToAdd.Id
            };
            _context.ProjectMembers.Add(newMember);
            await _context.SaveChangesAsync();

            // --- SỬA TẠI ĐÂY ---
            return new MemberDto
            {
                Id = userToAdd.Id, // <--- Đã đổi từ UserId thành Id
                FullName = userToAdd.FullName,
                UserName = userToAdd.UserName,
                Email = userToAdd.Email
            };
        }

        public async Task<bool> RemoveMemberFromProjectAsync(int projectId, int userId)
        {
            var memberToRemove = await _context.ProjectMembers
                .FirstOrDefaultAsync(pm => pm.ProjectId == projectId && pm.UserId == userId);

            if (memberToRemove == null)
            {
                return false;
            }

            _context.ProjectMembers.Remove(memberToRemove);

            int affectedRows = await _context.SaveChangesAsync();

            return affectedRows > 0;
        }
    }
}