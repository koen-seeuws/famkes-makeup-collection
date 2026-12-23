using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Wishlist;

/// <summary>Puts items on a user's wishlist, to start a test with.</summary>
internal static class Wishes
{
    public static Task WishForAsync(this TestUser user, CollectionItemType kind, string name) => kind switch
    {
        CollectionItemType.Product => user.AddAsync(Items.Product(name) with { Status = CollectionStatus.Wishlist }),
        CollectionItemType.Tool => user.AddAsync(Items.Tool(name) with { Status = CollectionStatus.Wishlist }),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
}
