using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockPortfolio.Api.Models;

namespace StockPortfolio.Api.Data
{
    public class AppDBContext : IdentityDbContext<AppUser>
    {
        public AppDBContext(DbContextOptions dbContextOptions) : base (dbContextOptions)
        {
            
        }

        public DbSet<Stock> Stocks { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<Portfolio> Portfolios { get; set; }
        public DbSet<IdempotencyRecord> IdempotencyRecords { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<IdempotencyRecord>(entity =>
            {
                entity.HasKey(r => new { r.UserName, r.Key });
                entity.Property(r => r.UserName).HasMaxLength(256);
                // Binary collation: keys that differ only by letter case stay different.
                entity.Property(r => r.Key).HasMaxLength(100).UseCollation("Latin1_General_BIN2");
                entity.Property(r => r.RequestHash).HasMaxLength(64);
            });
            builder.Entity<Portfolio>()
                .HasKey(p => new { p.AppUserId, p.StockId });
            builder.Entity<Portfolio>()
                .HasOne(p => p.AppUser)
                .WithMany(u => u.Portfolios)
                .HasForeignKey(p => p.AppUserId);
            builder.Entity<Portfolio>()
                .HasOne(p => p.Stock)
                .WithMany(s => s.Portfolios)
                .HasForeignKey(p => p.StockId);

            List<IdentityRole> roles = new List<IdentityRole>
            {
                new IdentityRole {Id = "1", Name = "Admin", NormalizedName = "ADMIN" , ConcurrencyStamp = "1" },
                new IdentityRole {Id = "2", Name = "User", NormalizedName = "USER" , ConcurrencyStamp = "2" }
            };
            builder.Entity<IdentityRole>().HasData(roles);
        }
    }
}
