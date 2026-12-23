using FamkesMakeupCollection.Application.Abstractions.Commands.AddTool;
using FamkesMakeupCollection.Application.Validation.Validators.AddTool;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class ToolTests
{
    [Fact]
    public void AddTool_CreatesAToolWithNormalisedDetails()
    {
        var tool = Tool.Create(Owner, " Blending sponge ", ToolType.SpongeOrPuff, brand: " Rose Atelier ", model: "  ",
            colour: " Rose gold ", quantity: 2, condition: ItemCondition.Worn, notes: " ");

        tool.Key.Should().NotBeEmpty();
        tool.CollectionKey.Should().Be(Owner);
        tool.Name.Should().Be("Blending sponge");
        tool.Type.Should().Be(ToolType.SpongeOrPuff);
        tool.Brand.Should().Be("Rose Atelier");
        tool.Model.Should().BeNull();
        tool.Colour.Should().Be("Rose gold");
        tool.Quantity.Should().Be(2);
        tool.Condition.Should().Be(ItemCondition.Worn);
        tool.Notes.Should().BeNull();
    }

    [Fact]
    public void AddTool_WithOnlyAName_IsOneOwnedBrushInGoodCondition()
    {
        var tool = Tool.Create(Owner, "Angled blush brush");

        (tool.Type, tool.Quantity, tool.Condition, tool.Status)
            .Should().Be((ToolType.Brush, 1, ItemCondition.Good, CollectionStatus.Owned));
    }

    [Fact]
    public void AddTool_WithoutName_Throws()
    {
        FluentActions.Invoking(() => Tool.Create(Owner, " ")).Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(CollectionItemLimits.MaxQuantity + 1)]
    public void AddTool_QuantityOutOfRange_Throws(int quantity)
    {
        FluentActions.Invoking(() => Tool.Create(Owner, "Powder puff", quantity: quantity))
            .Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void AddTool_UnknownTypeOrCondition_Throws()
    {
        FluentActions.Invoking(() => Tool.Create(Owner, "Thing", (ToolType)99))
            .Should().Throw<ArgumentOutOfRangeException>().WithParameterName("type");
        FluentActions.Invoking(() => Tool.Create(Owner, "Thing", condition: (ItemCondition)99))
            .Should().Throw<ArgumentOutOfRangeException>().WithParameterName("condition");
    }

    [Fact]
    public void AddTool_OnWishlist_DropsPurchaseOrigin()
    {
        var tool = Tool.Create(Owner, "Lighted mirror", ToolType.Mirror, status: CollectionStatus.Wishlist, purchaseOrigin: PurchaseOrigin.New);

        tool.PurchaseOrigin.Should().BeNull();
    }

    [Fact]
    public void UpdateTool_ReplacesDetailsAndKeepsKeyAndCollection()
    {
        var tool = SomeTool();

        var updated = tool.Update("Fan brush", ToolType.Brush, brand: "Other Brand", model: "F40", colour: "Lilac", quantity: 3,
            condition: ItemCondition.New, notes: "Soft.");

        updated.Should().BeEquivalentTo(tool with
        {
            Name = "Fan brush", Brand = "Other Brand", Model = "F40", Colour = "Lilac", Quantity = 3, Condition = ItemCondition.New, Notes = "Soft."
        }, options => options.ComparingRecordsByMembers());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(CollectionItemLimits.MaxQuantity + 1)]
    public void AddToolCommand_QuantityOutOfRange_IsRejected(int quantity)
    {
        var result = new AddToolCommandInputValidator().Validate(new AddToolCommand
        {
            Name = "Powder puff",
            Quantity = quantity
        });

        result.Errors.Should().ContainSingle(e => e.PropertyName == nameof(AddToolCommand.Quantity));
    }

    [Fact]
    public void AddToolCommand_WithOnlyAName_IsValid()
    {
        var result = new AddToolCommandInputValidator().Validate(new AddToolCommand { Name = "Powder puff" });

        result.IsValid.Should().BeTrue();
    }
}
