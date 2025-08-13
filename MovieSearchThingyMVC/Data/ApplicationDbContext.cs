using Microsoft.EntityFrameworkCore;
using MovieSearchThingyMVC.Models;

namespace MovieSearchThingyMVC.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<User> Users { get; set; }
        // Add other DbSets as needed

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Simple hash for demonstration; use a secure hash in production!
            var adminPasswordHash = Convert.ToBase64String(
                System.Text.Encoding.UTF8.GetBytes("admin")
            );

            modelBuilder.Entity<User>().HasData(new User
            {
                Id = 1,
                Username = "admin",
                PasswordHash = adminPasswordHash
            });
        }
    }
}
