using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Application.Validation.Validators.AddProduct;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class ProductLabelTests
{
    private static readonly Guid Vegan = Guid.NewGuid();
    private static readonly Guid Refillable = Guid.NewGuid();

    [Fact]
    public void AddProduct_WithoutLabels_HasNone()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips);

        product.LabelKeys.Should().BeEmpty();
    }

    [Fact]
    public void AddProduct_KeepsEveryLabelOnce()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, labelKeys: [Vegan, Refillable, Vegan]);

        product.LabelKeys.Should().Equal(Vegan, Refillable);
    }

    [Fact]
    public void UpdateProduct_ReplacesAndClearsTheLabels()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, labelKeys: [Vegan]);

        product = product.Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, labelKeys: [Vegan, Refillable]);
        product.LabelKeys.Should().Equal(Vegan, Refillable);

        product = product.Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips);
        product.LabelKeys.Should().BeEmpty();
    }

    [Fact]
    public void AddProduct_WithAsManyLabelsAsItCanHave_KeepsThemAll()
    {
        // Duplicates don't count.
        var labels = Labels(CollectionItemLimits.MaxLabels);
        var product = Product.Create(Owner, "Everything", "Rose Atelier", ProductCategory.Other, labelKeys: [.. labels, labels[0]]);

        product.LabelKeys.Should().Equal(labels);
    }

    [Fact]
    public void AddProduct_WithTooManyLabels_Throws()
    {
        FluentActions.Invoking(() => Product.Create(Owner, "Everything", "Rose Atelier", ProductCategory.Other,
                labelKeys: Labels(CollectionItemLimits.MaxLabels + 1)))
            .Should().Throw<ArgumentException>().WithParameterName("labelKeys");
    }

    [Fact]
    public void AddProductCommand_WithTooManyLabels_IsInvalid()
    {
        ErrorsOf([Vegan, Refillable]).Should().BeEmpty();
        ErrorsOf(Labels(CollectionItemLimits.MaxLabels + 1)).Should().Equal("A product cannot have more than 15 labels.");

        static IEnumerable<string> ErrorsOf(IReadOnlyList<Guid> labels) => new AddProductCommandInputValidator()
            .Validate(new AddProductCommand { Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, LabelKeys = labels })
            .Errors.Select(e => e.ErrorMessage);
    }

    private static IReadOnlyList<Guid> Labels(int count) => Enumerable.Range(1, count).Select(_ => Guid.NewGuid()).ToList();
}
