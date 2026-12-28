using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Fakes;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Accounts;

/// <summary>Every word in the name of an item starts with a capital letter, for somebody who chose that in their profile.</summary>
public sealed class CapitaliseNamesTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    private ProfilePage ProfilePage => new(Page);

    [Fact]
    public async Task SwitchedOnInTheProfile_AppliesToTheFormsRightAwayAndAfterReloading()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/profile");
        await Expect(ProfilePage.CapitaliseNames).Not.ToBeCheckedAsync();

        await ProfilePage.CapitaliseNames.ClickAsync();
        await App.ExpectMessageAsync("Your preferences are saved.");
        await Page.GoWithinAppAsync("/products");
        await App.Button("Add product").ClickAsync();
        var form = App.Dialog("Add product");
        await form.FillAsync("Name", "velvet kiss  of rose");
        await form.FillAsync("Brand", "eigen merk");
        await form.ChooseAsync("Category", "Lips");
        await form.SaveAsync();

        await App.ExpectMessageAsync("'Velvet Kiss  Of Rose' added.");
        (await user.GetProductAsync("Velvet Kiss  Of Rose")).Should().NotBeNull();
        await App.OpenAsync("/profile");
        await Expect(ProfilePage.CapitaliseNames).ToBeCheckedAsync();
    }

    [Fact]
    public async Task Switching_WhenItCantBeSaved_SaysSoAndGoesBack()
    {
        await SignInAsync();
        await App.OpenAsync("/profile");
        await Page.RouteAsync("**/api/account/preferences", route => route.AbortAsync());

        await ProfilePage.CapitaliseNames.ClickAsync();

        await Expect(Page.Locator(".mud-snackbar")).ToBeVisibleAsync();
        await Expect(ProfilePage.CapitaliseNames).Not.ToBeCheckedAsync();
    }

    [Fact]
    public async Task SwitchedOnOnAnotherDevice_AppliesToTheFormsOnceTheProfileShowsIt()
    {
        var user = await SignInAsync();
        await App.OpenAsync("/products");
        await user.CapitaliseNamesAsync();

        await Page.GoWithinAppAsync("/profile");
        await Expect(ProfilePage.CapitaliseNames).ToBeCheckedAsync();
        await Page.GoWithinAppAsync("/products");
        await App.Button("Add product").ClickAsync();
        var name = App.Dialog("Add product").Field("Name");
        await name.PressSequentiallyAsync("velvet kiss of rose");

        await Expect(name).ToHaveValueAsync("Velvet Kiss Of Rose");
    }

    [Theory]
    [InlineData("/products", "Add product")]
    [InlineData("/tools", "Add tool")]
    public async Task Typing_ShowsTheCapitalsRightAway(string page, string button)
    {
        var name = await OpenNameFieldAsync(page, button);

        await name.PressSequentiallyAsync("velvet kiss  of rose");

        await Expect(name).ToHaveValueAsync("Velvet Kiss  Of Rose");
        await Expect(name).ToHaveAttributeAsync("autocapitalize", "words");
    }

    /// <summary>The cursor would jump to the end when the text changes while typing there.</summary>
    [Theory]
    [InlineData("/products", "Add product")]
    [InlineData("/tools", "Add tool")]
    public async Task Typing_InTheMiddle_ShowsTheCapitalsWhenLeavingTheField(string page, string button)
    {
        var name = await OpenNameFieldAsync(page, button);
        await name.PressSequentiallyAsync("red box");

        for (var i = 0; i < "box".Length; i++)
            await name.PressAsync("ArrowLeft");
        await name.PressSequentiallyAsync("and blue ");
        await Expect(name).ToHaveValueAsync("Red and blue Box");

        await name.PressAsync("Tab");
        await Expect(name).ToHaveValueAsync("Red And Blue Box");
    }

    /// <summary>Like pasting from the menu of a phone does.</summary>
    [Theory]
    [InlineData("/products", "Add product")]
    [InlineData("/tools", "Add tool")]
    public async Task Inserting_InTheMiddle_WithoutAKey_KeepsTheCursorThere(string page, string button)
    {
        var name = await OpenNameFieldAsync(page, button);
        await name.FillAsync("Red Box");
        await name.EvaluateAsync("field => field.setSelectionRange(4, 4)");

        await Page.Keyboard.InsertTextAsync("and blue ");
        await Expect(name).ToHaveValueAsync("Red and blue Box");
        await Page.Keyboard.TypeAsync("big ");
        await Expect(name).ToHaveValueAsync("Red and blue big Box");

        await name.PressAsync("Tab");
        await Expect(name).ToHaveValueAsync("Red And Blue Big Box");
    }

    [Fact]
    public async Task Typing_InTheMiddle_AndSavingWithEnter_SavesTheCapitals()
    {
        var user = await SignInAsync();
        await user.CapitaliseNamesAsync();
        await user.AddAsync(Items.Product("Red Box"));
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("Red Box");
        var name = form.Field("Name");

        await name.ClickAsync();
        for (var i = 0; i < "Box".Length; i++)
            await name.PressAsync("ArrowLeft");
        await name.PressSequentiallyAsync("and blue ");
        await name.PressAsync("Enter");

        await Expect(form.Root).ToBeHiddenAsync();
        (await user.GetProductAsync("Red And Blue Box")).Should().NotBeNull();
    }

    /// <summary>
    /// The keyboard of Android replaces the word it works on again and again, instead of adding letters. Not every keyboard
    /// tells which key was pressed for it.
    /// </summary>
    [Fact]
    public async Task Typing_OnAKeyboardThatWorksOnAWholeWord_RepeatsNoLetters()
    {
        var name = await OpenNameFieldAsync("/products", "Add product");
        var keyboard = await Context.NewCDPSessionAsync(Page);

        foreach (var text in new[] { "r", "re", "red" })
        {
            await keyboard.SendAsync("Input.imeSetComposition", new Dictionary<string, object>
            {
                ["text"] = text, ["selectionStart"] = text.Length, ["selectionEnd"] = text.Length
            });
        }

        await Expect(name).ToHaveValueAsync("red");
        await name.BlurAsync();
        await Expect(name).ToHaveValueAsync("Red");
    }

    [Fact]
    public async Task LookingUpAProduct_CapitalisesTheName()
    {
        var user = await SignInAsync();
        await user.CapitaliseNamesAsync();
        var form = await App.OpenAddFormAsync("/products", "Add product");

        await form.LookUpAsync(FakeCatalog.BlushBarcode);
        await form.ExpectFilledInFromAsync("Touch of Rose Blush");
        await Expect(form.Field("Name")).ToHaveValueAsync("Touch Of Rose Blush");
        await form.SaveAsync();

        (await user.GetProductAsync("Touch Of Rose Blush")).Should().NotBeNull();
    }

    [Theory]
    [InlineData("Touch of Rose Blush")]
    [InlineData("touch of rose blush")]
    public async Task LookingUpAProduct_WhenOnlyTheCapitalsDiffer_ShowsWhatIsSaved(string name)
    {
        var user = await SignInAsync();
        await user.CapitaliseNamesAsync();
        await user.AddAsync(Items.Product(name));
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync(name);

        await form.LookUpAsync(FakeCatalog.BlushBarcode);
        await form.ExpectFilledInFromAsync("Touch of Rose Blush");
        await Expect(form.Field("Name")).ToHaveValueAsync("Touch Of Rose Blush");
        await form.SaveAsync();

        (await user.GetProductAsync("Touch Of Rose Blush")).Should().NotBeNull();
    }

    [Fact]
    public async Task Edit_SomethingElse_KeepsTheNameAsItIs()
    {
        var user = await SignInAsync();
        await user.CapitaliseNamesAsync();
        await user.AddAsync(Items.Product("garden of roses"));
        await App.OpenAsync("/products");
        var form = await App.OpenEditFormAsync("garden of roses");

        await form.Field("Name").ClickAsync();
        await form.FillAsync("Notes", "from a friend");
        await Expect(form.Field("Name")).ToHaveValueAsync("garden of roses");
        await form.SaveAsync();

        (await user.GetProductAsync("garden of roses")).Notes.Should().Be("from a friend");
    }

    /// <summary>It is a choice of who fills in the form, not of whose collection it is.</summary>
    [Fact]
    public async Task AddToTheCollectionOfSomebodyElse_FollowsYourOwnChoice()
    {
        var owner = await CreateUserAsync("Julie");
        await owner.CapitaliseNamesAsync();
        var member = await SignInAsync();
        await owner.ShareWithAsync(member, CollectionRole.Editor);
        var path = $"/products?collection={await owner.GetCollectionKeyAsync()}";

        var name = (await App.OpenAddFormAsync(path, "Add product")).Field("Name");
        await name.PressSequentiallyAsync("velvet kiss  of rose");
        await name.BlurAsync();
        await Expect(name).ToHaveValueAsync("velvet kiss  of rose");
        (await name.GetAttributeAsync("autocapitalize")).Should().BeNull();

        await member.CapitaliseNamesAsync();
        name = (await App.OpenAddFormAsync(path, "Add product")).Field("Name");
        await name.PressSequentiallyAsync("velvet kiss  of rose");
        await Expect(name).ToHaveValueAsync("Velvet Kiss  Of Rose");
    }

    /// <summary>Opens a form as somebody who wants capitals.</summary>
    private async Task<ILocator> OpenNameFieldAsync(string page, string button)
    {
        var user = await SignInAsync();
        await user.CapitaliseNamesAsync();
        var name = (await App.OpenAddFormAsync(page, button)).Field("Name");
        await name.ClickAsync();
        return name;
    }
}
