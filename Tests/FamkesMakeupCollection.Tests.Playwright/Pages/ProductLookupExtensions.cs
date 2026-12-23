namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The part of the product form that is about finding the product in the catalogs, by its name or barcode.</summary>
public static class ProductLookupExtensions
{
    public static ILocator LookupField(this DialogElement form) => form.Field("Find by name or barcode");

    public static ILocator LookUpButton(this DialogElement form) => form.Button("Look up");

    /// <summary>Sends a product that INCI API doesn't know to it.</summary>
    public static ILocator SuggestButton(this DialogElement form) => form.Button("Suggest to INCI API");

    /// <summary>The products to choose from.</summary>
    public static ILocator Choices(this DialogElement form) =>
        form.Root.GetByRole(AriaRole.List, new LocatorGetByRoleOptions { Name = "Products found" }).GetByRole(AriaRole.Button);

    /// <summary>One of the products to choose from.</summary>
    public static ILocator Choice(this DialogElement form, string product) => form.Choices().Filter(new LocatorFilterOptions { HasText = product });

    /// <summary>Types a name or a barcode, and asks which product it is.</summary>
    public static async Task LookUpAsync(this DialogElement form, string text)
    {
        await form.LookupField().FillAsync(text);
        await form.LookUpButton().ClickAsync();
    }

    /// <summary>Checks that the form tells something, e.g. why a barcode was not found.</summary>
    public static Task ExpectToTellAsync(this DialogElement form, string text) => Expect(form.Root.GetByText(text)).ToBeVisibleAsync();

    public static Task ExpectFilledInFromAsync(this DialogElement form, string product) =>
        form.ExpectToTellAsync($"Filled in from '{product}'. You can still change anything below.");
}
