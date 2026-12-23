using Microsoft.EntityFrameworkCore;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollectionSummary;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.EFC.Access;

namespace FamkesMakeupCollection.Infrastructure.EFC.QueryHandlers.GetMyCollectionSummary;

public record GetMyCollectionSummaryQueryHandler : IQueryHandler<GetMyCollectionSummaryQuery, GetMyCollectionSummaryQueryReply>
{
    /// <summary>How many days ahead a product is worth using up first.</summary>
    private const int UseSoonDays = 60;

    private readonly MakeupCollectionDbContext _dbContext;
    private readonly ReadableCollections _readableCollections;
    private readonly TimeProvider _time;

    public GetMyCollectionSummaryQueryHandler(MakeupCollectionDbContext dbContext, ReadableCollections readableCollections, TimeProvider time)
    {
        _dbContext = dbContext;
        _readableCollections = readableCollections;
        _time = time;
    }

    public async Task<GetMyCollectionSummaryQueryReply> HandleAsync(GetMyCollectionSummaryQuery query, CancellationToken ct = default)
    {
        var (owner, role) = await _readableCollections.GetAsync(query.CollectionKey, ct);

        // Only the few columns needed are loaded; the figures are computed in memory because SQLite
        // cannot aggregate decimals, and a personal collection is small enough for that.
        var products = await _dbContext.Products
            .Where(p => p.MakeupCollection.Owner.ToUpper() == owner.ToUpper())
            // In the order they were added, so a brand is always spelled as it was the first time.
            .OrderBy(p => p.Id)
            .Select(p => new
            {
                p.Key, p.Name, p.Brand, p.Shade, p.Category, p.Status, p.Quantity, p.UsageStatus, p.PurchasePrice,
                UseBy = ProductShelfLife.UseBy(p.OpenedOn, p.PeriodAfterOpeningMonths, p.ExpiresOn)
            })
            .ToListAsync(ct);

        var tools = await _dbContext.Tools
            .Where(t => t.MakeupCollection.Owner.ToUpper() == owner.ToUpper())
            .Select(t => new { t.Status, t.Quantity, t.PurchasePrice })
            .ToListAsync(ct);

        var ownedProducts = products.Where(p => p.Status == CollectionStatus.Owned).ToList();
        var ownedTools = tools.Where(t => t.Status == CollectionStatus.Owned).ToList();

        var brands = products
            .GroupBy(p => p.Brand, StringComparer.OrdinalIgnoreCase)
            .Select(group => new GetMyCollectionSummaryQueryReply.BrandReply
            {
                Brand = group.First().Brand,
                OwnedProducts = group.Where(p => p.Status == CollectionStatus.Owned).Sum(p => p.Quantity),
                WishlistProducts = group.Count(p => p.Status == CollectionStatus.Wishlist)
            })
            .OrderByDescending(b => b.OwnedProducts)
            .ThenBy(b => b.Brand, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var useSoonUntil = DateOnly.FromDateTime(_time.GetLocalNow().DateTime).AddDays(UseSoonDays);
        var useSoon = ownedProducts
            .Where(p => p.UsageStatus is not (UsageStatus.Finished or UsageStatus.Decluttered) && p.UseBy <= useSoonUntil)
            .OrderBy(p => p.UseBy)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(p => new GetMyCollectionSummaryQueryReply.UseSoonReply
            {
                Key = p.Key,
                Name = p.Name,
                Brand = p.Brand,
                Shade = p.Shade,
                Category = p.Category,
                UseBy = p.UseBy!.Value
            })
            .ToList();

        return new GetMyCollectionSummaryQueryReply
        {
            OwnedProducts = ownedProducts.Sum(p => p.Quantity),
            WishlistProducts = products.Count - ownedProducts.Count,
            OwnedTools = ownedTools.Sum(t => t.Quantity),
            WishlistTools = tools.Count - ownedTools.Count,
            TotalSpent = role.SeesPricesAndNotes()
                ? ownedProducts.Sum(p => p.PurchasePrice ?? 0) + ownedTools.Sum(t => t.PurchasePrice ?? 0)
                : null,
            Brands = brands,
            OwnedProductsByCategory = Enum.GetValues<ProductCategory>()
                .ToDictionary(c => c, c => ownedProducts.Where(p => p.Category == c).Sum(p => p.Quantity)),
            OwnedProductsByUsageStatus = Enum.GetValues<UsageStatus>()
                .ToDictionary(s => s, s => ownedProducts.Where(p => p.UsageStatus == s).Sum(p => p.Quantity)),
            UseSoon = useSoon
        };
    }
}
