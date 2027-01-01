using FamkesMakeupCollection.Tests.Playwright.Infrastructure;

namespace FamkesMakeupCollection.Tests.Playwright.Theme;

/// <summary>What is chosen in a row of buttons, like the status above the products, has colours of its own.</summary>
public sealed class ChosenOptionTests(TestEnvironment environment) : PlaywrightTest(environment)
{
    /// <summary>What WCAG asks for between a text and what is behind it.</summary>
    private const double ReadableContrast = 4.5;

    [Fact]
    public async Task ChosenOption_CanBeRead_UnderTheMouse()
    {
        await SignInAsync();
        await App.OpenAsync("/products");

        await App.Toolbar.Option("Owned").ClickAsync();
        await App.Toolbar.Option("Owned").HoverAsync();

        await Expect(App.Toolbar.Option("Owned")).ToBeCheckedAsync();
        (await ContrastAsync(App.Toolbar.Option("Owned"))).Should().BeGreaterThan(ReadableContrast);
    }

    [Fact]
    public async Task ChosenOption_CanBeRead_WhenTheKeyboardIsOnIt()
    {
        await SignInAsync();
        await App.OpenAsync("/products");

        await App.PinButton.FocusAsync();
        await Page.Keyboard.PressAsync("Tab");

        await Expect(App.Toolbar.Option("All")).ToBeFocusedAsync();
        await Expect(App.Toolbar.Option("All")).ToBeCheckedAsync();
        (await ContrastAsync(App.Toolbar.Option("All"))).Should().BeGreaterThan(ReadableContrast);
    }

    /// <summary>How much the text stands out from what is behind it, from 1 to 21, once the colours no longer change.</summary>
    private static Task<double> ContrastAsync(ILocator button) => button.EvaluateAsync<double>(
        """
        async button => {
            await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
            await Promise.all(button.getAnimations().map(animation => animation.finished));

            const luminance = color => {
                const [red, green, blue] = color.match(/[\d.]+/g).slice(0, 3)
                    .map(value => value / 255)
                    .map(value => value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4);
                return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
            };
            const { color, backgroundColor } = getComputedStyle(button);
            const [dark, light] = [luminance(color), luminance(backgroundColor)].sort((a, b) => a - b);
            return (light + 0.05) / (dark + 0.05);
        }
        """);
}
