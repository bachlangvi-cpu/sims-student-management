using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SIM.SimsDB.Entities;

namespace SIM.SimsDB
{
    public class SimsDbContext:DbContext

    {
        public SimsDbContext (DbContextOptions options) : base(options) { }
        public DbSet<User> Users { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<User>().ToTable("Users");
            modelBuilder.Entity<User>().HasKey("Id");
            modelBuilder.Entity<User>().HasIndex( u => u.Uername).IsUnique();
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<User>().Property(u => u.Role).HasDefaultValue("student");
            modelBuilder.Entity<User>().Property(u => u.Status).HasDefaultValue(0);

        }
    }
}
