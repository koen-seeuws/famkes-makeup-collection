namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page where a user shares their own collection, and finds the ones that are shared with them.</summary>
public sealed class SharingPage(IPage page)
{
    /// <summary>The form to share the user's own collection with somebody.</summary>
    public FormElement ShareForm => new(page.Locator("#share"));

    /// <summary>Everybody the user shares their collection with.</summary>
    public FormElement Members => new(page.Locator("#members"));

    /// <summary>The collections that are shared with the user.</summary>
    public FormElement SharedWithMe => new(page.Locator("#shared-with-me"));

    /// <summary>Shares the user's own collection.</summary>
    /// <param name="email">Who to share it with.</param>
    /// <param name="role">What they can do: "Look" or "Look and edit".</param>
    public async Task ShareAsync(string email, string role = "Look")
    {
        if (role != "Look")
            await ShareForm.ChooseAsync("They can", role);
        await ShareForm.Field("Their email address").FillAsync(email);
        await ShareForm.Button("Share").ClickAsync();
    }

    /// <summary>The dropdown list with what somebody can do.</summary>
    public ILocator RoleOf(string memberName) => Members.Field(RoleLabel(memberName));

    /// <summary>Changes what somebody can do to "Look" or "Look and edit".</summary>
    public Task ChangeRoleAsync(string memberName, string role) => Members.ChooseAsync(RoleLabel(memberName), role);

    public ILocator StopSharingButton(string memberName) => Members.Button($"Stop sharing with {memberName}");

    /// <summary>The row of somebody's collection, with what the user can do with it.</summary>
    public ILocator SharedCollection(string ownerName) => SharedWithMe.Root.GetByRole(AriaRole.Row).Filter(new LocatorFilterOptions
    {
        Has = page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = ownerName, Exact = true })
    });

    /// <summary>Goes to the dashboard of somebody's collection.</summary>
    public Task OpenCollectionAsync(string ownerName) => SharedCollection(ownerName).GetByRole(AriaRole.Link).ClickAsync();

    public ILocator LeaveButton(string ownerName) => SharedWithMe.Button($"Leave the collection of {ownerName}");

    private static string RoleLabel(string memberName) => $"What {memberName} can do";
}
