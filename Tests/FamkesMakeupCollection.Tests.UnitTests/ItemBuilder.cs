using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Products and tools that are already in <see cref="Owner"/>'s collection.</summary>
internal static class ItemBuilder
{
    public const string Owner = "collector@example.com";

    public static Product SomeProduct(string name = "Velvet Lipstick", CollectionStatus status = CollectionStatus.Owned) => new()
    {
        Key = Guid.NewGuid(),
        CollectionKey = Owner,
        Name = name,
        Brand = "Rose Atelier",
        Category = ProductCategory.Lips,
        Status = status
    };

    public static Tool SomeTool(string name = "Angled blush brush", CollectionStatus status = CollectionStatus.Owned) => new()
    {
        Key = Guid.NewGuid(),
        CollectionKey = Owner,
        Name = name,
        Brand = "Rose Atelier",
        Status = status
    };
}
