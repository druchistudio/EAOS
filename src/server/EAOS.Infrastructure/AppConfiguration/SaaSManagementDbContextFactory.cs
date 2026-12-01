using Microsoft.EntityFrameworkCore.Design;

namespace EAOS.Infrastructure.AppConfiguration;

public sealed class SaaSManagementDbContextFactory : IDesignTimeDbContextFactory<SaaSManagementDbContext>
{
    public SaaSManagementDbContext CreateDbContext(string[] args)
        => new(SaaSManagementDbContext.CreateOptions(SaaSManagementConnection.Resolve()));
}
