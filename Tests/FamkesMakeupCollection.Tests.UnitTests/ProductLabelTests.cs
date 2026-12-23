using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Application.Validation.Validators.AddProduct;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class ProductLabelTests
{
    [Fact]
    public void AddProduct_WithoutLabels_HasNone()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips);

        product.Labels.Should().BeEmpty();
    }

    [Fact]
    public void AddProduct_KeepsLabelsTrimmedInOrder_WithoutBlanksOrDuplicates()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips,
            labels: [" Vegan ", "SPF 30", "", "  ", "vegan", "Cruelty-free"]);

        product.Labels.Should().Equal("Vegan", "SPF 30", "Cruelty-free");
    }

    [Fact]
    public void UpdateProduct_ReplacesAndClearsTheLabels()
    {
        var product = Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, labels: ["Vegan"]);

        product = product.Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips, labels: ["Vegan", "Refillable"]);
        product.Labels.Should().Equal("Vegan", "Refillable");

        product = product.Update("Velvet Lipstick", "Rose Atelier", ProductCategory.Lips);
        product.Labels.Should().BeEmpty();
    }

    [Fact]
    public void AddProduct_WithAsManyLabelsAsItCanHave_KeepsThemAll()
    {
        // Blanks and duplicates don't count.
        var product = Product.Create(Owner, "Everything", "Rose Atelier", ProductCategory.Other,
            labels: [.. Labels(CollectionItemLimits.MaxLabels), "", "label 1"]);

        product.Labels.Should().HaveCount(CollectionItemLimits.MaxLabels);
    }

    [Fact]
    public void AddProduct_WithTooManyLabels_Throws()
    {
        FluentActions.Invoking(() => Product.Create(Owner, "Everything", "Rose Atelier", ProductCategory.Other, labels: Labels(CollectionItemLimits.MaxLabels + 1)))
            .Should().Throw<ArgumentException>().WithParameterName("labels");
    }

    [Fact]
    public void AddProduct_WithTooLongLabel_Throws()
    {
        FluentActions.Invoking(() => Product.Create(Owner, "Velvet Lipstick", "Rose Atelier", ProductCategory.Lips,
                labels: [new string('x', CollectionItemLimits.MaxShortTextLength + 1)]))
            .Should().Throw<ArgumentException>().WithParameterName("labels");
    }

    [Fact]
    public void AddProductCommand_WithTooManyOrTooLongLabels_IsInvalid()
    {
        ErrorsOf(["Vegan", "Refillable"]).Should().BeEmpty();
        ErrorsOf(Labels(CollectionItemLimits.MaxLabels + 1)).Should().Equal("A product cannot have more than 15 labels.");
        ErrorsOf([new string('x', CollectionItemLimits.MaxShortTextLength + 1)]).Should().Equal("A label cannot be longer than 100 characters.");

        static IEnumerable<string> ErrorsOf(IReadOnlyList<string> labels) => new AddProductCommandInputValidator()
            .Validate(new AddProductCommand { Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Labels = labels })
            .Errors.Select(e => e.ErrorMessage);
    }

    private static IReadOnlyList<string> Labels(int count) => Enumerable.Range(1, count).Select(i => $"Label {i}").ToList();
}
