using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using YVideo.Models;

namespace YVideo.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Genre> Genres => Set<Genre>();
        public DbSet<Title> Titles => Set<Title>();
        public DbSet<Purchase> Purchases => Set<Purchase>();
        public DbSet<Reservation> Reservations => Set<Reservation>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Genre>()
                .HasIndex(g => g.Name)
                .IsUnique();

            builder.Entity<Title>()
                .HasOne(t => t.Genre)
                .WithMany()
                .HasForeignKey(t => t.GenreId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Purchase>()
                .HasOne(p => p.Title)
                .WithMany()
                .HasForeignKey(p => p.TitleId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Purchase>()
                .HasIndex(p => new { p.UserId, p.TitleId })
                .IsUnique(); // 1 purchase per title per user

            builder.Entity<Reservation>()
                .HasIndex(r => new { r.UserId, r.TitleId })
                .IsUnique();

        }
    }
}
