
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ToDoListApp.Api.DTOs.ProjectMember;
using ToDoListApp.Api.Services.Interfaces;

namespace ToDoListApp.Api.Controllers
{
    [Route("api/projects/{projectId:int}/members")] 
    [ApiController]
    [Authorize]
    public class ProjectMembersController : ControllerBase
    {
        private readonly IProjectMemberService _memberService;

        public ProjectMembersController(IProjectMemberService memberService)
        {
            _memberService = memberService;
        }

        
        [HttpGet]
        public async Task<ActionResult<IEnumerable<MemberDto>>> GetMembers(int projectId)
        {
           
            var members = await _memberService.GetProjectMembersAsync(projectId);
            return Ok(members);
        }

        
        [HttpPost]
        public async Task<ActionResult<MemberDto>> AddMember(int projectId, [FromBody] AddMemberDto addMemberDto)
        {
            
            try
            {
                var newMember = await _memberService.AddMemberToProjectAsync(projectId, addMemberDto);
                
                return Ok(newMember); 
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { Message = ex.Message });
            }
            catch (InvalidOperationException ex) 
            {
                return BadRequest(new { Message = ex.Message });
            }
            catch (Exception ex) 
            {
                
                return StatusCode(500, "Đã xảy ra lỗi khi thêm thành viên.");
            }
        }
        [HttpDelete("{userId:int}")]
        public async Task<IActionResult> RemoveMember(int projectId, int userId)
        {
          

            try
            {
                bool success = await _memberService.RemoveMemberFromProjectAsync(projectId, userId);
                if (success)
                {
                    
                    return NoContent();
                }
                else
                {
                    return NotFound(new { Message = "Thành viên không tồn tại trong dự án." });
                }
            }
            
            catch (Exception ex) 
            {
                
                return StatusCode(500, "Đã xảy ra lỗi khi xóa thành viên.");
            }
        }
    }
}