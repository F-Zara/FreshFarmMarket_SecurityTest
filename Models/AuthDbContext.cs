using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace FreshFarmMarket.Models
{
    public class AuthDbContext : DbContext
    {
        public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options)
        {
        }

        public DbSet<ApplicationUser> Users { get; set; }

        public DbSet<AuditLog> AuditLogs { get; set; }

        public DbSet<PasswordHistory> PasswordHistories { get; set; }
    }
}