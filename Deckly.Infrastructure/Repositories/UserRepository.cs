using Deckly.Infrastructure.Data;
using Deckly.Infrastructure.Interfaces;
using Deckly.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace Deckly.Infrastructure.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly DecklyDbContext _context;

        public UserRepository(DecklyDbContext context)
        {
            _context = context;
        }

        public async Task<User?> GetByUsernameAsync(string username)
            => await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
        
        public async Task<User?> GetByIdAsync(int id)
            => await _context.Users.FirstOrDefaultAsync(u => u.Id == id);

        public async Task<User> CreateAsync(User user)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return user;
        }

        public async Task<User?> UpdateUsernameAsync(int id, string newUsername)
        {
            var user = await _context.Users.FindAsync(id);
            if (user is null) return null;

            user.Username = newUsername;
            await _context.SaveChangesAsync();
            return user;
        }

        public async Task<User?> UpdatePasswordAsync(int id, string newPasswordHash)
        {
            var user = await _context.Users.FindAsync(id);
            if (user is null) return null;

            user.PasswordHash = newPasswordHash;
            await _context.SaveChangesAsync();
            return user;
        }
    }
}