using System.Text;
using FluentValidation.Results;
using FamkesMakeupCollection.Application.Abstractions.Commands;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddTool;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Application.Abstractions.Commands.UpdateTool;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Application.Validation.Validators.AddTool;
using FamkesMakeupCollection.Application.Validation.Validators.AddProduct;
using FamkesMakeupCollection.Application.Validation.Validators.UpdateTool;
using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using FamkesMakeupCollection.Presentation.Contracts.Products;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;
using Contracts = FamkesMakeupCollection.Presentation.Contracts;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>The owner's own pictures of an item: the rules, where they are stored and which one is shown.</summary>
public class PictureTests
{
    private const string WebPicture = "https://example.com/pictures/lipstick.jpg";

    [Fact]
    public void Pictures_are_kept_in_the_order_they_were_added()
    {
        var product = SomeProduct().AddPicture("image/jpeg").AddPicture("image/png");

        product.Pictures.All.Select(p => p.ContentType).Should().Equal("image/jpeg", "image/png");
        product.Pictures.All.Select(p => p.Key).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Choosing_an_own_picture_keeps_the_web_picture_to_go_back_to()
    {
        var product = (SomeProduct() with { ThumbnailUrl = WebPicture }).AddPicture("image/jpeg");
        var picture = product.Pictures.All[0].Key;
        product.Pictures.ThumbnailKey.Should().BeNull("adding a picture doesn't choose it");

        product = product.SelectThumbnail(picture);

        product.Pictures.ThumbnailKey.Should().Be(picture);
        product.ThumbnailUrl.Should().Be(WebPicture);

        product = product.SelectThumbnail(null);

        product.Pictures.ThumbnailKey.Should().BeNull();
        product.Pictures.All.Should().ContainSingle();
        product.ThumbnailUrl.Should().Be(WebPicture);
    }

    [Fact]
    public void Deleting_the_thumbnail_goes_back_to_the_web_picture()
    {
        var product = (SomeProduct() with { ThumbnailUrl = WebPicture }).AddPicture("image/jpeg").AddPicture("image/jpeg");
        var (kept, deleted) = (product.Pictures.All[0].Key, product.Pictures.All[1].Key);

        product = product.SelectThumbnail(deleted).DeletePictures([deleted]);

        product.Pictures.All.Should().ContainSingle().Which.Key.Should().Be(kept);
        product.Pictures.ThumbnailKey.Should().BeNull();
        product.ThumbnailUrl.Should().Be(WebPicture);
    }

    [Fact]
    public void Deleting_another_picture_keeps_the_thumbnail()
    {
        var tool = SomeTool().AddPicture("image/jpeg").AddPicture("image/jpeg");
        var (thumbnail, other) = (tool.Pictures.All[0].Key, tool.Pictures.All[1].Key);

        tool = tool.SelectThumbnail(thumbnail).DeletePictures([other]);

        tool.Pictures.ThumbnailKey.Should().Be(thumbnail);
    }

    [Fact]
    public void A_picture_of_another_item_cannot_be_chosen_or_deleted()
    {
        var other = SomeProduct("Rose Blush").AddPicture("image/jpeg").Pictures.All[0].Key;
        var mine = SomeProduct().AddPicture("image/jpeg");

        mine.Invoking(p => p.SelectThumbnail(other)).Should().Throw<InvalidOperationException>();
        mine.DeletePictures([other]).Pictures.All.Should().Equal(mine.Pictures.All);
        mine.Pictures.Contains(other).Should().BeFalse();
    }

    [Fact]
    public void An_item_has_a_limited_number_of_pictures()
    {
        var product = Enumerable.Range(0, CollectionItemLimits.MaxPictures).Aggregate(SomeProduct(), (p, _) => p.AddPicture("image/jpeg"));

        product.Invoking(p => p.AddPicture("image/jpeg")).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Editing_an_item_keeps_its_pictures()
    {
        var product = SomeProduct().AddPicture("image/jpeg");
        var picture = product.Pictures.All[0].Key;

        product = product.SelectThumbnail(picture).Update("Satin Lipstick", product.Brand, product.Category);

        product.Name.Should().Be("Satin Lipstick");
        product.Pictures.ThumbnailKey.Should().Be(picture);
    }

    [Theory]
    [InlineData(CollectionItemType.Product, "products")]
    [InlineData(CollectionItemType.Tool, "tools")]
    public void Pictures_are_stored_per_collection_kind_and_item(CollectionItemType itemType, string folder)
    {
        var item = Guid.Parse("11111111-aaaa-4111-8111-111111111111");
        var picture = Guid.Parse("22222222-bbbb-4222-8222-222222222222");

        new PictureLocation("3F2504E0-4F89-41D3-9A0C-0305E82C3301", itemType, item, picture).Path.Should().Be(
            $"3f2504e0-4f89-41d3-9a0c-0305e82c3301/{folder}/11111111-aaaa-4111-8111-111111111111/22222222-bbbb-4222-8222-222222222222");
        new PictureFolder("3F2504E0-4F89-41D3-9A0C-0305E82C3301", itemType, item).Path.Should().Be(
            $"3f2504e0-4f89-41d3-9a0c-0305e82c3301/{folder}/11111111-aaaa-4111-8111-111111111111");
    }

    [Theory]
    [InlineData("..")]
    [InlineData("../someone-else")]
    [InlineData(@"..\someone-else")]
    [InlineData("/etc")]
    public void A_collection_id_cannot_point_outside_its_own_folder(string collectionId)
    {
        var folder = new PictureLocation(collectionId, CollectionItemType.Product, Guid.NewGuid(), Guid.NewGuid()).Path.Split('/');

        folder.Should().HaveCount(4);
        folder[0].Should().NotContainAny(".", @"\").And.NotBeEmpty();
    }

    [Fact]
    public void Pictures_are_recognised_by_their_content()
    {
        PictureFormat.ContentTypeOf(PictureSamples.Jpeg).Should().Be("image/jpeg");
        PictureFormat.ContentTypeOf(PictureSamples.Png).Should().Be("image/png");
        PictureFormat.ContentTypeOf("RIFF\u0001\u0002\u0003\u0004WEBPVP8 "u8).Should().Be("image/webp");

        PictureFormat.ContentTypeOf([]).Should().BeNull();
        PictureFormat.ContentTypeOf("RIFF\u0001\u0002\u0003\u0004WAVE"u8).Should().BeNull();
        PictureFormat.ContentTypeOf("GIF89a"u8).Should().BeNull();
        PictureFormat.ContentTypeOf("<svg xmlns=\"http://www.w3.org/2000/svg\"/>"u8).Should().BeNull();
        PictureFormat.ContentTypeOf("<!DOCTYPE html>"u8).Should().BeNull();
    }

    [Fact]
    public void Only_a_picture_of_a_reasonable_size_can_be_added()
    {
        ErrorsOf(PictureSamples.Jpeg).Should().BeEmpty();
        ErrorsOf([]).Should().Equal("Choose a picture.");
        ErrorsOf(Encoding.UTF8.GetBytes("<html>")).Should().ContainSingle().Which.Should().Contain("JPEG, PNG or WebP");

        var tooLarge = new byte[CollectionItemLimits.MaxPictureBytes + 1];
        PictureSamples.Jpeg.CopyTo(tooLarge, 0);
        ErrorsOf(tooLarge).Should().Equal("A picture cannot be larger than 10 MB.");

        static IEnumerable<string> ErrorsOf(byte[] content) =>
            Validate(new PictureChanges { Added = [PictureSamples.Jpeg, content] }).Select(e => e.ErrorMessage);
    }

    [Fact]
    public void A_new_picture_chosen_as_thumbnail_has_to_be_there()
    {
        ErrorsWith(new ThumbnailChoice { AddedIndex = 0 }).Should().BeEmpty();
        ErrorsWith(new ThumbnailChoice { PictureKey = Guid.NewGuid() }).Should().BeEmpty();
        ErrorsWith(new ThumbnailChoice()).Should().BeEmpty();

        ErrorsWith(new ThumbnailChoice { AddedIndex = 1 }).Should().ContainSingle();
        ErrorsWith(new ThumbnailChoice { AddedIndex = -1 }).Should().ContainSingle();
        ErrorsWith(new ThumbnailChoice { AddedIndex = 0, PictureKey = Guid.NewGuid() }).Should().ContainSingle();

        static IEnumerable<ValidationFailure> ErrorsWith(ThumbnailChoice thumbnail) =>
            Validate(new PictureChanges { Added = [PictureSamples.Jpeg], Thumbnail = thumbnail });
    }

    [Fact]
    public void A_new_item_follows_the_same_rules_for_its_pictures()
    {
        ErrorsOf([PictureSamples.Jpeg, PictureSamples.Png], thumbnail: 1).Should().BeEmpty();
        ErrorsOf([], thumbnail: null).Should().BeEmpty();

        ErrorsOf([PictureSamples.Jpeg, "<html>"u8.ToArray()], thumbnail: null).Should().Equal("Pictures[1]", "Pictures[1]");
        ErrorsOf([PictureSamples.Jpeg], thumbnail: 1).Should().Equal(Enumerable.Repeat("ThumbnailPictureIndex", 2));
        ErrorsOf([.. Enumerable.Repeat(PictureSamples.Jpeg, CollectionItemLimits.MaxPictures + 1)], thumbnail: null)
            .Should().Equal("Pictures", "Pictures");

        // The properties with an error, of a new product and tool.
        static IEnumerable<string> ErrorsOf(byte[][] pictures, int? thumbnail) => new[]
        {
            new AddProductCommandInputValidator().Validate(new AddProductCommand
            {
                Name = "Velvet Lipstick", Brand = "Rose Atelier", Category = ProductCategory.Lips, Pictures = pictures,
                ThumbnailPictureIndex = thumbnail
            }),
            new AddToolCommandInputValidator().Validate(new AddToolCommand
            {
                Name = "Angled blush brush", Pictures = pictures, ThumbnailPictureIndex = thumbnail
            })
        }.SelectMany(result => result.Errors.Select(e => e.PropertyName));
    }

    private static List<ValidationFailure> Validate(PictureChanges pictures) => new UpdateToolCommandInputValidator()
        .Validate(new UpdateToolCommand { Key = Guid.NewGuid(), Name = "Angled blush brush", Pictures = pictures })
        .Errors;

    [Fact]
    public void The_chosen_picture_is_shown_and_otherwise_the_web_picture()
    {
        var picture = Guid.NewGuid();

        var web = Pictures(WebPicture, [picture], chosen: null);
        web.ThumbnailUrl.Should().Be(WebPicture);
        web.ShownKey.Should().BeNull();

        var own = Pictures(WebPicture, [Guid.NewGuid(), picture], chosen: picture);
        own.ThumbnailUrl.Should().Be($"api/pictures/Product/{Item}/{picture}");
        own.ShownKey.Should().Be(picture);
    }

    [Fact]
    public void Without_a_thumbnail_url_the_first_own_picture_is_shown()
    {
        var first = Guid.NewGuid();

        Pictures(null, [first, Guid.NewGuid()], chosen: null).ShownKey.Should().Be(first);
        Pictures(null, [], chosen: null).ThumbnailUrl.Should().BeNull();
    }

    [Fact]
    public void The_web_picture_comes_before_the_own_ones()
    {
        Guid first = Guid.NewGuid(), second = Guid.NewGuid();

        var pictures = Pictures(WebPicture, [first, second], chosen: second);

        pictures.All.Select(p => (p.Key, p.Url, p.Source, p.Name)).Should().Equal(
            (null, WebPicture, "Web", "the Web picture"),
            (first, pictures.UrlOf(first), "Own photo", "own picture 1"),
            (second, pictures.UrlOf(second), "Own photo", "own picture 2"));
    }

    [Fact]
    public void Without_a_thumbnail_url_there_are_only_own_pictures()
    {
        var key = Guid.NewGuid();

        Pictures(null, [key], chosen: null).All.Select(p => p.Key).Should().Equal(key);
        Pictures(" ", [], chosen: null).All.Should().BeEmpty();
    }

    private static readonly Guid Item = Guid.NewGuid();

    private static ItemPicturesModel Pictures(string? url, IReadOnlyList<Guid> keys, Guid? chosen) =>
        ItemPicturesModel.From(new GetMyProductsResponse
        {
            Key = Item,
            Name = "Velvet Lipstick",
            Brand = "Rose Atelier",
            Category = Contracts.ProductCategory.Lips,
            ThumbnailUrl = url,
            PictureKeys = keys,
            ThumbnailPictureKey = chosen
        });
}

/// <summary>The smallest content that is recognised as a picture.</summary>
internal static class PictureSamples
{
    public static byte[] Jpeg => [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];
    public static byte[] Png => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 5, 6, 7, 8];
}
