using Microsoft.AspNetCore.Http;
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
using FamkesMakeupCollection.Application.Abstractions.Commands.SubmitProductBarcode;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateTool;
using FamkesMakeupCollection.Application.Abstractions.Commands;
using FamkesMakeupCollection.Application.Abstractions.Queries.FindProductByBarcode;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollectionSummary;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyFinishes;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyColourFamilies;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyLabels;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyProducts;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyTools;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchCatalogProducts;
using FamkesMakeupCollection.Application.Abstractions.Queries.SearchMakeupApiProducts;
using FamkesMakeupCollection.Application.Abstractions;
using FamkesMakeupCollection.Presentation.Contracts.Finishes;
using FamkesMakeupCollection.Presentation.Contracts.ColourFamilies;
using FamkesMakeupCollection.Presentation.Contracts.Labels;
using FamkesMakeupCollection.Presentation.Contracts.Pictures;
using FamkesMakeupCollection.Presentation.Contracts.Products;
using FamkesMakeupCollection.Presentation.Contracts.Tools;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Server.Controllers;
using Domain = FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>
/// The controllers copy every detail between the API contracts and the use cases by hand: none of them may get lost, or end
/// up in the place of another.
/// </summary>
public class ApiMappingTests
{
    private static readonly Guid Key = Guid.NewGuid();
    private static readonly Guid ColourFamily = Guid.NewGuid();
    private static readonly Guid Label = Guid.NewGuid();
    private static readonly Guid Finish = Guid.NewGuid();
    private static readonly Guid Picture = Guid.NewGuid();
    private static readonly Guid DeletedPicture = Guid.NewGuid();
    private static readonly DateTime AddedAt = new(2026, 12, 23, 22, 30, 0, DateTimeKind.Utc);

    private readonly FakeDispatcher _dispatcher = new();

    // ---- Requests ----

    [Fact]
    public async Task Everything_about_a_new_product_reaches_the_command()
    {
        var request = new AddProductRequest
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Type = "Lipstick", Line = "Velvet", ColourFamilyKey = ColourFamily, Shade = "04 Rosewood",
            FinishKey = Finish, Edition = "Holiday 2026", Size = "3.5 g", LabelKeys = [Label], Barcode = "3614273955539", Quantity = 2,
            Status = CollectionStatus.Wishlist, UsageStatus = UsageStatus.InUse, OpenedOn = new DateOnly(2026, 11, 1), PeriodAfterOpeningMonths = 18,
            ExpiresOn = new DateOnly(2028, 1, 31), PurchaseDate = new DateOnly(2026, 10, 30), RetailPrice = 20m, PurchasePrice = 15m, PurchaseOrigin = PurchaseOrigin.Gift,
            Notes = "A gift.", ThumbnailUrl = "https://example.com/lipstick.png", ThumbnailPictureIndex = 1
        };

        _dispatcher.Reply = new AddProductCommandReply { Key = Key };

        var response = await new ProductsController(_dispatcher).AddProduct(request, [File(PictureSamples.Jpeg), File(PictureSamples.Png)], "alice", default);

        var command = Sent<AddProductCommand>();
        IsFilledIn(request);
        command.Should().BeEquivalentTo(request, options => options.ComparingEnumsByName());
        command.CollectionKey.Should().Be("alice");
        command.Pictures.Should().BeEquivalentTo([PictureSamples.Jpeg, PictureSamples.Png], options => options.WithStrictOrdering());
        response.Key.Should().Be(Key);
    }

    [Fact]
    public async Task Everything_about_a_changed_product_reaches_the_command()
    {
        var request = new UpdateProductRequest
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Type = "Lipstick", Line = "Velvet", ColourFamilyKey = ColourFamily, Shade = "04 Rosewood",
            FinishKey = Finish, Edition = "Holiday 2026", Size = "3.5 g", LabelKeys = [Label], Barcode = "3614273955539", Quantity = 2,
            Status = CollectionStatus.Wishlist, UsageStatus = UsageStatus.InUse, OpenedOn = new DateOnly(2026, 11, 1), PeriodAfterOpeningMonths = 18,
            ExpiresOn = new DateOnly(2028, 1, 31), PurchaseDate = new DateOnly(2026, 10, 30), RetailPrice = 20m, PurchasePrice = 15m, PurchaseOrigin = PurchaseOrigin.Gift,
            Notes = "A gift.", ThumbnailUrl = "https://example.com/lipstick.png",
            Pictures = new PictureChangesRequest { Deleted = [DeletedPicture], Thumbnail = new() { AddedIndex = 0 } }
        };

        await new ProductsController(_dispatcher).UpdateProduct(Key, request, [File(PictureSamples.Jpeg)], default);

        var command = Sent<UpdateProductCommand>();
        IsFilledIn(request);
        command.Should().BeEquivalentTo(request, options => options.ComparingEnumsByName().Excluding(r => r.Pictures));
        command.Key.Should().Be(Key);
        command.Pictures.Should().BeEquivalentTo(new PictureChanges
        {
            Added = [PictureSamples.Jpeg], Deleted = [DeletedPicture], Thumbnail = new ThumbnailChoice { AddedIndex = 0 }
        });
    }

    [Fact]
    public async Task Everything_about_a_new_tool_reaches_the_command()
    {
        var request = new AddToolRequest
        {
            Name = "Angled blush brush", Type = ToolType.Device, Brand = "Rose Atelier", Model = "F40", Colour = "Rose gold", Quantity = 2,
            Condition = ItemCondition.Worn, Status = CollectionStatus.Wishlist, PurchaseDate = new DateOnly(2026, 10, 30), RetailPrice = 20m, PurchasePrice = 15m,
            PurchaseOrigin = PurchaseOrigin.Gift, Notes = "Soft.", ThumbnailUrl = "https://example.com/brush.png", ThumbnailPictureIndex = 1
        };

        _dispatcher.Reply = new AddToolCommandReply { Key = Key };

        var response = await new ToolsController(_dispatcher).AddTool(request, [File(PictureSamples.Jpeg), File(PictureSamples.Png)], "alice", default);

        var command = Sent<AddToolCommand>();
        IsFilledIn(request);
        command.Should().BeEquivalentTo(request, options => options.ComparingEnumsByName());
        command.CollectionKey.Should().Be("alice");
        command.Pictures.Should().BeEquivalentTo([PictureSamples.Jpeg, PictureSamples.Png], options => options.WithStrictOrdering());
        response.Key.Should().Be(Key);
    }

    [Fact]
    public async Task Everything_about_a_changed_tool_reaches_the_command()
    {
        var request = new UpdateToolRequest
        {
            Name = "Angled blush brush", Type = ToolType.Device, Brand = "Rose Atelier", Model = "F40", Colour = "Rose gold", Quantity = 2,
            Condition = ItemCondition.Worn, Status = CollectionStatus.Wishlist, PurchaseDate = new DateOnly(2026, 10, 30), RetailPrice = 20m, PurchasePrice = 15m,
            PurchaseOrigin = PurchaseOrigin.Gift, Notes = "Soft.", ThumbnailUrl = "https://example.com/brush.png",
            Pictures = new PictureChangesRequest { Deleted = [DeletedPicture], Thumbnail = new() { PictureKey = Picture } }
        };

        await new ToolsController(_dispatcher).UpdateTool(Key, request, null, default);

        var command = Sent<UpdateToolCommand>();
        IsFilledIn(request);
        command.Should().BeEquivalentTo(request, options => options.ComparingEnumsByName().Excluding(r => r.Pictures));
        command.Key.Should().Be(Key);
        command.Pictures.Should().BeEquivalentTo(new PictureChanges { Deleted = [DeletedPicture], Thumbnail = new ThumbnailChoice { PictureKey = Picture } });
    }

    [Fact]
    public async Task Everything_about_an_acquired_item_reaches_the_command()
    {
        var request = new AcquireItemRequest { PurchaseDate = new DateOnly(2026, 12, 23), PurchasePrice = 15m, PurchaseOrigin = PurchaseOrigin.Secondhand };

        await new ProductsController(_dispatcher).AcquireProduct(Key, request, default);
        await new ToolsController(_dispatcher).AcquireTool(Key, request, default);

        IsFilledIn(request);
        Sent<AcquireProductCommand>().Should().Be(new AcquireProductCommand
        {
            Key = Key, PurchaseDate = request.PurchaseDate, PurchasePrice = 15m, PurchaseOrigin = Domain.PurchaseOrigin.Secondhand
        });
        Sent<AcquireToolCommand>().Should().Be(new AcquireToolCommand
        {
            Key = Key, PurchaseDate = request.PurchaseDate, PurchasePrice = 15m, PurchaseOrigin = Domain.PurchaseOrigin.Secondhand
        });
    }

    [Fact]
    public async Task Everything_about_a_suggested_product_reaches_the_command()
    {
        await new ProductsController(_dispatcher).SubmitProductBarcode(
            new SubmitProductBarcodeRequest { Barcode = "3614273955539", Name = "Velvet Lipstick", Brand = "Rose Atelier" }, default);

        Sent<SubmitProductBarcodeCommand>().Should()
            .Be(new SubmitProductBarcodeCommand { Barcode = "3614273955539", Name = "Velvet Lipstick", Brand = "Rose Atelier" });
    }

    // ---- Responses ----

    [Fact]
    public async Task Everything_about_a_product_is_in_the_response()
    {
        var reply = new GetMyProductsQueryReply
        {
            Key = Key, Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = Domain.ProductCategory.Lips, Type = "Lipstick", Line = "Velvet",
            ColourFamily = new() { Key = ColourFamily, Name = "Red" },
            Shade = "04 Rosewood", Finish = new() { Key = Finish, Name = "Satin" }, Edition = "Holiday 2026", Size = "3.5 g", Labels = [new() { Key = Label, Name = "Vegan" }],
            Barcode = "3614273955539", Quantity = 2, Status = Domain.CollectionStatus.Wishlist, UsageStatus = Domain.UsageStatus.InUse,
            OpenedOn = new DateOnly(2026, 11, 1), PeriodAfterOpeningMonths = 18, ExpiresOn = new DateOnly(2028, 1, 31),
            PurchaseDate = new DateOnly(2026, 10, 30), RetailPrice = 20m, PurchasePrice = 15m, PurchaseOrigin = Domain.PurchaseOrigin.Gift, Notes = "A gift.",
            ThumbnailUrl = "https://example.com/lipstick.png", UseBy = new DateOnly(2027, 5, 1), AddedAt = AddedAt, PictureKeys = [Picture], ThumbnailPictureKey = Picture
        };
        _dispatcher.Reply = new[] { reply };

        var response = await new ProductsController(_dispatcher).GetMyProducts("alice", default);

        IsFilledIn(reply);
        response.Should().ContainSingle().Which.Should().BeEquivalentTo(reply, options => options.ComparingEnumsByName());
        Sent<GetMyProductsQuery>().CollectionKey.Should().Be("alice");
    }

    [Fact]
    public async Task Everything_about_a_tool_is_in_the_response()
    {
        var reply = new GetMyToolsQueryReply
        {
            Key = Key, Name = "Angled blush brush", Type = Domain.ToolType.Device, Brand = "Rose Atelier", Model = "F40", Colour = "Rose gold",
            Quantity = 2, Condition = Domain.ItemCondition.Worn, Status = Domain.CollectionStatus.Wishlist, PurchaseDate = new DateOnly(2026, 10, 30),
            RetailPrice = 20m, PurchasePrice = 15m, PurchaseOrigin = Domain.PurchaseOrigin.Gift, Notes = "Soft.", ThumbnailUrl = "https://example.com/brush.png",
            AddedAt = AddedAt, PictureKeys = [Picture], ThumbnailPictureKey = Picture
        };
        _dispatcher.Reply = new[] { reply };

        var response = await new ToolsController(_dispatcher).GetMyTools("alice", default);

        IsFilledIn(reply);
        response.Should().ContainSingle().Which.Should().BeEquivalentTo(reply, options => options.ComparingEnumsByName());
        Sent<GetMyToolsQuery>().CollectionKey.Should().Be("alice");
    }

    [Fact]
    public async Task Everything_the_catalog_knows_is_in_the_response()
    {
        var reply = new FindProductByBarcodeQueryReply
        {
            Barcode = "3614273955539", Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = Domain.ProductCategory.Lips, Type = "Lipstick",
            Labels = ["Vegan"], PeriodAfterOpeningMonths = 18, ThumbnailUrl = "https://example.com/lipstick.png"
        };
        _dispatcher.Reply = reply;

        var response = await new ProductsController(_dispatcher).FindProductByBarcode("3614273955539", default);

        IsFilledIn(reply);
        response.Should().BeEquivalentTo(reply, options => options.ComparingEnumsByName());
        Sent<FindProductByBarcodeQuery>().Barcode.Should().Be("3614273955539");

        _dispatcher.Reply = null;
        (await new ProductsController(_dispatcher).FindProductByBarcode("12345678", default)).Should().BeNull();
    }

    [Fact]
    public async Task Everything_about_a_product_that_was_searched_is_in_the_response()
    {
        var reply = new SearchCatalogProductsQueryReply
        {
            Barcode = "3614273955539", Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = Domain.ProductCategory.Lips, Type = "Lipstick",
            Size = "3.5 g", Labels = ["Vegan"], PeriodAfterOpeningMonths = 18, PreviewUrl = "https://example.com/small.png",
            ThumbnailUrl = "https://example.com/lipstick.png"
        };
        _dispatcher.Reply = new[] { reply };

        var response = await new ProductsController(_dispatcher).SearchCatalogProducts("velvet", default);

        IsFilledIn(reply);
        response.Should().ContainSingle().Which.Should().BeEquivalentTo(reply, options => options.ComparingEnumsByName());
        Sent<SearchCatalogProductsQuery>().Search.Should().Be("velvet");
    }

    [Fact]
    public async Task Everything_about_a_product_of_Makeup_API_is_in_the_response()
    {
        var reply = new SearchMakeupApiProductsQueryReply
        {
            Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = Domain.ProductCategory.Lips, Type = "Lipstick", Labels = ["Vegan"],
            ThumbnailUrl = "https://example.com/lipstick.png"
        };
        _dispatcher.Reply = new[] { reply };

        var response = await new ProductsController(_dispatcher).SearchMakeupApiProducts("velvet", default);

        IsFilledIn(reply);
        response.Should().ContainSingle().Which.Should().BeEquivalentTo(reply, options => options.ComparingEnumsByName());
        Sent<SearchMakeupApiProductsQuery>().Search.Should().Be("velvet");
    }

    [Fact]
    public async Task All_figures_are_in_the_response()
    {
        var reply = new GetMyCollectionSummaryQueryReply
        {
            OwnedProducts = 1, WishlistProducts = 2, OwnedTools = 3, WishlistTools = 4, TotalSpent = 5m,
            Brands = [new() { Brand = "Rose Atelier", OwnedProducts = 6, WishlistProducts = 7 }],
            OwnedProductsByCategory = new Dictionary<Domain.ProductCategory, int> { [Domain.ProductCategory.SunCare] = 8 },
            OwnedProductsByUsageStatus = new Dictionary<Domain.UsageStatus, int> { [Domain.UsageStatus.Finished] = 9 },
            UseSoon =
            [
                new()
                {
                    Key = Key, Name = "Velvet Lipstick", Brand = "Rose Atelier", Shade = "04 Rosewood", Category = Domain.ProductCategory.Lips,
                    UseBy = new DateOnly(2027, 1, 1)
                }
            ]
        };
        _dispatcher.Reply = reply;

        var response = await new CollectionController(_dispatcher).GetMyCollectionSummary("alice", default);

        IsFilledIn(reply);
        IsFilledIn(reply.UseSoon[0]);
        response.Should().BeEquivalentTo(reply, options => options.ComparingEnumsByName()
            .Excluding(r => r.OwnedProductsByCategory).Excluding(r => r.OwnedProductsByUsageStatus));
        response.OwnedProductsByCategory.Should().Equal(new Dictionary<ProductCategory, int> { [ProductCategory.SunCare] = 8 });
        response.OwnedProductsByUsageStatus.Should().Equal(new Dictionary<UsageStatus, int> { [UsageStatus.Finished] = 9 });
        Sent<GetMyCollectionSummaryQuery>().CollectionKey.Should().Be("alice");
    }

    [Fact]
    public async Task Everything_about_a_finish_is_passed_on()
    {
        var reply = new GetMyFinishesQueryReply { Key = Finish, Name = "Matte", ProductCount = 3 };
        _dispatcher.Reply = new[] { reply };
        var controller = new FinishesController(_dispatcher);

        var response = await controller.GetMyFinishes("alice", default);
        await controller.AddFinish(new AddFinishRequest { Name = "Blurred" }, default);
        await controller.RenameFinish(Finish, new RenameFinishRequest { Name = "Soft matte" }, default);
        await controller.DeleteFinish(Finish, default);

        IsFilledIn(reply);
        response.Should().ContainSingle().Which.Should().BeEquivalentTo(reply);
        Sent<GetMyFinishesQuery>().CollectionKey.Should().Be("alice");
        Sent<AddFinishCommand>().Name.Should().Be("Blurred");
        Sent<RenameFinishCommand>().Should().Be(new RenameFinishCommand { FinishKey = Finish, Name = "Soft matte" });
        Sent<DeleteFinishCommand>().FinishKey.Should().Be(Finish);
    }

    [Fact]
    public async Task Everything_about_a_colour_family_is_passed_on()
    {
        var reply = new GetMyColourFamiliesQueryReply { Key = ColourFamily, Name = "Red", ProductCount = 3 };
        _dispatcher.Reply = new[] { reply };
        var controller = new ColourFamiliesController(_dispatcher);

        var response = await controller.GetMyColourFamilies("alice", default);
        await controller.AddColourFamily(new AddColourFamilyRequest { Name = "Lilac" }, default);
        await controller.RenameColourFamily(ColourFamily, new RenameColourFamilyRequest { Name = "Dark red" }, default);
        await controller.DeleteColourFamily(ColourFamily, default);

        IsFilledIn(reply);
        response.Should().ContainSingle().Which.Should().BeEquivalentTo(reply);
        Sent<GetMyColourFamiliesQuery>().CollectionKey.Should().Be("alice");
        Sent<AddColourFamilyCommand>().Name.Should().Be("Lilac");
        Sent<RenameColourFamilyCommand>().Should().Be(new RenameColourFamilyCommand { ColourFamilyKey = ColourFamily, Name = "Dark red" });
        Sent<DeleteColourFamilyCommand>().ColourFamilyKey.Should().Be(ColourFamily);
    }

    [Fact]
    public async Task Everything_about_a_label_is_passed_on()
    {
        var reply = new GetMyLabelsQueryReply { Key = Label, Name = "Vegan", ProductCount = 3 };
        _dispatcher.Reply = new[] { reply };
        var controller = new LabelsController(_dispatcher);

        var response = await controller.GetMyLabels("alice", default);
        await controller.AddLabel(new AddLabelRequest { Name = "Refillable" }, default);
        await controller.RenameLabel(Label, new RenameLabelRequest { Name = "Cruelty-free" }, default);
        await controller.DeleteLabel(Label, default);

        IsFilledIn(reply);
        response.Should().ContainSingle().Which.Should().BeEquivalentTo(reply);
        Sent<GetMyLabelsQuery>().CollectionKey.Should().Be("alice");
        Sent<AddLabelCommand>().Name.Should().Be("Refillable");
        Sent<RenameLabelCommand>().Should().Be(new RenameLabelCommand { LabelKey = Label, Name = "Cruelty-free" });
        Sent<DeleteLabelCommand>().LabelKey.Should().Be(Label);
    }

    // ---- Helpers ----

    private T Sent<T>() => _dispatcher.Sent.OfType<T>().Should().ContainSingle().Subject;

    /// <summary>
    /// Everything has another value than the one it has by itself: otherwise a detail that is not copied goes unnoticed. Also
    /// fails for a detail that is added later and not here.
    /// </summary>
    private static void IsFilledIn(object item)
    {
        foreach (var property in item.GetType().GetProperties())
        {
            var value = property.GetValue(item);
            var isEmpty = value is null or "" or 0 or 0m or System.Collections.ICollection { Count: 0 }
                || (value.GetType().IsEnum && Convert.ToInt32(value) == 0)
                || (property.Name == "Quantity" && value is 1);
            isEmpty.Should().BeFalse($"{property.Name} has to be filled in to be tested");
        }
    }

    private static FormFile File(byte[] content) => new(new MemoryStream(content), 0, content.Length, "pictures", "picture");

    private sealed class FakeDispatcher : IUseCaseDispatcher
    {
        public List<object> Sent { get; } = [];

        /// <summary>What every query, and every command with a reply, is replied with.</summary>
        public object? Reply { get; set; }

        public Task SendAsync(ICommand command, CancellationToken cancellationToken = default)
        {
            Sent.Add(command);
            return Task.CompletedTask;
        }

        public Task<TReply> SendAsync<TReply>(ICommandInterfaces<TReply> command, CancellationToken cancellationToken = default)
        {
            Sent.Add(command);
            return Task.FromResult((TReply)Reply!);
        }

        public Task<TReply> QueryAsync<TReply>(IQuery<TReply> query, CancellationToken cancellationToken = default)
        {
            Sent.Add(query);
            return Task.FromResult((TReply)Reply!);
        }
    }
}
