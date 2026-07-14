using Microsoft.EntityFrameworkCore;
using SystemWMS.Models;

namespace SystemWMS.Data
{
    // Dziedziczymy po DbContext z Entity Framework
    public class WmsDbContext : DbContext
    {
        public WmsDbContext(DbContextOptions<WmsDbContext> options) : base(options)
        {
        }

        // Każdy DbSet to jedna tabela w bazie danych
        public DbSet<Czesc> Czesci { get; set; }
        public DbSet<Magazyn> Magazyny { get; set; }
        public DbSet<Maszyna> Maszyny { get; set; }
        public DbSet<RuchMagazynowy> RuchyMagazynowe { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Magazyn>()
                .HasIndex(m => m.Nazwa)
                .IsUnique();

            modelBuilder.Entity<Czesc>()
                .HasOne(c => c.Magazyn)
                .WithMany(m => m.Czesci)
                .HasForeignKey(c => c.MagazynId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}