using Microsoft.EntityFrameworkCore;
using smartliving.Models;
namespace smartliving.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<User> Users { get;
set; }

        // Removing this as it's no longer in User.cs
        // public DbSet<FamilyMember> FamilyMember { get; set; } 
    }
}