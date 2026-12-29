using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Tools;

public sealed class DuplicateToolTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    [Fact]
    public async Task Duplicate_KeepsEverything()
    {
        var user = await SignInAsync();
        await user.AddAsync(Items.Tool("Lash Curler", ToolType.LashCurler) with
        {
            Brand = "Bloomly",
            Model = "F40",
            Colour = "Rose gold",
            Quantity = 2,
            Condition = ItemCondition.Worn,
            PurchaseDate = new DateOnly(2024, 3, 9),
            RetailPrice = 24.5m,
            PurchasePrice = 19.75m,
            PurchaseOrigin = PurchaseOrigin.Gift,
            Notes = "The hinge squeaks.",
            ThumbnailUrl = "https://pictures.example.com/curler.jpg"
        });
        var original = await user.GetToolAsync("Lash Curler");
        await App.OpenAsync("/tools");

        var form = await App.OpenDuplicateFormAsync("Lash Curler", "tool");
        await Expect(form.Field("Name")).ToHaveValueAsync("Lash Curler");
        await form.FillAsync("Name", "Travel Lash Curler");
        await form.SaveAsync();

        await App.ExpectMessageAsync("'Travel Lash Curler' added.");
        await Expect(App.ItemTitles).ToHaveCountAsync(2);
        (await user.GetToolAsync("Travel Lash Curler")).Should()
            .BeEquivalentTo(original, options => options.Excluding(t => t.Key).Excluding(t => t.Name)
                // Its own, once items know when they were added.
                .Excluding(member => member.Path == "AddedAt"));
        (await user.GetToolAsync("Lash Curler")).Should().BeEquivalentTo(original);
    }
}
