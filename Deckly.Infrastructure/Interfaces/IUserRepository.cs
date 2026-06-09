using Deckly.Infrastructure.Models;

namespace Deckly.Infrastructure.Interfaces
{
    public interface IUserRepository
    {
        Task<User?> GetByUsernameAsync(string username);
        Task<User?> GetByIdAsync(int id);
        Task<User> CreateAsync(User user);
        Task<User?> UpdateUsernameAsync(int id, string newUsername);
        Task<User?> UpdatePasswordAsync(int id, string newPasswordHash);
    }
}