using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Sharing;

public sealed class ManageSharingTests(TestEnvironment environment) : SharingTest(environment)
{
    [Theory]
    [InlineData(CollectionRole.Viewer, "Look and edit", "can change your collection now.", "You can change it")]
    [InlineData(CollectionRole.Editor, "Look", "can only look at your collection now.", "You can look, but not change anything.")]
    public async Task ChangeRole_ChangesWhatTheyCanDo(CollectionRole before, string newRole, string message, string banner)
    {
        var (owner, member) = await SignInAsMemberAsync(before);
        await SignInAsync(owner);
        await App.OpenAsync("/sharing");

        await SharingPage.ChangeRoleAsync(member.Name, newRole);
        await App.ExpectMessageAsync($"{member.Name} {message}");

        await SignInAsync(member);
        await OpenCollectionOfAsync(owner, "/products");
        await Expect(SharedCollection.Banner).ToContainTextAsync(banner);
    }

    [Fact]
    public async Task StopSharing_Confirmed_TakesAwayTheirAccess()
    {
        var (owner, member) = await SignInAsMemberAsync(CollectionRole.Editor);
        await SignInAsync(owner);
        await App.OpenAsync("/sharing");

        await SharingPage.StopSharingButton(member.Name).ClickAsync();
        await App.Dialog("Stop sharing").ConfirmAsync("Stop sharing");

        await App.ExpectMessageAsync($"Your collection is no longer shared with {member.Name}.");
        await Expect(SharingPage.Members.Root.GetByText("Only you.")).ToBeVisibleAsync();

        await SignInAsync(member);
        await ExpectNoAccessToAsync(owner);
    }

    [Fact]
    public async Task StopSharing_Cancelled_KeepsSharing()
    {
        var (owner, member) = await SignInAsMemberAsync(CollectionRole.Viewer);
        await SignInAsync(owner);
        await App.OpenAsync("/sharing");

        await SharingPage.StopSharingButton(member.Name).ClickAsync();
        await App.Dialog("Stop sharing").ConfirmAsync("Cancel");

        // Loaded again, to see what was stored.
        await App.OpenAsync("/sharing");
        await Expect(SharingPage.RoleOf(member.Name)).ToHaveValueAsync("Look");
    }

    [Fact]
    public async Task Leave_Confirmed_GivesUpTheAccess()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Viewer);
        await App.OpenAsync("/sharing");
        await Expect(SharedCollection.Picker).ToBeVisibleAsync();

        await SharingPage.LeaveButton(owner.Name).ClickAsync();
        await App.Dialog("Leave collection").ConfirmAsync("Leave");

        await App.ExpectMessageAsync($"You left the collection of {owner.Name}.");
        await Expect(SharingPage.SharedWithMe.Root.GetByText("Nobody shares their collection with you yet.")).ToBeVisibleAsync();
        await Expect(SharedCollection.Picker).ToBeHiddenAsync();

        await SignInAsync(owner);
        await App.OpenAsync("/sharing");
        await Expect(SharingPage.Members.Root.GetByText("Only you.")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Leave_Cancelled_KeepsTheAccess()
    {
        var (owner, _) = await SignInAsMemberAsync(CollectionRole.Viewer);
        await App.OpenAsync("/sharing");

        await SharingPage.LeaveButton(owner.Name).ClickAsync();
        await App.Dialog("Leave collection").ConfirmAsync("Cancel");

        // Loaded again, to see what was stored.
        await App.OpenAsync("/sharing");
        await Expect(SharingPage.SharedCollection(owner.Name)).ToBeVisibleAsync();
    }
}
