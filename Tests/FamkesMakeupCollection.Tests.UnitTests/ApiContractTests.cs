using System.Reflection;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using Contracts = FamkesMakeupCollection.Presentation.Contracts;
using Domain = FamkesMakeupCollection.Core.Domain.Abstractions;
using Invites = FamkesMakeupCollection.Application.Abstractions.Queries.GetInvites;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>
/// The API contracts copy the domain's enums and limits, so the browser app does not depend on the domain. The server
/// maps enums by name, so the copies must keep the same names.
/// </summary>
public class ApiContractTests
{
    public static TheoryData<Type, Type> EnumPairs => new()
    {
        { typeof(Domain.CollectionItemType), typeof(Contracts.CollectionItemType) },
        { typeof(Domain.CollectionRole), typeof(Contracts.CollectionRole) },
        { typeof(Domain.CollectionStatus), typeof(Contracts.CollectionStatus) },
        { typeof(Domain.ItemCondition), typeof(Contracts.ItemCondition) },
        { typeof(Domain.ProductCategory), typeof(Contracts.ProductCategory) },
        { typeof(Domain.ProductFinish), typeof(Contracts.ProductFinish) },
        { typeof(Domain.PurchaseOrigin), typeof(Contracts.PurchaseOrigin) },
        { typeof(Domain.ToolType), typeof(Contracts.ToolType) },
        { typeof(Domain.UsageStatus), typeof(Contracts.UsageStatus) },
        { typeof(Invites.InviteStatus), typeof(Contracts.Invites.InviteStatus) }
    };

    [Fact]
    public void EveryContractEnum_IsCompared()
    {
        var all = typeof(Contracts.CollectionItemLimits).Assembly.GetExportedTypes().Where(type => type.IsEnum);

        EnumPairs.Select(pair => (Type)pair[1]).Should().BeEquivalentTo(all);
    }

    [Theory]
    [MemberData(nameof(EnumPairs))]
    public void ContractEnum_HasTheSameValuesAsTheDomain(Type domain, Type contract)
    {
        Enum.GetNames(contract).Should().Equal(Enum.GetNames(domain));
    }

    [Fact]
    public void ContractLimits_AreTheSameAsTheDomain()
    {
        static Dictionary<string, object?> Constants(Type type) => type
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral)
            .ToDictionary(field => field.Name, field => field.GetRawConstantValue());

        Constants(typeof(Contracts.CollectionItemLimits)).Should().NotBeEmpty().And.Equal(Constants(typeof(Domain.CollectionItemLimits)));
    }

    [Fact]
    public void ContractInviteLimits_AreTheSameAsTheCommand()
    {
        Contracts.Invites.CreateInviteRequest.MaxNoteLength.Should()
            .Be(Application.Abstractions.Commands.CreateInvite.CreateInviteCommand.MaxNoteLength);
        Contracts.Invites.CreateInviteRequest.MaxEmailLength.Should()
            .Be(Application.Abstractions.Commands.CreateInvite.CreateInviteCommand.MaxEmailLength);
        Contracts.Invites.CreateInviteRequest.MaxValidity.Should()
            .Be(Application.Abstractions.Commands.CreateInvite.CreateInviteCommand.MaxValidity);
    }

    /// <summary>Several fall back to the last name, so a value that is forgotten gets the same one as another.</summary>
    [Fact]
    public void EveryValue_HasItsOwnNameAndDescription()
    {
        Check<Contracts.CollectionRole>();
        Check<Contracts.CollectionStatus>();
        Check<Contracts.ItemCondition>();
        Check<Contracts.ProductCategory>();
        Check<Contracts.ProductFinish>();
        Check<Contracts.PurchaseOrigin>();
        Check<Contracts.ToolType>();
        Check<Contracts.UsageStatus>();

        static void Check<TEnum>() where TEnum : struct, Enum
        {
            Enum.GetValues<TEnum>().Select(DisplayNames.Of).Should().OnlyHaveUniqueItems().And.NotContain(string.Empty);
            Enum.GetValues<TEnum>().Select(DisplayNames.DescriptionOf).Should().OnlyHaveUniqueItems().And.NotContainNulls();
            Enum.GetValues<TEnum>().Select(DisplayNames.IconOf).Should().OnlyHaveUniqueItems().And.NotContainNulls();
        }
    }

    [Fact]
    public void ContractAccountLimits_AreTheSameAsTheCommands()
    {
        Contracts.Account.ChangeNameRequest.MaxNameLength.Should()
            .Be(Application.Abstractions.Commands.ChangeName.ChangeNameCommand.MaxNameLength);
        Contracts.Account.ChangeEmailRequest.MaxEmailLength.Should()
            .Be(Application.Abstractions.Commands.ChangeEmail.ChangeEmailCommand.MaxEmailLength);
        Contracts.Account.ChangeEmailRequest.ConfirmWithin.Should()
            .Be(Application.Abstractions.Commands.ChangeEmail.ChangeEmailCommand.ConfirmWithin);
    }
}
