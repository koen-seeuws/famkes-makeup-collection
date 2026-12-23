using System.Collections.Concurrent;
using System.Net;
using System.Xml.Linq;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Infrastructure.AzureBlobStorage;
using FamkesMakeupCollection.Infrastructure.DiskStorage;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Both picture storages: a folder on disk, and Azure Blob Storage (against a stand-in for its REST API).</summary>
public sealed class PictureStorageTests : IDisposable
{
    // The storage emulator's public, well-known development account; it exists on nobody's Azure.
    private const string ConnectionString = "UseDevelopmentStorage=true";

    private readonly string _folder = Path.Combine(Directory.CreateTempSubdirectory("famkes-pictures-").FullName, "not", "there-yet");
    private readonly FakeBlobApi _blobApi = new();

    public static TheoryData<string> Storages => new("disk", "azure");

    public void Dispose() => Directory.Delete(Path.GetFullPath(Path.Combine(_folder, "..", "..")), recursive: true);

    [Theory]
    [MemberData(nameof(Storages))]
    public async Task A_stored_picture_can_be_read_and_deleted(string kind)
    {
        var storage = Storage(kind);
        var location = NewLocation();

        await UploadAsync(storage, location, PictureSamples.Jpeg);
        (await ReadAsync(storage, location)).Should().Equal(PictureSamples.Jpeg);

        await storage.DeleteAsync(location);
        (await ReadAsync(storage, location)).Should().BeNull();
    }

    [Theory]
    [MemberData(nameof(Storages))]
    public async Task A_picture_that_is_not_there_is_no_problem(string kind)
    {
        var storage = Storage(kind);

        (await ReadAsync(storage, NewLocation())).Should().BeNull();
        await storage.Awaiting(s => s.DeleteAsync(NewLocation())).Should().NotThrowAsync();
        await storage.Awaiting(s => s.DeleteFolderAsync(FolderOf(NewLocation()))).Should().NotThrowAsync();

        // Neither when there are pictures, but none of that item.
        await UploadAsync(storage, NewLocation(), PictureSamples.Jpeg);
        await storage.Awaiting(s => s.DeleteFolderAsync(FolderOf(NewLocation()))).Should().NotThrowAsync();
    }

    [Theory]
    [MemberData(nameof(Storages))]
    public async Task Deleting_a_picture_leaves_the_others_of_the_item(string kind)
    {
        var storage = Storage(kind);
        var kept = NewLocation();
        var deleted = kept with { PictureKey = Guid.NewGuid() };
        await UploadAsync(storage, kept, PictureSamples.Jpeg);
        await UploadAsync(storage, deleted, PictureSamples.Png);

        await storage.DeleteAsync(deleted);

        (await ReadAsync(storage, kept)).Should().Equal(PictureSamples.Jpeg);
        (await ReadAsync(storage, deleted)).Should().BeNull();
    }

    [Theory]
    [MemberData(nameof(Storages))]
    public async Task Deleting_the_folder_of_an_item_deletes_all_its_pictures_and_no_others(string kind)
    {
        var storage = Storage(kind);
        var first = NewLocation();
        var second = first with { PictureKey = Guid.NewGuid() };
        PictureLocation[] others =
        [
            first with { ItemKey = Guid.NewGuid() },
            first with { ItemType = CollectionItemType.Tool },
            first with { CollectionId = Guid.NewGuid().ToString() }
        ];
        foreach (var location in (PictureLocation[])[first, second, .. others])
            await UploadAsync(storage, location, PictureSamples.Jpeg);

        await storage.DeleteFolderAsync(FolderOf(first));

        (await ReadAsync(storage, first)).Should().BeNull();
        (await ReadAsync(storage, second)).Should().BeNull();
        foreach (var other in others)
            (await ReadAsync(storage, other)).Should().Equal(PictureSamples.Jpeg);
    }

    [Fact]
    public async Task On_disk_a_picture_is_a_file_at_its_path()
    {
        var location = NewLocation();
        var file = Path.Combine([_folder, .. location.Path.Split('/')]);

        await UploadAsync(Disk(), location, PictureSamples.Png);
        (await File.ReadAllBytesAsync(file)).Should().Equal(PictureSamples.Png);

        await Disk().DeleteAsync(location);
        Directory.Exists(Path.GetDirectoryName(file)).Should().BeFalse("the item has no pictures anymore");
        Directory.Exists(_folder).Should().BeTrue();
    }

    [Fact]
    public async Task On_disk_the_folder_of_an_item_is_deleted_itself_too()
    {
        var location = NewLocation();
        var folder = Path.Combine([_folder, .. FolderOf(location).Path.Split('/')]);
        await UploadAsync(Disk(), location, PictureSamples.Png);
        await File.WriteAllTextAsync(Path.Combine(folder, ".DS_Store"), "not a picture");

        await Disk().DeleteFolderAsync(FolderOf(location));

        Directory.Exists(folder).Should().BeFalse();
        Directory.Exists(Path.GetDirectoryName(folder)).Should().BeTrue("that is where the other products are");
    }

    [Fact]
    public async Task On_disk_a_folder_that_cannot_be_deleted_is_reported()
    {
        if (OperatingSystem.IsWindows())
            return; // It has no such file modes.

        var location = NewLocation();
        var folder = Path.Combine([_folder, .. FolderOf(location).Path.Split('/')]);
        await UploadAsync(Disk(), location, PictureSamples.Jpeg);
        var mode = File.GetUnixFileMode(folder);
        File.SetUnixFileMode(folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);

        try
        {
            (await Disk().Awaiting(s => s.DeleteFolderAsync(FolderOf(location)))
                .Should().ThrowAsync<PictureStorageUnavailableException>()).Which.Message.Should().NotContain(_folder);
        }
        finally
        {
            File.SetUnixFileMode(folder, mode);
        }

        (await ReadAsync(Disk(), location)).Should().Equal(PictureSamples.Jpeg);
    }

    [Fact]
    public async Task On_disk_a_folder_that_cannot_be_used_is_reported()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_folder)!);
        await File.WriteAllTextAsync(_folder, "a file where the folder should be");

        (await Disk().Awaiting(s => UploadAsync(s, NewLocation(), PictureSamples.Jpeg))
            .Should().ThrowAsync<PictureStorageUnavailableException>()).Which.Message.Should().NotContain(_folder);
    }

    [Fact]
    public async Task On_Azure_a_picture_is_a_blob_at_its_path_with_its_content_type()
    {
        var location = NewLocation();

        await UploadAsync(Azure(), location, PictureSamples.Jpeg);

        _blobApi.CreatedContainers.Should().Equal("pictures");
        _blobApi.PublicAccess.Should().BeFalse();
        var (path, blob) = _blobApi.Blobs.Should().ContainSingle().Subject;
        path.Should().Be($"/devstoreaccount1/pictures/{location.Path}");
        blob.ContentType.Should().Be("image/jpeg");
        blob.Content.Should().Equal(PictureSamples.Jpeg);
    }

    [Fact]
    public async Task On_Azure_the_container_is_created_only_once()
    {
        var storage = Azure();

        await UploadAsync(storage, NewLocation(), PictureSamples.Jpeg);
        await UploadAsync(storage, NewLocation(), PictureSamples.Png);

        _blobApi.CreatedContainers.Should().HaveCount(1);
        _blobApi.Blobs.Should().HaveCount(2);
    }

    [Fact]
    public async Task On_Azure_a_refusal_is_reported()
    {
        _blobApi.Refuse = true;
        var storage = Azure();

        await storage.Awaiting(s => UploadAsync(s, NewLocation(), PictureSamples.Jpeg)).Should().ThrowAsync<PictureStorageUnavailableException>();
        await storage.Awaiting(s => s.DownloadAsync(NewLocation())).Should().ThrowAsync<PictureStorageUnavailableException>();
        await storage.Awaiting(s => s.DeleteAsync(NewLocation())).Should().ThrowAsync<PictureStorageUnavailableException>();
        await storage.Awaiting(s => s.DeleteFolderAsync(FolderOf(NewLocation()))).Should().ThrowAsync<PictureStorageUnavailableException>();
    }

    [Fact]
    public async Task On_Azure_an_unreachable_account_is_reported()
    {
        _blobApi.Unreachable = true;

        await Azure().Awaiting(s => s.DownloadAsync(NewLocation())).Should().ThrowAsync<PictureStorageUnavailableException>();
    }

    [Fact]
    public void A_missing_or_wrong_setting_is_explained()
    {
        Resolve(s => s.AddDiskPictureStorage(Settings("PictureStorage:Disk:Path", "")))
            .Should().Throw<OptionsValidationException>().WithMessage("*'PictureStorage:Disk:Path' is missing*");
        Resolve(s => s.AddAzureBlobPictureStorage(Settings("PictureStorage:AzureBlobStorage:ConnectionString", "")))
            .Should().Throw<OptionsValidationException>().WithMessage("*'PictureStorage:AzureBlobStorage:ConnectionString' is missing*");
        Resolve(s => s.AddAzureBlobPictureStorage(Settings("PictureStorage:AzureBlobStorage:ConnectionString", "Data Source=makeup.db")))
            .Should().Throw<OptionsValidationException>().WithMessage("*not the connection string of an Azure storage account*");

        Resolve(s => s.AddDiskPictureStorage(Settings("PictureStorage:Disk:Path", _folder))).Should().NotThrow();
        Resolve(s => s.AddAzureBlobPictureStorage(Settings("PictureStorage:AzureBlobStorage:ConnectionString", ConnectionString)))
            .Should().NotThrow();
    }

    private static Action Resolve(Action<IServiceCollection> register) => () =>
    {
        var services = new ServiceCollection();
        services.AddLogging();
        register(services);
        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IPictureStorageService>();
    };

    private static IConfiguration Settings(string key, string value) =>
        new ConfigurationBuilder().AddInMemoryCollection([new KeyValuePair<string, string?>(key, value)]).Build();

    private IPictureStorageService Storage(string kind) => kind == "disk" ? Disk() : Azure();

    private DiskPictureStorageService Disk() =>
        new(Options.Create(new DiskStorageOptions { Path = _folder }), NullLogger<DiskPictureStorageService>.Instance);

    private AzureBlobPictureStorageService Azure()
    {
        var options = new BlobClientOptions { Transport = new HttpClientTransport(_blobApi), Retry = { MaxRetries = 0 } };
        return new AzureBlobPictureStorageService(new BlobContainerClient(ConnectionString, "pictures", options),
            NullLogger<AzureBlobPictureStorageService>.Instance);
    }

    private static PictureLocation NewLocation() =>
        new(ItemBuilder.Owner, CollectionItemType.Product, Guid.NewGuid(), Guid.NewGuid());

    private static PictureFolder FolderOf(PictureLocation location) => new(location.CollectionId, location.ItemType, location.ItemKey);

    private static async Task UploadAsync(IPictureStorageService storage, PictureLocation location, byte[] content)
    {
        using var stream = new MemoryStream(content);
        await storage.UploadAsync(location, stream, PictureFormat.ContentTypeOf(content)!);
    }

    private static async Task<byte[]?> ReadAsync(IPictureStorageService storage, PictureLocation location)
    {
        await using var stream = await storage.DownloadAsync(location);
        if (stream is null)
            return null;

        using var content = new MemoryStream();
        await stream.CopyToAsync(content);
        return content.ToArray();
    }

    /// <summary>The few calls of Azure's Blob REST API the storage makes, kept in memory.</summary>
    private sealed class FakeBlobApi : HttpMessageHandler
    {
        public ConcurrentDictionary<string, (string ContentType, byte[] Content)> Blobs { get; } = new();
        public List<string> CreatedContainers { get; } = [];
        public bool PublicAccess { get; private set; }
        public bool Refuse { get; set; }
        public bool Unreachable { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Unreachable)
                throw new HttpRequestException("No such host is known.");
            if (Refuse)
                return Error(HttpStatusCode.Forbidden, "AuthenticationFailed");

            var path = Uri.UnescapeDataString(request.RequestUri!.AbsolutePath);
            if (request.RequestUri.Query.Contains("comp=list"))
                return CreatedContainers.Count == 0 ? Error(HttpStatusCode.NotFound, "ContainerNotFound") : List(path, request.RequestUri.Query);

            if (request.RequestUri.Query.Contains("restype=container"))
            {
                CreatedContainers.Add(path.Split('/')[^1]);
                PublicAccess = request.Headers.Contains("x-ms-blob-public-access");
                return Reply(HttpStatusCode.Created);
            }

            if (CreatedContainers.Count == 0)
                return Error(HttpStatusCode.NotFound, "ContainerNotFound");

            if (request.Method == HttpMethod.Put)
            {
                Blobs[path] = (request.Headers.GetValues("x-ms-blob-content-type").Single(),
                    await request.Content!.ReadAsByteArrayAsync(cancellationToken));
                return Reply(HttpStatusCode.Created);
            }

            if (!Blobs.TryGetValue(path, out var blob))
                return Error(HttpStatusCode.NotFound, "BlobNotFound");

            if (request.Method == HttpMethod.Delete)
            {
                Blobs.TryRemove(path, out _);
                return Reply(HttpStatusCode.Accepted);
            }

            var reply = Reply(HttpStatusCode.OK);
            reply.Content = new ByteArrayContent(blob.Content);
            return reply;
        }

        /// <summary>The names of the blobs in a container that start with the asked prefix, all on one page.</summary>
        private HttpResponseMessage List(string container, string query)
        {
            var prefix = query.TrimStart('?').Split('&').Single(p => p.StartsWith("prefix="))["prefix=".Length..];
            var names = Blobs.Keys.Select(path => path[$"{container}/".Length..]).Where(name => name.StartsWith(Uri.UnescapeDataString(prefix)));

            var reply = Reply(HttpStatusCode.OK);
            reply.Content = new StringContent(new XElement("EnumerationResults",
                new XElement("Blobs", names.Select(name => new XElement("Blob", new XElement("Name", name), new XElement("Properties")))),
                new XElement("NextMarker")).ToString(), null, "application/xml");
            return reply;
        }

        private static HttpResponseMessage Reply(HttpStatusCode status)
        {
            var reply = new HttpResponseMessage(status) { Content = new ByteArrayContent([]) };
            reply.Headers.TryAddWithoutValidation("ETag", "\"1\"");
            reply.Content.Headers.LastModified = DateTimeOffset.UnixEpoch;
            return reply;
        }

        private static HttpResponseMessage Error(HttpStatusCode status, string code)
        {
            var reply = Reply(status);
            reply.Headers.Add("x-ms-error-code", code);
            return reply;
        }
    }
}
