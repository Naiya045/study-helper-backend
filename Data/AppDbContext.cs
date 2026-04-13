using Microsoft.EntityFrameworkCore;
using StudyHelper.API.Models;
namespace StudyHelper.API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<Models.User> Users { get; set; }
        public DbSet<Models.Material> Materials { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<Models.Question> Questions { get; set; }

    }
}
