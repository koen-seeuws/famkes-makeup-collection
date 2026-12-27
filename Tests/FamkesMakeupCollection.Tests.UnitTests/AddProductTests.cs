using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class AddProductTests
{
    private static readonly Guid Red = Guid.NewGuid();

    [Fact]
    public void AddProduct_CreatesAProductWithGivenDetails()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, type: "Lipstick", line: "Velvet",
            colourFamilyKey: Red, shade: "04 Rosewood", finish: ProductFinish.Matte, edition: "Holiday 2026", size: "3.5 g", barcode: "3614273955539",
            quantity: 2, periodAfterOpeningMonths: 18, purchaseDate: new DateOnly(2026, 11, 20), purchasePrice: 15m);

        product.Key.Should().NotBeEmpty();
        product.CollectionKey.Should().Be(Owner);
        product.Name.Should().Be("Velvet Lipstick");
        product.Brand.Should().Be("Rose Atelier");
        product.Category.Should().Be(ProductCategory.Lips);
        product.Type.Should().Be("Lipstick");
        product.Line.Should().Be("Velvet");
        product.Shade.Should().Be("04 Rosewood");
        product.ColourFamilyKey.Should().Be(Red);
        product.Finish.Should().Be(ProductFinish.Matte);
        product.Edition.Should().Be("Holiday 2026");
        product.Size.Should().Be("3.5 g");
        product.Barcode.Should().Be("3614273955539");
        product.Quantity.Should().Be(2);
        product.PeriodAfterOpeningMonths.Should().Be(18);
        product.PurchaseDate.Should().Be(new DateOnly(2026, 11, 20));
        product.PurchasePrice.Should().Be(15m);
    }

    [Fact]
    public void AddProduct_WithOnlyWhatIsRequired_IsOneOwnedProduct()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips);

        product.Status.Should().Be(CollectionStatus.Owned);
        product.Quantity.Should().Be(1);
        product.LabelKeys.Should().BeEmpty();
        product.UseBy.Should().BeNull();
    }

    [Fact]
    public void AddProduct_SameProductTwice_GetsItsOwnKey()
    {
        var first = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips);
        var second = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips);

        first.Key.Should().NotBe(second.Key);
    }

    [Fact]
    public void AddProduct_TrimsText()
    {
        var product = Product.Create(Owner, "  Velvet Lipstick  ", "  Rose Atelier ", ProductCategory.Lips, type: " Lipstick ", line: " Velvet ",
            shade: " 04 Rosewood ", edition: " Holiday 2026 ", size: " 3.5 g ", notes: " A gift. ");

        product.Name.Should().Be("Velvet Lipstick");
        product.Brand.Should().Be("Rose Atelier");
        new[] { product.Type, product.Line, product.Shade, product.Edition, product.Size, product.Notes }
            .Should().Equal("Lipstick", "Velvet", "04 Rosewood", "Holiday 2026", "3.5 g", "A gift.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AddProduct_DropsBlankOptionalText(string blank)
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, type: blank, line: blank,
            shade: blank, edition: blank, size: blank, barcode: blank, notes: blank, thumbnailUrl: blank);

        new[] { product.Type, product.Line, product.Shade, product.Edition, product.Size, product.Barcode, product.Notes, product.ThumbnailUrl }
            .Should().AllBeEquivalentTo((string?)null);
    }

    [Theory]
    [InlineData("", "Rose Atelier", "name")]
    [InlineData("   ", "Rose Atelier", "name")]
    [InlineData("Velvet Lipstick", "", "brand")]
    [InlineData("Velvet Lipstick", " ", "brand")]
    public void AddProduct_WithoutNameOrBrand_Throws(string name, string brand, string missing)
    {
        FluentActions.Invoking(() => Product.Create(Owner, name, brand, ProductCategory.Lips))
            .Should().Throw<ArgumentException>().WithParameterName(missing);
    }

    [Fact]
    public void AddProduct_WithTooLongText_Throws()
    {
        var tooLongName = new string('x', CollectionItemLimits.MaxNameLength + 1);
        var tooLong = new string('x', CollectionItemLimits.MaxShortTextLength + 1);

        Refuses("name", () => Product.Create(Owner, tooLongName, "Rose Atelier", ProductCategory.Lips));
        Refuses("brand", () => Product.Create(Owner, "Velvet Lipstick", tooLong, ProductCategory.Lips));
        Refuses("type", () => SomeProduct().Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, type: tooLong));
        Refuses("line", () => SomeProduct().Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, line: tooLong));
        Refuses("shade", () => SomeProduct().Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, shade: tooLong));
        Refuses("edition", () => SomeProduct().Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, edition: tooLong));
        Refuses("size", () => SomeProduct().Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, size: tooLong));
        Refuses("notes", () => SomeProduct().Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips,
            notes: new string('x', CollectionItemLimits.MaxNotesLength + 1)));

        static void Refuses(string field, Func<Product> create) =>
            create.Should().Throw<ArgumentException>().WithParameterName(field);
    }

    [Fact]
    public void AddProduct_WithNegativePrice_Throws()
    {
        FluentActions.Invoking(() => Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, purchasePrice: -1m))
            .Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(CollectionItemLimits.MaxQuantity + 1)]
    public void AddProduct_QuantityOutOfRange_Throws(int quantity)
    {
        FluentActions.Invoking(() => Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, quantity: quantity))
            .Should().Throw<ArgumentOutOfRangeException>().WithParameterName("quantity");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-6)]
    [InlineData(CollectionItemLimits.MaxPeriodAfterOpeningMonths + 1)]
    public void AddProduct_PeriodAfterOpeningOutOfRange_Throws(int months)
    {
        FluentActions.Invoking(() => Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, periodAfterOpeningMonths: months))
            .Should().Throw<ArgumentOutOfRangeException>().WithParameterName("periodAfterOpeningMonths");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(CollectionItemLimits.MaxPeriodAfterOpeningMonths)]
    public void AddProduct_PeriodAfterOpeningInRange_StoresIt(int months)
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, periodAfterOpeningMonths: months);

        product.PeriodAfterOpeningMonths.Should().Be(months);
    }

    [Fact]
    public void AddProduct_WithUnknownCategoryFinishOrStatus_Throws()
    {
        FluentActions.Invoking(() => Product.Create(Owner, "Thing", "Rose Atelier", (ProductCategory)99))
            .Should().Throw<ArgumentOutOfRangeException>().WithParameterName("category");
        FluentActions.Invoking(() => Product.Create(Owner, "Thing", "Rose Atelier", ProductCategory.Lips, finish: (ProductFinish)99))
            .Should().Throw<ArgumentOutOfRangeException>().WithParameterName("finish");
        FluentActions.Invoking(() => Product.Create(Owner, "Thing", "Rose Atelier", ProductCategory.Lips, status: (CollectionStatus)99))
            .Should().Throw<ArgumentOutOfRangeException>().WithParameterName("status");
    }

    [Fact]
    public void AddProduct_WithBarcode_KeepsOnlyItsDigits()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, barcode: " 3 614273-95553 9 ");

        product.Barcode.Should().Be("3614273955539");
    }

    [Theory]
    [InlineData("1234567")]
    [InlineData("lipstick")]
    public void AddProduct_WithSomethingElseThanABarcode_Throws(string barcode)
    {
        FluentActions.Invoking(() => Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, barcode: barcode))
            .Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AddProduct_WithThumbnailUrl_KeepsTrimmedUrl()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, thumbnailUrl: "  https://example.com/lipstick.png ");

        product.ThumbnailUrl.Should().Be("https://example.com/lipstick.png");
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("/relative/lipstick.png")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.com/lipstick.png")]
    public void AddProduct_WithInvalidThumbnailUrl_Throws(string url)
    {
        FluentActions.Invoking(() => Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, thumbnailUrl: url))
            .Should().Throw<ArgumentException>();
    }
}
