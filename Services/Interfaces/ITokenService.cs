using ToDoListApp.Api.Models;

namespace ToDoListApp.Api.Services.Interfaces
{
    public interface ITokenService
    {
        Task<string> CreateTokenAsync(User user);
    }
}