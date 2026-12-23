using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Who may do what with a collection.</summary>
public sealed class MakeupCollectionTests
{
    private const string Friend = "friend-id";
    private const string Stranger = "stranger-id";

    private static readonly MakeupCollection Collection = new() { Key = Owner };

    [Theory]
    [InlineData(CollectionRole.Viewer)]
    [InlineData(CollectionRole.Editor)]
    public void Sharing_gives_somebody_a_role(CollectionRole role)
    {
        var shared = Collection.Share(Friend, role);

        shared.RoleOf(Friend).Should().Be(role);
        shared.RoleOf(Friend.ToUpperInvariant()).Should().Be(role, "account ids are the same in upper and lower case");
        shared.RoleOf(Owner).Should().Be(CollectionRole.Owner);
        shared.RoleOf(Owner.ToUpperInvariant()).Should().Be(CollectionRole.Owner);
        shared.RoleOf(Stranger).Should().BeNull();
    }

    [Fact]
    public void Sharing_twice_is_refused_instead_of_changing_the_role()
    {
        var shared = Collection.Share(Friend, CollectionRole.Viewer);

        shared.Invoking(c => c.Share(Friend.ToUpperInvariant(), CollectionRole.Editor)).Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void The_owner_cannot_be_a_member()
    {
        Collection.Invoking(c => c.Share(Owner.ToUpperInvariant(), CollectionRole.Viewer)).Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData(CollectionRole.Owner)]
    [InlineData((CollectionRole)99)]
    public void Nobody_else_can_become_the_owner(CollectionRole role)
    {
        var shared = Collection.Share(Friend, CollectionRole.Viewer);

        Collection.Invoking(c => c.Share(Friend, role)).Should().Throw<ArgumentException>();
        shared.Invoking(c => c.ChangeRole(Friend, role)).Should().Throw<ArgumentException>();
    }

    [Fact]
    public void A_role_can_be_changed()
    {
        var shared = Collection.Share(Friend, CollectionRole.Viewer).Share("other-id", CollectionRole.Viewer);

        var changed = shared.ChangeRole(Friend.ToUpperInvariant(), CollectionRole.Editor);

        changed.Members.Select(m => (m.UserId, m.Role)).Should()
            .Equal((Friend, CollectionRole.Editor), ("other-id", CollectionRole.Viewer));
    }

    [Fact]
    public void Somebody_who_is_removed_has_no_role()
    {
        var shared = Collection.Share(Friend, CollectionRole.Viewer).Share("other-id", CollectionRole.Viewer);

        shared.RemoveMember(Friend.ToUpperInvariant()).Members.Should().ContainSingle(m => m.UserId == "other-id");
    }

    [Fact]
    public void Somebody_it_is_not_shared_with_cannot_be_changed_or_removed()
    {
        Collection.Invoking(c => c.ChangeRole(Stranger, CollectionRole.Editor)).Should().Throw<KeyNotFoundException>();
        Collection.Invoking(c => c.RemoveMember(Stranger)).Should().Throw<KeyNotFoundException>();
        Collection.Invoking(c => c.RemoveMember(Owner)).Should().Throw<KeyNotFoundException>();
    }
}
