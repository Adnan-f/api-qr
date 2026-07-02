using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QrScanner.Domain.Entities;

namespace QrScanner.Infrastructure.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.HasIndex(u => u.Username).IsUnique();
        builder.Property(u => u.Username).HasMaxLength(100).IsRequired();
        builder.Property(u => u.PasswordHash).IsRequired();
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(u => u.CreatedAt).IsRequired();
    }
}

public class QrRecordConfiguration : IEntityTypeConfiguration<QrRecord>
{
    public void Configure(EntityTypeBuilder<QrRecord> builder)
    {
        builder.HasKey(q => q.Id);
        builder.Property(q => q.OwnerUsername).HasMaxLength(100).IsRequired();
        builder.Property(q => q.UsernameHash).HasMaxLength(128).IsRequired();
        builder.Property(q => q.DeviceInfo).HasMaxLength(500);
        builder.HasIndex(q => q.OwnerUsername);
        builder.HasIndex(q => q.OwnerUserId);

        builder.HasOne(q => q.OwnerUser)
            .WithMany(u => u.QrRecords)
            .HasForeignKey(q => q.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class ScanHistoryConfiguration : IEntityTypeConfiguration<ScanHistory>
{
    public void Configure(EntityTypeBuilder<ScanHistory> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(s => s.DeviceInfo).HasMaxLength(500);
        builder.Property(s => s.ScanDate).IsRequired();

        builder.HasOne(s => s.QrRecord)
            .WithMany(q => q.ScanHistories)
            .HasForeignKey(s => s.QrRecordId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(s => s.ScannedByUser)
            .WithMany(u => u.ScanHistories)
            .HasForeignKey(s => s.ScannedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Token).HasMaxLength(256).IsRequired();
        builder.HasIndex(t => t.Token).IsUnique();

        builder.HasOne(t => t.User)
            .WithMany(u => u.RefreshTokens)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
