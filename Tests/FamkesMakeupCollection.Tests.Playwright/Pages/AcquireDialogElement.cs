using System.Globalization;

namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The dialog "Got it!", which moves an item from the wishlist to the collection.</summary>
public sealed class AcquireDialogElement(AppPage app) : FormElement(app.Dialog("Got it!").Root)
{
    /// <summary>Picks a date in the middle of the month before the one the calendar opens with.</summary>
    public async Task PickDateInPreviousMonthAsync(DateOnly date)
    {
        await OpenCalendarAsync("Purchase date");

        var calendar = app.Dialog("Purchase date");
        await calendar.Root.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Previous month" }).ClickAsync();
        await Expect(calendar.Button(date.ToString("MMMM yyyy", CultureInfo.InvariantCulture))).ToBeVisibleAsync();
        await calendar.Button(date.Day.ToString(CultureInfo.InvariantCulture)).ClickAsync();
    }

    /// <summary>Confirms, and waits until the dialog closed.</summary>
    public async Task AddToCollectionAsync()
    {
        await Button("Add to collection").ClickAsync();
        await Expect(Root).ToBeHiddenAsync();
    }
}
