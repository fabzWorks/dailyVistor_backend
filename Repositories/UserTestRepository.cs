using fyp2.Data;
using fyp2.Models;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Repositories
{
    public class UserTestRepository
    {
        private readonly AppDbContext _context;

        public UserTestRepository(AppDbContext context)
        {
            _context = context;
        }

        // Email aur password se user dhoondo. Na mile to null wapas aata hai.
        public async Task<UserEntity?> Login(string email, string password)
        {
            var user = await _context.Users
                .Where(u => u.UserEmail == email && u.UserPassword == password)
                .FirstOrDefaultAsync();

            return user;
        }

        // Id se ek user dhoondo.
        public async Task<UserEntity?> GetById(int id)
        {
            var user = await _context.Users
                .Where(u => u.UserId == id)
                .FirstOrDefaultAsync();

            return user;
        }

        // Role (RESIDENT ya PROVIDER) ke saare users, naam ke hisaab se.
        public async Task<List<UserEntity>> GetByRole(string role)
        {
            var users = await _context.Users
                .Where(u => u.Role == role)
                .OrderBy(u => u.UserName)
                .ToListAsync();

            return users;
        }
    }
}