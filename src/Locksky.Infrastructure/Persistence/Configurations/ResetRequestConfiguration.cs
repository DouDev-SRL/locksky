using Locksky.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Locksky.Infrastructure.Persistence.Configurations;

public class ResetRequestConfiguration : IEntityTypeConfiguration<ResetRequest>
{
    public void Configure(EntityTypeBuilder<ResetRequest> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TargetEmail)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(r => r.Status)
            .HasConversion<string>();

        builder.HasOne(r => r.RequestedByUser)
            .WithMany()
            .HasForeignKey(r => r.RequestedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(r => r.Otp)
            .WithOne(o => o.ResetRequest)
            .HasForeignKey<OtpCode>(o => o.ResetRequestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
