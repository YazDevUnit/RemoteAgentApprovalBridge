using Bridge.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Bridge.Infrastructure.Data;

public class BridgeDbContext : DbContext
{
    public BridgeDbContext(DbContextOptions<BridgeDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<AgentClient> AgentClients => Set<AgentClient>();
    public DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();
    public DbSet<MobileDevice> MobileDevices => Set<MobileDevice>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BridgeDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
