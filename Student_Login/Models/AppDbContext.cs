using Microsoft.EntityFrameworkCore;
using Student_Login.Models;  // Your models namespace

namespace Student_Login.Data  // or Models if you prefer
{
    public class AppDbContext : DbContext
    {
        // Constructor accepting DbContextOptions, required by EF Core
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // DbSet for your Student model (table)
        public DbSet<Student> Students { get; set; }
    }
}
