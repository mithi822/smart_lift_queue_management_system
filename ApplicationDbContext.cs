using Microsoft.EntityFrameworkCore;
using SmartLiftQueueSystem.Models;

namespace SmartLiftQueueSystem.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Lift> Lifts { get; set; }
        public DbSet<Student> Students { get; set; }
        public DbSet<Queue> Queues { get; set; }
        public DbSet<Guard> Guards { get; set; }
        public DbSet<Admin> Admins { get; set; }
        public DbSet<GuardCode> GuardCodes { get; set; }
    }
}