using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Presentation.Server.Controllers;
using FamkesMakeupCollection.Presentation.Server.Theme;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>The pictures that decorate the app: one's own, or else the built-in ones.</summary>
public sealed class ThemePicturesTests : IDisposable
{
    private static readonly byte[] Gif = "GIF89a and the rest of it"u8.ToArray();
    private static readonly byte[] WebP = "RIFF\u0001\u0002\u0003\u0004WEBPVP8 "u8.ToArray();

    private readonly string _root = Directory.CreateTempSubdirectory("famkes-theme-").FullName;
    private readonly RecordedLogs _logs = new();
    private readonly LoggerFactory _loggers;

    public ThemePicturesTests()
    {
        _loggers = new LoggerFactory([_logs]);
        Directory.CreateDirectory(Folder);
    }

    private string Folder => Path.Combine(_root, "theme");

    public static TheoryData<string> Slots => new(ThemePictures.Slots);

    public void Dispose()
    {
        _loggers.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void There_is_a_picture_for_every_place_in_the_app() =>
        ThemePictures.Slots.Should().Equal("logo", "welcome", "empty", "wishlist", "not-found", "background");

    [Theory]
    [MemberData(nameof(Slots))]
    public void Without_an_own_picture_the_built_in_one_is_shown(string slot)
    {
        foreach (var folder in new[] { Folder, Path.Combine(_root, "not-there"), null, " " })
        {
            var picture = Read(Pictures(folder), slot);

            picture.Should().NotBeNull();
            picture!.Value.ContentType.Should().Be("image/svg+xml");
            Encoding.UTF8.GetString(picture.Value.Content).Should().Contain("<svg").And.NotContain("<script");
        }

        _logs.Entries.Should().BeEmpty();
    }

    [Theory]
    [MemberData(nameof(Slots))]
    public void An_own_picture_is_shown_instead(string slot)
    {
        Save($"{slot}.png", PictureSamples.Png);

        Read(Pictures(Folder), slot).Should().BeEquivalentTo(("image/png", PictureSamples.Png));
    }

    [Theory]
    [InlineData("welcome.png", "image/png")]
    [InlineData("welcome.jpg", "image/jpeg")]
    [InlineData("welcome.jpeg", "image/jpeg")]
    [InlineData("welcome.webp", "image/webp")]
    [InlineData("welcome.gif", "image/gif")]
    public void Every_kind_of_picture_can_be_used(string file, string contentType)
    {
        var content = Sample(contentType);
        Save(file, content);

        Read(Pictures(Folder), "welcome").Should().BeEquivalentTo((contentType, content));
        Read(Pictures(Folder), "empty")!.Value.ContentType.Should().Be("image/svg+xml", "that is another one");
    }

    [Fact]
    public void A_picture_can_be_added_replaced_and_taken_away_while_the_app_runs()
    {
        var pictures = Pictures(Folder);
        Read(pictures, "logo")!.Value.ContentType.Should().Be("image/svg+xml");

        Save("logo.gif", Gif);
        Read(pictures, "logo")!.Value.ContentType.Should().Be("image/gif");

        // The first one in the list of what it can be called.
        Save("logo.png", PictureSamples.Png);
        Read(pictures, "logo")!.Value.ContentType.Should().Be("image/png");

        File.Delete(Path.Combine(Folder, "logo.png"));
        File.Delete(Path.Combine(Folder, "logo.gif"));
        Read(pictures, "logo")!.Value.ContentType.Should().Be("image/svg+xml");
    }

    [Theory]
    [InlineData("welcome.png", "image/jpeg")] // Another kind than its name says.
    [InlineData("welcome.jpg", null)] // A web page.
    [InlineData("welcome.gif", "")] // Nothing at all.
    public void A_file_that_is_not_really_such_a_picture_is_not_shown_and_logged_once(string file, string? contentType)
    {
        Save(file, contentType is null ? "<html><script>alert(1)</script></html>"u8.ToArray() : contentType == "" ? [] : Sample(contentType));
        var pictures = Pictures(Folder);

        Read(pictures, "welcome")!.Value.ContentType.Should().Be("image/svg+xml");
        Read(pictures, "welcome")!.Value.ContentType.Should().Be("image/svg+xml");

        _logs.Entries.Should().ContainSingle().Which.Should().Match<RecordedLogs.Entry>(e =>
            e.Level == LogLevel.Warning && e.Message.Contains(file) && e.Message.Contains("not really of the kind"));

        // Once it is right, being wrong again is news.
        Save(file, Sample(file.EndsWith(".png") ? "image/png" : file.EndsWith(".jpg") ? "image/jpeg" : "image/gif"));
        Read(pictures, "welcome")!.Value.ContentType.Should().NotBe("image/svg+xml");
        Save(file, "<html>"u8.ToArray());
        Read(pictures, "welcome")!.Value.ContentType.Should().Be("image/svg+xml");
        _logs.Entries.Should().HaveCount(2);
    }

    [Fact]
    public void After_a_file_that_is_not_a_picture_the_next_one_is_tried()
    {
        Save("welcome.png", "<html>"u8.ToArray());
        Save("welcome.webp", WebP);

        Read(Pictures(Folder), "welcome").Should().BeEquivalentTo(("image/webp", WebP));
    }

    [Theory]
    [InlineData("secret")]
    [InlineData("../secret")]
    [InlineData("..\\secret")]
    [InlineData("theme/welcome")]
    [InlineData("./welcome")]
    [InlineData("welcome.png")]
    [InlineData("Welcome")]
    [InlineData("welcome ")]
    [InlineData("welcome\0")]
    [InlineData("")]
    public void Nothing_but_the_places_in_the_app_is_ever_looked_up(string slot)
    {
        foreach (var file in new[] { "secret.png", "welcome.png", "Welcome.png", "welcome.png.png" })
        {
            Save(file, PictureSamples.Png);
            File.WriteAllBytes(Path.Combine(_root, file), PictureSamples.Png);
        }

        Pictures(Folder).Open(slot).Should().BeNull();
        new ThemeController(Pictures(Folder)).GetPicture(slot).Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Browsers_ask_every_time_whether_their_picture_is_still_the_one()
    {
        Save("welcome.png", PictureSamples.Png);
        var changed = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(Path.Combine(Folder, "welcome.png"), changed);
        var controller = new ThemeController(Pictures(Folder)) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

        async Task<FileStreamResult> GetAsync()
        {
            var file = controller.GetPicture("welcome").Should().BeOfType<FileStreamResult>().Subject;
            await file.FileStream.DisposeAsync();
            return file;
        }

        var first = await GetAsync();
        first.ContentType.Should().Be("image/png");
        first.LastModified.Should().Be(new DateTimeOffset(changed));
        controller.Response.Headers.CacheControl.ToString().Should().Be("no-cache");
        controller.Response.Headers.XContentTypeOptions.ToString().Should().Be("nosniff");
        (await GetAsync()).EntityTag.Should().Be(first.EntityTag, "nothing changed");

        // Another picture from the same moment, e.g. copied along with its date.
        Save("welcome.png", [.. PictureSamples.Png, 9]);
        File.SetLastWriteTimeUtc(Path.Combine(Folder, "welcome.png"), changed);
        (await GetAsync()).EntityTag.Should().NotBe(first.EntityTag);
    }

    private ThemePictures Pictures(string? folder) =>
        new(Options.Create(new ThemeOptions { PicturesPath = folder }), new Environment(), _loggers.CreateLogger<ThemePictures>());

    private static (string ContentType, byte[] Content)? Read(ThemePictures pictures, string slot)
    {
        if (pictures.Open(slot) is not { } picture)
            return null;

        using var content = new MemoryStream();
        using (picture.Content)
            picture.Content.CopyTo(content);
        picture.Length.Should().Be(content.Length);
        return (picture.ContentType, content.ToArray());
    }

    private void Save(string file, byte[] content) => File.WriteAllBytes(Path.Combine(Folder, file), content);

    private static byte[] Sample(string contentType) => contentType switch
    {
        "image/png" => PictureSamples.Png,
        "image/jpeg" => PictureSamples.Jpeg,
        "image/webp" => WebP,
        "image/gif" => Gif,
        _ => throw new ArgumentOutOfRangeException(nameof(contentType), contentType, "Unknown kind of picture.")
    };

    /// <summary>Has the built-in pictures the server has.</summary>
    private sealed class Environment : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        public IFileProvider WebRootFileProvider { get; set; } = new PhysicalFileProvider(Path.Combine(AppContext.BaseDirectory, "wwwroot"));
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string ApplicationName { get; set; } = "Tests";
        public string EnvironmentName { get; set; } = "Test";
    }
}
