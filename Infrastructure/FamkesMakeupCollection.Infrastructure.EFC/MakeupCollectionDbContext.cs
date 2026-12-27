using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Infrastructure.EFC.DataModel;

namespace FamkesMakeupCollection.Infrastructure.EFC;

public class MakeupCollectionDbContext : DbContext
{
    public MakeupCollectionDbContext(DbContextOptions<MakeupCollectionDbContext> options) : base(options)
    {
    }

    public DbSet<MakeupCollection> MakeupCollections => Set<MakeupCollection>();
    public DbSet<CollectionMember> CollectionMembers => Set<CollectionMember>();
    public DbSet<ColourFamily> ColourFamilies => Set<ColourFamily>();
    public DbSet<Label> Labels => Set<Label>();
    public DbSet<Finish> Finishes => Set<Finish>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Tool> Tools => Set<Tool>();
    public DbSet<ProductPicture> ProductPictures => Set<ProductPicture>();
    public DbSet<ToolPicture> ToolPictures => Set<ToolPicture>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MakeupCollectionDbContext).Assembly);
    }
}
