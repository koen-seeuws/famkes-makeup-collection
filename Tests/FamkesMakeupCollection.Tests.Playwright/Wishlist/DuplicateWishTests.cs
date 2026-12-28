using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Wishlist;

public sealed class DuplicateWishTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Theory]
    [InlineData(CollectionItemType.Product, "product")]
    [InlineData(CollectionItemType.Tool, "tool")]
    public async Task Duplicate_AddsAnotherWish(CollectionItemType type, string kind)
    {
        var user = await SignInAsync();
        await user.WishForAsync(type, "Holy grail");
        await App.OpenAsync("/wishlist");

        var form = await App.OpenDuplicateFormAsync("Holy grail", kind);
        await form.FillAsync("Name", "Holy grail 2");
        await form.SaveAsync();

        await App.ExpectMessageAsync("'Holy grail 2' added.");
        await Expect(App.ItemTitles).ToHaveTextAsync(["Holy grail", "Holy grail 2"]);
    }
}
