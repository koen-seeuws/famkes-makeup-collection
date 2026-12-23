namespace FamkesMakeupCollection.Presentation.Contracts.Collection;

/// <summary>Figures about the whole collection, for the dashboard.</summary>
public record GetMyCollectionSummaryResponse
{
    /// <summary>How many products are owned (counting each one of a quantity), and how many entries are wished for.</summary>
    public required int OwnedProducts { get; init; }
    public required int WishlistProducts { get; init; }

    /// <summary>How many tools are owned (counting each one of a quantity), and how many entries are wished for.</summary>
    public required int OwnedTools { get; init; }
    public required int WishlistTools { get; init; }

    /// <summary>The sum of the purchase prices of everything owned. Empty when the user may not see prices.</summary>
    public required decimal? TotalSpent { get; init; }

    /// <summary>One entry per brand that has products, most owned products first.</summary>
    public required IReadOnlyList<BrandResponse> Brands { get; init; }

    /// <summary>How many owned products there are per category.</summary>
    public required IReadOnlyDictionary<ProductCategory, int> OwnedProductsByCategory { get; init; }

    /// <summary>How many owned products there are per usage status; products whose usage status is not tracked are left out.</summary>
    public required IReadOnlyDictionary<UsageStatus, int> OwnedProductsByUsageStatus { get; init; }

    /// <summary>
    /// The owned products to use up first, soonest first: those past their best, or almost. Finished and decluttered ones
    /// are left out.
    /// </summary>
    public required IReadOnlyList<UseSoonResponse> UseSoon { get; init; }

    /// <summary>The products of one brand.</summary>
    public record BrandResponse
    {
        public required string Brand { get; init; }
        public required int OwnedProducts { get; init; }
        public required int WishlistProducts { get; init; }
    }

    /// <summary>A product that is past its best, or almost.</summary>
    public record UseSoonResponse
    {
        public required Guid Key { get; init; }
        public required string Name { get; init; }
        public required string Brand { get; init; }
        public string? Shade { get; init; }
        public required ProductCategory Category { get; init; }
        public required DateOnly UseBy { get; init; }
    }
}
