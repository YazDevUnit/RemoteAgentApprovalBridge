using Bridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bridge.Infrastructure.Data.Configurations;

public class AgentClientConfiguration : IEntityTypeConfiguration<AgentClient>
{
    public void Configure(EntityTypeBuilder<AgentClient> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Name).HasMaxLength(200).IsRequired();
        builder.Property(a => a.MachineName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.ApiKeyHash).HasMaxLength(512).IsRequired();
        builder.Property(a => a.ApiKeyPrefix).HasMaxLength(20).IsRequired();
        builder.HasIndex(a => a.ApiKeyHash).IsUnique();

        builder.HasMany(a => a.ApprovalRequests)
            .WithOne(r => r.AgentClient)
            .HasForeignKey(r => r.AgentClientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
