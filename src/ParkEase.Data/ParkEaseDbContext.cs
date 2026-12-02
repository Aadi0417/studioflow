using System;
using Microsoft.EntityFrameworkCore;
using ParkEase.Core.Entities;
using ParkEase.Core.Enums;

namespace ParkEase.Data;

public class ParkEaseDbContext : DbContext
{
    public ParkEaseDbContext(DbContextOptions<ParkEaseDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<StudioRoom> StudioRooms => Set<StudioRoom>();
    public DbSet<StudioClient> StudioClients => Set<StudioClient>();
    public DbSet<StudioSession> StudioSessions => Set<StudioSession>();
    public DbSet<StudioRate> StudioRates => Set<StudioRate>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId);
            entity.HasIndex(e => e.Username).IsUnique();
            entity.Property(e => e.Username).HasMaxLength(50).IsRequired();
            entity.Property(e => e.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(e => e.DisplayName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Role).HasConversion<string>().HasMaxLength(20);
        });

        // StudioRoom
        modelBuilder.Entity<StudioRoom>(entity =>
        {
            entity.HasKey(e => e.RoomId);
            entity.HasIndex(e => e.RoomCode).IsUnique();
            entity.Property(e => e.RoomCode).HasMaxLength(20).IsRequired();
            entity.Property(e => e.ZoneName).HasMaxLength(50).IsRequired();
            entity.Property(e => e.StudioType).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.OperationalStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.Notes).HasMaxLength(255);
        });

        // StudioClient
        modelBuilder.Entity<StudioClient>(entity =>
        {
            entity.HasKey(e => e.ClientId);
            entity.HasIndex(e => e.ClientName).IsUnique();
            entity.Property(e => e.ClientName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.StudioType).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.Notes).HasMaxLength(255);
        });

        // StudioSession
        modelBuilder.Entity<StudioSession>(entity =>
        {
            entity.HasKey(e => e.SessionId);
            entity.HasIndex(e => e.SessionStatus);
            entity.HasIndex(e => e.StartedAt);
            entity.HasIndex(e => e.EndedAt);
            entity.Property(e => e.SessionStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.CalculatedCharge).HasPrecision(10, 2);

            entity.HasOne(e => e.StudioClient)
                .WithMany()
                .HasForeignKey(e => e.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Room)
                .WithMany()
                .HasForeignKey(e => e.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ClosedByUser)
                .WithMany()
                .HasForeignKey(e => e.ClosedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // StudioRate
        modelBuilder.Entity<StudioRate>(entity =>
        {
            entity.HasKey(e => e.RateId);
            entity.Property(e => e.StudioType).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.FirstHourRate).HasPrecision(10, 2);
            entity.Property(e => e.AdditionalHourRate).HasPrecision(10, 2);
            entity.Property(e => e.DailyMaximum).HasPrecision(10, 2);
            entity.Property(e => e.PartialHourPolicy).HasConversion<string>().HasMaxLength(20);

            entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Payment
        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.PaymentId);
            entity.HasIndex(e => e.TransactionCode).IsUnique();
            entity.Property(e => e.TransactionCode).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Amount).HasPrecision(10, 2);
            entity.Property(e => e.PaymentMethod).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.PaymentStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(e => e.Notes).HasMaxLength(255);

            entity.HasOne(e => e.Session)
                .WithMany()
                .HasForeignKey(e => e.SessionId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.RecordedByUser)
                .WithMany()
                .HasForeignKey(e => e.RecordedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // AuditLog
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.AuditLogId);
            entity.HasIndex(e => e.OccurredAt);
            entity.Property(e => e.Action).HasMaxLength(50).IsRequired();
            entity.Property(e => e.EntityType).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Summary).HasMaxLength(500).IsRequired();

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
