using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class UpdateProductTests
{
    private static readonly Guid Red = Guid.NewGuid();

    private static readonly Guid Shimmer = Guid.NewGuid();

    [Fact]
    public void UpdateProduct_ReplacesDetailsAndKeepsKeyAndCollection()
    {
        var product = SomeProduct("Before");

        var updated = product.Update("Changed", "Other Brand", ProductCategory.Eyes, shade: "Plum", finishKey: Shimmer);

        // By members: the labels list is a new (equal) instance after validation.
        updated.Should().BeEquivalentTo(
            product with { Name = "Changed", Brand = "Other Brand", Category = ProductCategory.Eyes, Shade = "Plum", FinishKey = Shimmer },
            options => options.ComparingRecordsByMembers());
    }

    [Fact]
    public void UpdateProduct_ClearsWhatIsLeftOut()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, type: "Lipstick", line: "Velvet", colourFamilyKey: Red,
            shade: "04 Rosewood", finishKey: Shimmer, edition: "Holiday 2026", size: "3.5 g", barcode: "3614273955539",
            periodAfterOpeningMonths: 18, purchasePrice: 15m, notes: "A gift.", thumbnailUrl: "https://example.com/lipstick.png");

        var updated = product.Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips);

        updated.Should().BeEquivalentTo(SomeProduct() with { Key = product.Key }, options => options.ComparingRecordsByMembers());
    }

    [Fact]
    public void UpdateProduct_InvalidDetails_Throws()
    {
        SomeProduct().Invoking(p => p.Update("", "Rose Atelier", ProductCategory.Lips)).Should().Throw<ArgumentException>();
    }
}
