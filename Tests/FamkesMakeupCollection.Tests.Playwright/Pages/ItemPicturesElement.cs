namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>
/// The section with all pictures in the details or the form of an item. They are called "the Web picture", "own picture 1",
/// "own picture 2"...
/// </summary>
public sealed class ItemPicturesElement(DialogElement dialog)
{
    private readonly AppPage _app = new(dialog.Root.Page);

    /// <summary>All pictures, in order.</summary>
    public ILocator All => dialog.Root.Locator(".item-picture");

    /// <summary>The hidden file input behind the button "Add pictures".</summary>
    public ILocator FileInput => dialog.Field("Choose pictures");

    /// <summary>The hidden file input that opens the camera on a phone.</summary>
    public ILocator CameraInput => dialog.Field("Take a picture");

    public ILocator AddFromUrlButton => dialog.Button("Add from URL");

    public ILocator AddPicturesButton => dialog.Button("Add pictures");

    /// <summary>The dialog that asks for the URL of a picture.</summary>
    public DialogElement UrlDialog => _app.Dialog("Add a picture from a URL");

    public ILocator Image(string name) => Picture(name).Locator("img");

    public ILocator EnlargeButton(string name) => Picture(name).Locator(".item-picture-open");

    /// <summary>The star that makes a picture the thumbnail; pressed when it is.</summary>
    public ILocator ThumbnailButton(string name) => dialog.Button($"Use {name} as thumbnail");

    public ILocator DeleteButton(string name) => dialog.Button($"Delete {name}");

    /// <summary>Chooses files, like the button "Add pictures" lets the user do.</summary>
    public Task AddAsync(params FilePayload[] files) => AddAsync(FileInput, files);

    public Task TakeAsync(FilePayload picture) => AddAsync(CameraInput, picture);

    /// <summary>Asks for the picture at a URL. The dialog closes by itself when there is one.</summary>
    public async Task AddFromUrlAsync(string url)
    {
        await AddFromUrlButton.ClickAsync();
        await SubmitUrlAsync(url);
    }

    /// <summary>Fills in a URL in <see cref="UrlDialog"/>, which is already open.</summary>
    public async Task SubmitUrlAsync(string url)
    {
        await UrlDialog.FillAsync("URL of the picture", url);
        await UrlDialog.Button("Add").ClickAsync();
    }

    /// <summary>Deletes a picture, and confirms that.</summary>
    public async Task DeleteAsync(string name)
    {
        await DeleteButton(name).ClickAsync();
        await _app.Dialog("Delete").ConfirmAsync("Delete");
    }

    /// <summary>Checks that a picture is marked as the thumbnail, and the only one that is.</summary>
    public async Task ExpectThumbnailAsync(string name)
    {
        await Expect(ThumbnailButton(name)).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(dialog.Root.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Pressed = true })).ToHaveCountAsync(1);
    }

    private async Task AddAsync(ILocator input, params FilePayload[] files)
    {
        // The form ignores files until it is ready for them, which is when a user can press the button.
        await Expect(AddPicturesButton).ToBeEnabledAsync();
        await input.SetInputFilesAsync(files);
    }

    private ILocator Picture(string name) => All.Filter(new LocatorFilterOptions
    {
        Has = dialog.Root.Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = $"Enlarge {name}", Exact = true })
    });
}
