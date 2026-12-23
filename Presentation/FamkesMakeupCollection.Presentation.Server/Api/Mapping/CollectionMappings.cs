using FamkesMakeupCollection.Application.Abstractions.Commands.ChangeMemberRole;
using FamkesMakeupCollection.Application.Abstractions.Commands.ShareCollection;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetCollectionMembers;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollections;
using FamkesMakeupCollection.Application.Abstractions.Queries.GetMyCollectionSummary;
using FamkesMakeupCollection.Presentation.Contracts;
using FamkesMakeupCollection.Presentation.Contracts.Collection;
using Domain = FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Presentation.Server.Api.Mapping;

/// <summary>Turns sharing requests into commands, and what is known about collections into responses.</summary>
internal static class CollectionMappings
{
    public static ShareCollectionCommand ToCommand(this ShareCollectionRequest request) => new()
    {
        Email = request.Email,
        Role = request.Role.Map<Domain.CollectionRole>()
    };

    public static ChangeMemberRoleCommand ToCommand(this ChangeMemberRoleRequest request, string userId) => new()
    {
        UserId = userId,
        Role = request.Role.Map<Domain.CollectionRole>()
    };

    public static GetMyCollectionsResponse ToResponse(this GetMyCollectionsQueryReply collection) => new()
    {
        Key = collection.Key,
        OwnerName = collection.OwnerName,
        Role = collection.Role.Map<CollectionRole>()
    };

    public static GetCollectionMembersResponse ToResponse(this GetCollectionMembersQueryReply member) => new()
    {
        UserId = member.UserId,
        Name = member.Name,
        Email = member.Email,
        Role = member.Role.Map<CollectionRole>()
    };

    public static GetMyCollectionSummaryResponse ToResponse(this GetMyCollectionSummaryQueryReply summary) => new()
    {
        OwnedProducts = summary.OwnedProducts,
        WishlistProducts = summary.WishlistProducts,
        OwnedTools = summary.OwnedTools,
        WishlistTools = summary.WishlistTools,
        TotalSpent = summary.TotalSpent,
        Brands = summary.Brands.Select(x => x.ToResponse()).ToList(),
        OwnedProductsByCategory = summary.OwnedProductsByCategory.ToDictionary(x => x.Key.Map<ProductCategory>(), x => x.Value).AsReadOnly(),
        OwnedProductsByUsageStatus = summary.OwnedProductsByUsageStatus.ToDictionary(x => x.Key.Map<UsageStatus>(), x => x.Value).AsReadOnly(),
        UseSoon = summary.UseSoon.Select(x => x.ToResponse()).ToList()
    };

    public static GetMyCollectionSummaryResponse.BrandResponse ToResponse(this GetMyCollectionSummaryQueryReply.BrandReply brand) => new()
    {
        Brand = brand.Brand,
        OwnedProducts = brand.OwnedProducts,
        WishlistProducts = brand.WishlistProducts
    };

    public static GetMyCollectionSummaryResponse.UseSoonResponse ToResponse(this GetMyCollectionSummaryQueryReply.UseSoonReply product) => new()
    {
        Key = product.Key,
        Name = product.Name,
        Brand = product.Brand,
        Shade = product.Shade,
        Category = product.Category.Map<ProductCategory>(),
        UseBy = product.UseBy
    };
}
