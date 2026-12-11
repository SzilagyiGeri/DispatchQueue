using DispatchQueue.Models;
using Microsoft.EntityFrameworkCore;

namespace DispatchQueue.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Job> Jobs => Set<Job>();
        public DbSet<Dispatcher> Dispatchers => Set<Dispatcher>();

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Job>()
                .HasOne(job => job.Owner)
                .WithMany()
                .HasForeignKey(job => job.OwnerId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Dispatcher>().HasData(
                new Dispatcher { Id = "D1", Name = "Alex" },
                new Dispatcher { Id = "D2", Name = "Sam" });

            modelBuilder.Entity<Job>().HasData(
                new Job { Id = "J101", Title = "Replace loading bay scanner", OwnerId = null },
                new Job { Id = "J102", Title = "Inspect damaged pallet", OwnerId = null },
                new Job { Id = "J103", Title = "Verify outbound shipment", OwnerId = null },
                new Job { Id = "J104", Title = "Check dock door sensor", OwnerId = "D1" });
        }
    }
}
