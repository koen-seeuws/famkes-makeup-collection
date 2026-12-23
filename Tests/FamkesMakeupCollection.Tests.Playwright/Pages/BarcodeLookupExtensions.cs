namespace FamkesMakeupCollection.Tests.Playwright.Pages;

/// <summary>The part of the product form that is about finding the product on INCI API by its barcode.</summary>
public static class BarcodeLookupExtensions
{
    public static ILocator LookupField(this DialogElement form) => form.Field("Fill in by barcode");

    public static ILocator LookUpButton(this DialogElement form) => form.Button("Look up");

    /// <summary>Sends a product that INCI API doesn't know to it.</summary>
    public static ILocator SuggestButton(this DialogElement form) => form.Button("Suggest to INCI API");

    /// <summary>Types a barcode, and asks which product it is.</summary>
    public static async Task LookUpAsync(this DialogElement form, string barcode)
    {
        await form.LookupField().FillAsync(barcode);
        await form.LookUpButton().ClickAsync();
    }

    /// <summary>Checks that the form tells something, e.g. why a barcode was not found.</summary>
    public static Task ExpectToTellAsync(this DialogElement form, string text) => Expect(form.Root.GetByText(text)).ToBeVisibleAsync();

    public static Task ExpectFilledInFromAsync(this DialogElement form, string product) =>
        form.ExpectToTellAsync($"Filled in from '{product}'. You can still change anything below.");
}
