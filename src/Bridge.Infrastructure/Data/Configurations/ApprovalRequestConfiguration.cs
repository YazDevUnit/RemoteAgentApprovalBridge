using Bridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bridge.Infrastructure.Data.Configurations;

public class ApprovalRequestConfiguration : IEntityTypeConfiguration<ApprovalRequest>
{
    public void Configure(EntityTypeBuilder<ApprovalRequest> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.CorrelationId).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Title).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Message).HasMaxLength(5000).IsRequired();
        builder.Property(r => r.ContextJson).HasMaxLength(10000);
        builder.Property(r => r.OptionsJson).HasMaxLength(2000);
        builder.Property(r => r.RecommendedOption).HasMaxLength(200);
        builder.Property(r => r.DefaultOption).HasMaxLength(200);
        builder.Property(r => r.AnswerJson).HasMaxLength(5000);
        builder.Property(r => r.AnswerText).HasMaxLength(5000);
        builder.Property(r => r.ErrorMessage).HasMaxLength(1000);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(50);
        builder.Property(r => r.RequestType).HasConversion<string>().HasMaxLength(50);
        builder.Property(r => r.RiskLevel).HasConversion<string>().HasMaxLength(50);

        builder.HasIndex(r => r.CorrelationId);
        builder.HasIndex(r => r.Status);
        builder.HasIndex(r => r.ExpiresAt);
        builder.HasIndex(r => new { r.AgentClientId, r.Status });

        builder.Ignore(r => r.IsTerminal);
        builder.Ignore(r => r.CanBeAnswered);
    }
}
