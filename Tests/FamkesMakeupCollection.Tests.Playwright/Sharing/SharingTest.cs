using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;
using FamkesMakeupCollection.Tests.Playwright.Pages;

namespace FamkesMakeupCollection.Tests.Playwright.Sharing;

/// <summary>A test about a collection that Sofie shares with Emma.</summary>
public abstract class SharingTest(TestEnvironment environment) : PlaywrightTest(environment)
{
    protected SharingPage SharingPage => new(Page);

    protected SharedCollectionElement SharedCollection => new(Page);

    /// <summary>Signs in as Emma, who can open Sofie's collection.</summary>
    protected async Task<(TestUser Owner, TestUser Member)> SignInAsMemberAsync(CollectionRole role)
    {
        var owner = await CreateUserAsync("Sofie");
        var member = await SignInAsync();
        await owner.ShareWithAsync(member, role);
        return (owner, member);
    }

    /// <summary>Opens a page, e.g. "/products", of somebody else's collection.</summary>
    protected async Task OpenCollectionOfAsync(TestUser owner, string path) =>
        await App.OpenAsync($"{path}?collection={await owner.GetCollectionKeyAsync()}");

    /// <summary>Goes to the products of somebody who doesn't share them, and checks that they are not shown.</summary>
    protected async Task ExpectNoAccessToAsync(TestUser owner)
    {
        await Page.GotoAsync($"/products?collection={await owner.GetCollectionKeyAsync()}");
        await Expect(SharedCollection.NotSharedWarning).ToBeVisibleAsync();
        await Expect(App.ItemTitles).ToHaveCountAsync(0);
    }
}
