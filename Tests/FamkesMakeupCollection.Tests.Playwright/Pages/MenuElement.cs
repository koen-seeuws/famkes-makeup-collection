namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The menu with the pages of the app, and the bar above it.</summary>
public sealed class MenuElement(IPage page)
{
    private readonly AppPage _app = new(page);

    public ILocator Root => _app.Menu;

    public ILocator Links => Root.GetByRole(AriaRole.Link);

    /// <summary>The link of the page that is open.</summary>
    public ILocator ActiveLinks => Root.Locator("a.active");

    /// <summary>The name of who is signed in.</summary>
    public ILocator UserName => page.Locator(".app-user");

    public ILocator SignOutButton => _app.Button("Sign out");

    public ILocator Link(string name) => Root.GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = name, Exact = true });

    /// <summary>Shows the menu, or hides it.</summary>
    public Task ToggleAsync() => _app.Button("Toggle navigation").ClickAsync();
}
