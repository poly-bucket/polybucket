using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using PolyBucket.Database.Persistence;

namespace PolyBucket.Database.Migrations;

public class PolyBucketDbContextFactory : IDesignTimeDbContextFactory<PolyBucketDbContext>
{
    public PolyBucketDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PolyBucketDbContext>()
            .UseNpgsql("Host=localhost;Database=polybucket;Username=polybucket;Password=polybucket")
            .Options;
        return new PolyBucketDbContext(options);
    }
}
