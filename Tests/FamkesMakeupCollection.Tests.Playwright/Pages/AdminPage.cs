namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The page where administrators invite people, and see all users and invites: also those of other tests.</summary>
public sealed class AdminPage(IPage page)
{
    private readonly AppPage _app = new(page);

    /// <summary>The fields to invite somebody: the only ones on the page.</summary>
    private FormElement Form => new(page.Locator("body"));

    /// <summary>The link of the invite that was just created.</summary>
    public ILocator CreatedLink => page.Locator(".invite-link");

    public Task OpenAsync() => _app.OpenAsync("/admin");

    /// <summary>Creates an invite, and returns its link.</summary>
    /// <param name="note">Who it is for: something unique, to find it back in the list.</param>
    /// <param name="validFor">E.g. "30 days"; left as it is by default.</param>
    public async Task<string> CreateInviteAsync(string note, string? validFor = null)
    {
        await Form.FillAsync("Who is it for? (optional)", note);
        if (validFor is not null)
            await Form.ChooseAsync("Valid for", validFor);
        await Form.Button("Create invite link").ClickAsync();
        await Expect(Invite(note)).ToBeVisibleAsync();
        return await CreatedLink.InnerTextAsync();
    }

    /// <summary>Emails an invite, and returns its link, which is shown as well.</summary>
    public async Task<string> EmailInviteAsync(string email)
    {
        await SubmitEmailInviteAsync(email);
        await Expect(Invite(email)).ToBeVisibleAsync();
        return await CreatedLink.InnerTextAsync();
    }

    /// <summary>Tries to email an invite, without waiting for the result.</summary>
    public async Task SubmitEmailInviteAsync(string email)
    {
        await Form.FillAsync("Email it to (optional)", email);
        await Form.Button("Email invite").ClickAsync();
    }

    /// <summary>What was created, and whether it could be emailed.</summary>
    public ILocator CreatedMessage => page.Locator(".mud-alert").Filter(new LocatorFilterOptions { Has = CreatedLink });

    /// <summary>The row of the user with this email address.</summary>
    public ILocator User(string email) => Row("#users", email);

    /// <summary>The row of the invite with this note or email address.</summary>
    public ILocator Invite(string note) => Row("#invites", note);

    /// <summary>What became of an invite, e.g. "Open".</summary>
    public ILocator InviteStatus(string note) => Invite(note).GetByRole(AriaRole.Cell).Nth(3);

    public ILocator RevokeButton(string note) =>
        Invite(note).GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Revoke invite", Exact = true });

    /// <summary>Presses the button to revoke an invite, and returns the question whether that is sure.</summary>
    public async Task<DialogElement> AskToRevokeAsync(string note)
    {
        await RevokeButton(note).ClickAsync();
        return _app.Dialog("Revoke invite");
    }

    private ILocator Row(string table, string cell) => page.Locator($"{table} tbody tr").Filter(new LocatorFilterOptions
    {
        Has = page.GetByRole(AriaRole.Cell, new PageGetByRoleOptions { Name = cell, Exact = true })
    });
}
