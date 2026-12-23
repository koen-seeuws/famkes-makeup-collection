using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Sharing;

public sealed class ShareCollectionTests(TestEnvironment environment) : SharingTest(environment)
{
    [Theory]
    [InlineData("Look")]
    [InlineData("Look and edit")]
    public async Task Share_WithSomebody_ListsThemWithWhatTheyCanDo(string role)
    {
        var other = await CreateUserAsync("Lotte");
        await SignInAsync();
        await App.OpenAsync("/sharing");
        await Expect(SharingPage.Members.Root.GetByText("Only you.")).ToBeVisibleAsync();

        await SharingPage.ShareAsync(other.Email, role);

        await App.ExpectMessageAsync($"Your collection is shared with {other.Email}.");
        await Expect(SharingPage.RoleOf(other.Name)).ToHaveValueAsync(role);
        await Expect(SharingPage.Members.Root.GetByText(other.Email)).ToBeVisibleAsync();
        await Expect(SharingPage.ShareForm.Field("Their email address")).ToHaveValueAsync("");
    }

    [Theory]
    [InlineData("Look")]
    [InlineData("Look and edit")]
    public async Task Share_WithSomebody_LetsThemOpenTheCollection(string role)
    {
        var other = await CreateUserAsync("Lotte");
        var owner = await SignInAsync();
        await owner.AddAsync(Items.Product("Velvet Lipstick"));
        await App.OpenAsync("/sharing");
        await SharingPage.ShareAsync(other.Email, role);
        await App.ExpectMessageAsync($"Your collection is shared with {other.Email}.");

        await SignInAsync(other);
        await App.OpenAsync("/sharing");
        await Expect(SharingPage.SharedCollection(owner.Name).GetByRole(AriaRole.Cell).Nth(1)).ToHaveTextAsync(role);
        await OpenCollectionOfAsync(owner, "/products");

        await Expect(App.ItemTitles).ToHaveTextAsync(["Velvet Lipstick"]);
    }

    [Theory]
    [InlineData("", "Enter their email address.")]
    [InlineData("lotte", "Enter a valid email address.")]
    public async Task Share_WithoutAValidEmailAddress_SaysWhatIsWrong(string email, string problem)
    {
        await SignInAsync();
        await App.OpenAsync("/sharing");

        await SharingPage.ShareAsync(email);

        await Expect(SharingPage.ShareForm.Root.GetByText(problem)).ToBeVisibleAsync();
        await Expect(SharingPage.Members.Root.GetByText("Only you.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Share_WithAnUnknownEmailAddress_KeepsItToCorrectIt()
    {
        await SignInAsync();
        await App.OpenAsync("/sharing");

        await SharingPage.ShareAsync("nobody@example.com");

        await App.ExpectMessageAsync("Nobody has an account with this email address. An administrator can invite them first.");
        await Expect(SharingPage.ShareForm.Field("Their email address")).ToHaveValueAsync("nobody@example.com");
        await Expect(SharingPage.Members.Root.GetByText("Only you.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Share_WithYourself_IsRefused()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/sharing");

        await SharingPage.ShareAsync(user.Email);

        await App.ExpectMessageAsync("This is your own collection.");
        await Expect(SharingPage.Members.Root.GetByText("Only you.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Share_WithSomebodyWhoAlreadyHasAccess_KeepsWhatTheyCanDo()
    {
        var other = await CreateUserAsync("Lotte");
        var owner = await SignInAsync();
        await owner.ShareWithAsync(other, CollectionRole.Viewer);
        await App.OpenAsync("/sharing");

        await SharingPage.ShareAsync(other.Email, "Look and edit");

        await App.ExpectMessageAsync("The collection is already shared with them.");
        // Loaded again, to see what was stored.
        await App.OpenAsync("/sharing");
        await Expect(SharingPage.RoleOf(other.Name)).ToHaveValueAsync("Look");
    }
}
