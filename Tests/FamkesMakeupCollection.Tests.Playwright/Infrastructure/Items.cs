using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Products;
using FamkesMakeupCollection.Presentation.Contracts.Tools;

namespace FamkesMakeupCollection.Tests.Playwright.Infrastructure;

/// <summary>
/// Items to start a test with. A test only names what it is about, e.g.
/// <c>Items.Product("Velvet Lipstick") with { Shade = "04 Rosewood" }</c>.
/// </summary>
public static class Items
{
    public static AddProductRequest Product(string name, string brand = "Bloomly", ProductCategory category = ProductCategory.Lips) => new()
    {
        Name = name,
        Brand = brand,
        Category = category
    };

    public static AddToolRequest Tool(string name, ToolType type = ToolType.Brush) => new()
    {
        Name = name,
        Type = type,
        Condition = ItemCondition.Good
    };
}
