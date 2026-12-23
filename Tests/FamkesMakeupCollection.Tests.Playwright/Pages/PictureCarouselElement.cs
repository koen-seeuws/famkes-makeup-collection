namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>Several pictures of an item, of which one is in view: at the top of its details, or enlarged.</summary>
/// <param name="parent">The dialog the pictures are in.</param>
public sealed class PictureCarouselElement(ILocator parent)
{
    public ILocator Root => parent.GetByRole(AriaRole.Group, new LocatorGetByRoleOptions { NameRegex = new("^Pictures of ") });

    public ILocator ImageInView => Root.Locator(".picture-slide[aria-hidden=false] img");

    /// <summary>Which picture is in view, e.g. "2 / 3".</summary>
    public ILocator Count => Root.Locator(".picture-count");

    public ILocator NextButton => Button("Next picture");
    public ILocator PreviousButton => Button("Previous picture");

    /// <summary>
    /// Waits until the carousel works: it is shown a moment before its script has started, and does nothing until then.
    /// </summary>
    public Task ExpectReadyAsync() => Expect(Root.Locator(".picture-track:not(.starting)")).ToHaveCountAsync(1);

    /// <summary>Scrolls to a picture, like swiping does.</summary>
    /// <param name="index">Which one, counted from 0.</param>
    public Task SwipeToAsync(int index) => Root.Locator(".picture-track")
        .EvaluateAsync("(track, index) => track.scrollTo({ left: track.clientWidth * index, behavior: 'instant' })", index);

    /// <summary>Clicks the picture in view, which enlarges it.</summary>
    public Task EnlargeAsync() => ImageInView.ClickAsync();

    private ILocator Button(string name) => Root.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = name, Exact = true });
}
