using fyp2.Models;
using Microsoft.EntityFrameworkCore;

namespace fyp2.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
        public DbSet<UserEntity> Users => Set<UserEntity>();
    }
}