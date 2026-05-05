using Bridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bridge.Infrastructure.Data.Configurations;

public class MobileDeviceConfiguration : IEntityTypeConfiguration<MobileDevice>
{
    public void Configure(EntityTypeBuilder<MobileDevice> builder)
    {
        builder.HasKey(d => d.Id);
        builder.Property(d => d.DeviceName).HasMaxLength(200).IsRequired();
        builder.Property(d => d.PushToken).HasMaxLength(500);
        builder.Property(d => d.Platform).HasConversion<string>().HasMaxLength(50);
    }
}
