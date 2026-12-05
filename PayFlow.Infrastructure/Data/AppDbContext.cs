
using Microsoft.EntityFrameworkCore;
using PayFlow.Domain.Entities;

namespace PayFlow.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Payment> Payments => Set<Payment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(p => p.Id);

            entity.Property(p => p.Amount)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(p => p.Currency)
                .HasMaxLength(3)
                .IsRequired();

            entity.Property(p => p.Method)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(p => p.Reference)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(p => p.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(p => p.GatewayPaymentId)
                .HasMaxLength(150);

            entity.Property(p => p.IdempotencyKey)
                .HasMaxLength(100);

            entity.Property(p => p.RequestHash)
                .HasMaxLength(64);

            entity.HasIndex(p => p.IdempotencyKey)
                .IsUnique();
        });
    }
}
