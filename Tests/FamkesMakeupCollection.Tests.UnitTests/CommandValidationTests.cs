using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddFinish;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddLabel;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteFinish;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteLabel;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameFinish;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameColourFamily;
using FamkesMakeupCollection.Application.Abstractions.Commands.RenameLabel;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateTool;
using FamkesMakeupCollection.Application.Business;
using FamkesMakeupCollection.Application.Validation.Validators.AcquireProduct;
using FamkesMakeupCollection.Application.Validation.Validators.AcquireTool;
using FamkesMakeupCollection.Application.Validation.Validators.AddFinish;
using FamkesMakeupCollection.Application.Validation.Validators.AddColourFamily;
using FamkesMakeupCollection.Application.Validation.Validators.AddLabel;
using FamkesMakeupCollection.Application.Validation.Validators.AddProduct;
using FamkesMakeupCollection.Application.Validation.Validators.AddTool;
using FamkesMakeupCollection.Application.Validation.Validators.DeleteFinish;
using FamkesMakeupCollection.Application.Validation.Validators.DeleteColourFamily;
using FamkesMakeupCollection.Application.Validation.Validators.DeleteLabel;
using FamkesMakeupCollection.Application.Validation.Validators.RenameFinish;
using FamkesMakeupCollection.Application.Validation.Validators.RenameColourFamily;
using FamkesMakeupCollection.Application.Validation.Validators.RenameLabel;
using FamkesMakeupCollection.Application.Validation.Validators.UpdateProduct;
using FamkesMakeupCollection.Application.Validation.Validators.UpdateTool;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Tests.UnitTests;

public class CommandValidationTests
{
    private static readonly string TooLongName = new('x', CollectionItemLimits.MaxNameLength + 1);
    private static readonly string TooLongText = new('x', CollectionItemLimits.MaxShortTextLength + 1);
    private static readonly IReadOnlyList<Guid> TooManyLabels = Labels(CollectionItemLimits.MaxLabels + 1);
    private static readonly string TooLongNotes = new('x', CollectionItemLimits.MaxNotesLength + 1);

    private static IReadOnlyList<Guid> Labels(int count) => Enumerable.Range(1, count).Select(_ => Guid.NewGuid()).ToList();

    public static TheoryData<Type> CommandTypes() =>
        new(typeof(ICommand).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ICommand).IsAssignableFrom(t)));

    [Theory]
    [MemberData(nameof(CommandTypes))]
    public void Every_command_has_an_input_validator(Type commandType)
    {
        using var services = new ServiceCollection().AddMakeupCollectionApplicationServices().BuildServiceProvider();

        services.GetService(typeof(IValidator<>).MakeGenericType(commandType)).Should().NotBeNull();
    }

    [Fact]
    public void A_valid_product_passes()
    {
        var result = new AddProductCommandInputValidator().Validate(ValidProduct());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Every_invalid_detail_of_a_product_is_reported_once()
    {
        string[] expected =
        [
            "Name", "Brand", "Category", "Type", "Line", "Shade", "Edition", "Size", "LabelKeys", "Barcode", "Quantity", "Status",
            "UsageStatus", "PeriodAfterOpeningMonths", "RetailPrice", "PurchasePrice", "PurchaseOrigin", "Notes", "ThumbnailUrl"
        ];

        var added = new AddProductCommandInputValidator().Validate(new AddProductCommand
        {
            Name = " ", Brand = TooLongText, Category = (ProductCategory)42, Type = TooLongText, Line = TooLongText, Shade = TooLongText,
            Edition = TooLongText, Size = TooLongText, LabelKeys = TooManyLabels, Barcode = "1234567", Quantity = 0,
            Status = (CollectionStatus)42, UsageStatus = (UsageStatus)42, PeriodAfterOpeningMonths = 0, RetailPrice = -1m, PurchasePrice = -1m,
            PurchaseOrigin = (PurchaseOrigin)42, Notes = TooLongNotes, ThumbnailUrl = "ftp://example.com/lipstick.png"
        });
        var updated = new UpdateProductCommandInputValidator().Validate(new UpdateProductCommand
        {
            Key = Guid.NewGuid(),
            Name = TooLongName, Brand = " ", Category = (ProductCategory)42, Type = TooLongText, Line = TooLongText, Shade = TooLongText,
            Edition = TooLongText, Size = TooLongText, LabelKeys = TooManyLabels, Barcode = "lipstick", Quantity = 100,
            Status = (CollectionStatus)42, UsageStatus = (UsageStatus)42, PeriodAfterOpeningMonths = 61, RetailPrice = -1m, PurchasePrice = -1m,
            PurchaseOrigin = (PurchaseOrigin)42, Notes = TooLongNotes, ThumbnailUrl = "lipstick.png"
        });

        added.Errors.Select(e => e.PropertyName).Should().Equal(expected);
        updated.Errors.Select(e => e.PropertyName).Should().Equal(expected);
    }

    [Fact]
    public void Every_invalid_detail_of_a_tool_is_reported_once()
    {
        string[] expected =
        [
            "Name", "Type", "Brand", "Model", "Colour", "Quantity", "Condition", "Status", "RetailPrice", "PurchasePrice", "PurchaseOrigin", "Notes", "ThumbnailUrl"
        ];

        var added = new AddToolCommandInputValidator().Validate(new AddToolCommand
        {
            Name = " ", Type = (ToolType)42, Brand = TooLongText, Model = TooLongText, Colour = TooLongText, Quantity = 0,
            Condition = (ItemCondition)42, Status = (CollectionStatus)42, RetailPrice = -1m, PurchasePrice = -1m, PurchaseOrigin = (PurchaseOrigin)42,
            Notes = TooLongNotes, ThumbnailUrl = "ftp://example.com/brush.png"
        });
        var updated = new UpdateToolCommandInputValidator().Validate(new UpdateToolCommand
        {
            Key = Guid.NewGuid(),
            Name = TooLongName, Type = (ToolType)42, Brand = TooLongText, Model = TooLongText, Colour = TooLongText, Quantity = 100,
            Condition = (ItemCondition)42, Status = (CollectionStatus)42, RetailPrice = -1m, PurchasePrice = -1m, PurchaseOrigin = (PurchaseOrigin)42,
            Notes = TooLongNotes, ThumbnailUrl = "brush.png"
        });

        added.Errors.Select(e => e.PropertyName).Should().Equal(expected);
        updated.Errors.Select(e => e.PropertyName).Should().Equal(expected);
    }

    [Theory]
    [InlineData("Vegan", null)]
    [InlineData("  Holy grail  ", null)]
    [InlineData("", "Name is required.")]
    [InlineData("  ", "Name is required.")]
    [InlineData("Ve\0gan", "Name contains a character that cannot be stored.")]
    public void A_label_needs_a_name(string name, string? expected)
    {
        NameErrors(name).Should().Equal(expected is null ? [] : [expected]);
    }

    [Fact]
    public void A_label_has_a_name_of_a_limited_length()
    {
        NameErrors($"  {TooLongText[1..]}  ").Should().BeEmpty();
        NameErrors(TooLongText).Should().ContainSingle();
    }

    private static List<string> NameErrors(string name)
    {
        var added = new AddLabelCommandInputValidator().Validate(new AddLabelCommand { Name = name }).Errors.Select(e => e.ErrorMessage).ToList();
        var renamed = new RenameLabelCommandInputValidator().Validate(new RenameLabelCommand { LabelKey = Guid.NewGuid(), Name = name });

        renamed.Errors.Select(e => e.ErrorMessage).Should().Equal(added);
        return added;
    }

    [Fact]
    public void Changing_a_label_needs_a_label()
    {
        new RenameLabelCommandInputValidator().Validate(new RenameLabelCommand { LabelKey = Guid.Empty, Name = "Vegan" }).Errors
            .Should().ContainSingle(e => e.PropertyName == "LabelKey");
        new DeleteLabelCommandInputValidator().Validate(new DeleteLabelCommand { LabelKey = Guid.Empty }).Errors
            .Should().ContainSingle(e => e.PropertyName == "LabelKey");
    }

    [Theory]
    [InlineData("Matte", true)]
    [InlineData("  ", false)]
    [InlineData("Ma\0tte", false)]
    public void A_finish_needs_a_name(string name, bool isValid)
    {
        new AddFinishCommandInputValidator().Validate(new AddFinishCommand { Name = name }).IsValid.Should().Be(isValid);
        new RenameFinishCommandInputValidator().Validate(new RenameFinishCommand { FinishKey = Guid.NewGuid(), Name = name }).IsValid.Should().Be(isValid);
    }

    [Fact]
    public void Changing_a_finish_needs_a_finish()
    {
        new RenameFinishCommandInputValidator().Validate(new RenameFinishCommand { FinishKey = Guid.Empty, Name = "Matte" }).Errors
            .Should().ContainSingle(e => e.PropertyName == "FinishKey");
        new DeleteFinishCommandInputValidator().Validate(new DeleteFinishCommand { FinishKey = Guid.Empty }).Errors
            .Should().ContainSingle(e => e.PropertyName == "FinishKey");
    }

    [Theory]
    [InlineData("Red", true)]
    [InlineData("  ", false)]
    [InlineData("Re\0d", false)]
    public void A_colour_family_needs_a_name(string name, bool isValid)
    {
        new AddColourFamilyCommandInputValidator().Validate(new AddColourFamilyCommand { Name = name }).IsValid.Should().Be(isValid);
        new RenameColourFamilyCommandInputValidator().Validate(new RenameColourFamilyCommand { ColourFamilyKey = Guid.NewGuid(), Name = name })
            .IsValid.Should().Be(isValid);
    }

    [Fact]
    public void Changing_a_colour_family_needs_a_colour_family()
    {
        new RenameColourFamilyCommandInputValidator().Validate(new RenameColourFamilyCommand { ColourFamilyKey = Guid.Empty, Name = "Red" }).Errors
            .Should().ContainSingle(e => e.PropertyName == "ColourFamilyKey");
        new DeleteColourFamilyCommandInputValidator().Validate(new DeleteColourFamilyCommand { ColourFamilyKey = Guid.Empty }).Errors
            .Should().ContainSingle(e => e.PropertyName == "ColourFamilyKey");
    }

    /// <summary>Details of a product at the edge of what is allowed, and whether they are.</summary>
    public static TheoryData<string, bool> Edges => new()
    {
        { "longest name", true },
        { "longest name in spaces", true },
        { "name too long", false },
        { "longest shade", true },
        { "shade too long", false },
        { "most labels", true },
        { "too many labels", false },
        { "shortest barcode", true },
        { "barcode too short", false },
        { "longest barcode", true },
        { "barcode too long", false },
        { "highest quantity", true },
        { "quantity too high", false },
        { "longest period after opening", true },
        { "period after opening too long", false },
        { "free", true },
        { "free retail price", true },
        { "negative price", false },
        { "negative retail price", false },
        { "highest price", true },
        { "highest retail price", true },
        { "price too high", false },
        { "retail price too high", false },
        { "opened today", true },
        { "opened in the future", false },
        { "note on two lines", true },
        { "null character in the name", false },
        { "null character in the shade", false },
        { "longest notes", true },
        { "notes too long", false },
        { "thumbnail URL too long", false }
    };

    private static AddProductCommand At(string edge)
    {
        var product = ValidProduct();

        return edge switch
        {
            "longest name" => product with { Name = TooLongName[1..] },
            "longest name in spaces" => product with { Name = $"  {TooLongName[1..]}  " },
            "name too long" => product with { Name = TooLongName },
            "longest shade" => product with { Shade = TooLongText[1..] },
            "shade too long" => product with { Shade = TooLongText },
            "most labels" => product with { LabelKeys = Labels(CollectionItemLimits.MaxLabels) },
            "too many labels" => product with { LabelKeys = TooManyLabels },
            "shortest barcode" => product with { Barcode = "1234 5678" },
            "barcode too short" => product with { Barcode = "1234567" },
            "longest barcode" => product with { Barcode = "12345678901234" },
            "barcode too long" => product with { Barcode = "123456789012345" },
            "highest quantity" => product with { Quantity = CollectionItemLimits.MaxQuantity },
            "quantity too high" => product with { Quantity = CollectionItemLimits.MaxQuantity + 1 },
            "longest period after opening" => product with { PeriodAfterOpeningMonths = CollectionItemLimits.MaxPeriodAfterOpeningMonths },
            "period after opening too long" => product with { PeriodAfterOpeningMonths = CollectionItemLimits.MaxPeriodAfterOpeningMonths + 1 },
            "free" => product with { PurchasePrice = 0m },
            "free retail price" => product with { RetailPrice = 0m },
            "negative price" => product with { PurchasePrice = -0.01m },
            "negative retail price" => product with { RetailPrice = -0.01m },
            "highest price" => product with { PurchasePrice = CollectionItemLimits.MaxPrice },
            "highest retail price" => product with { RetailPrice = CollectionItemLimits.MaxPrice },
            "price too high" => product with { PurchasePrice = CollectionItemLimits.MaxPrice + 0.01m },
            "retail price too high" => product with { RetailPrice = CollectionItemLimits.MaxPrice + 0.01m },
            "opened today" => product with { UsageStatus = UsageStatus.InUse, OpenedOn = DateOnly.FromDateTime(DateTime.UtcNow) },
            // A day of room, for when it gets midnight during the test.
            "opened in the future" => product with { UsageStatus = UsageStatus.InUse, OpenedOn = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(3) },
            "note on two lines" => product with { Notes = "A bit too dark in winter.\nMix with the light drops." },
            "null character in the name" => product with { Name = "Velvet\0Lipstick" },
            "null character in the shade" => product with { Shade = "04\0" },
            "longest notes" => product with { Notes = TooLongNotes[1..] },
            "notes too long" => product with { Notes = TooLongNotes },
            "thumbnail URL too long" => product with { ThumbnailUrl = $"https://example.com/{new string('x', CollectionItemLimits.MaxUrlLength)}" },
            _ => throw new ArgumentOutOfRangeException(nameof(edge), edge, "Unknown edge.")
        };
    }

    [Theory]
    [MemberData(nameof(Edges))]
    public void The_validator_and_the_domain_agree(string edge, bool isAllowed)
    {
        var command = At(edge);
        var create = () => Product.Create(ItemBuilder.Owner, command.Name, command.Brand, command.Category, shade: command.Shade, labelKeys: command.LabelKeys,
            barcode: command.Barcode, quantity: command.Quantity, usageStatus: command.UsageStatus, openedOn: command.OpenedOn,
            periodAfterOpeningMonths: command.PeriodAfterOpeningMonths,
            retailPrice: command.RetailPrice, purchasePrice: command.PurchasePrice, notes: command.Notes, thumbnailUrl: command.ThumbnailUrl);

        new AddProductCommandInputValidator().Validate(command).IsValid.Should().Be(isAllowed);
        if (isAllowed)
            create.Should().NotThrow();
        else
            create.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Empty_optional_details_pass()
    {
        new AddProductCommandInputValidator().Validate(new AddProductCommand
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Type = null, Shade = "", Barcode = " ", Notes = "",
            ThumbnailUrl = "  "
        }).IsValid.Should().BeTrue();
        new AddToolCommandInputValidator().Validate(new AddToolCommand
        {
            Name = "Angled blush brush", Brand = null, Model = "", Notes = "", ThumbnailUrl = "  "
        }).IsValid.Should().BeTrue();
    }

    [Fact]
    public void Updating_needs_an_item_key()
    {
        var product = new UpdateProductCommandInputValidator().Validate(new UpdateProductCommand
        {
            Key = Guid.Empty, Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips
        });
        var tool = new UpdateToolCommandInputValidator().Validate(new UpdateToolCommand { Key = Guid.Empty, Name = "Angled blush brush" });

        product.Errors.Should().ContainSingle().Which.PropertyName.Should().Be("Key");
        tool.Errors.Should().ContainSingle().Which.PropertyName.Should().Be("Key");
    }

    [Fact]
    public void Acquiring_needs_a_purchase_date()
    {
        var product = new AcquireProductCommandInputValidator().Validate(new AcquireProductCommand { Key = Guid.NewGuid(), PurchaseDate = default });
        var tool = new AcquireToolCommandInputValidator().Validate(new AcquireToolCommand { Key = Guid.NewGuid(), PurchaseDate = default });

        product.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be("Enter the purchase date.");
        tool.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be("Enter the purchase date.");
    }

    private static AddProductCommand ValidProduct() => new()
    {
        Name = "Velvet Lipstick",
        Brand = "Rose Atelier",
        Category = ProductCategory.Lips,
        LabelKeys = Labels(1),
        Barcode = "3614273955539",
        PeriodAfterOpeningMonths = 18,
        PurchasePrice = 15m,
        ThumbnailUrl = "https://example.com/lipstick.png"
    };
}
