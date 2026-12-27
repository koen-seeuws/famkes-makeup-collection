using FamkesMakeupCollection.Core.Domain;
using FamkesMakeupCollection.Core.Domain.Abstractions;
using FamkesMakeupCollection.Presentation.BlazorWasm.Models;
using static FamkesMakeupCollection.Tests.UnitTests.ItemBuilder;

namespace FamkesMakeupCollection.Tests.UnitTests;

/// <summary>Who may do what with a collection, and its labels.</summary>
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

    // ---- Labels ----

    [Fact]
    public void Labels_can_be_added_renamed_and_deleted()
    {
        var added = Collection.AddLabel("  Vegan ").AddLabel("Holy grail");
        added.Labels.Select(l => l.Name).Should().Equal("Vegan", "Holy grail");

        var renamed = added.RenameLabel(added.Labels[0].Key, " Cruelty-free ");
        renamed.Labels.Should().Equal(added.Labels[0] with { Name = "Cruelty-free" }, added.Labels[1]);

        renamed.DeleteLabel(added.Labels[0].Key).Labels.Should().Equal(added.Labels[1]);
    }

    [Fact]
    public void Two_labels_cannot_have_the_same_name()
    {
        var collection = Collection.AddLabel("Vegan").AddLabel("Holy grail");
        var (vegan, holyGrail) = (collection.Labels[0].Key, collection.Labels[1].Key);

        collection.Invoking(c => c.AddLabel(" VEGAN ")).Should().Throw<InvalidOperationException>().WithMessage("There already is a label 'Vegan'.");
        collection.Invoking(c => c.RenameLabel(holyGrail, "vegan")).Should().Throw<InvalidOperationException>();
        collection.RenameLabel(vegan, "VEGAN").Labels[0].Name.Should().Be("VEGAN", "it is the same label");
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("Ve\0gan")]
    public void A_label_needs_a_name(string name)
    {
        var collection = Collection.AddLabel("Vegan");

        collection.Invoking(c => c.AddLabel(name)).Should().Throw<ArgumentException>().WithParameterName("name");
        collection.Invoking(c => c.RenameLabel(c.Labels[0].Key, name)).Should().Throw<ArgumentException>().WithParameterName("name");
    }

    [Fact]
    public void A_label_has_a_name_of_a_limited_length()
    {
        var longest = new string('x', CollectionItemLimits.MaxShortTextLength);

        Collection.AddLabel(longest).Labels.Single().Name.Should().Be(longest);
        Collection.Invoking(c => c.AddLabel(longest + "x")).Should().Throw<ArgumentException>().WithParameterName("name");
    }

    [Fact]
    public void A_label_that_is_not_there_cannot_be_changed()
    {
        Collection.Invoking(c => c.RenameLabel(Guid.NewGuid(), "Vegan")).Should().Throw<KeyNotFoundException>().WithMessage("This label no longer exists.");
        Collection.Invoking(c => c.DeleteLabel(Guid.NewGuid())).Should().Throw<KeyNotFoundException>();
    }

    // ---- Finishes ----

    [Fact]
    public void A_collection_starts_with_finishes_that_are_always_the_same_ones()
    {
        var collection = MakeupCollection.New(Owner);

        collection.Finishes.Select(f => f.Name).Should().Equal(CollectionFinish.StarterNames).And.Equal(KnownFinishes.Names);
        collection.Finishes.Should().Equal(MakeupCollection.New(Owner.ToUpperInvariant()).Finishes, "account ids are the same in upper and lower case");
        collection.Finishes.Select(f => f.Key).Should().OnlyHaveUniqueItems().And.NotIntersectWith(MakeupCollection.New(Friend).Finishes.Select(f => f.Key));
    }

    [Fact]
    public void Finishes_can_be_added_renamed_and_deleted()
    {
        var added = Collection.AddFinish("  Matte ").AddFinish("Blurred");
        added.Invoking(c => c.AddFinish("matte")).Should().Throw<InvalidOperationException>().WithMessage("There already is a finish 'Matte'.");

        var renamed = added.RenameFinish(added.Finishes[0].Key, "Flat");
        renamed.Finishes.Select(f => f.Name).Should().Equal("Flat", "Blurred");

        renamed.DeleteFinish(added.Finishes[0].Key).Finishes.Should().Equal(added.Finishes[1]);
        renamed.Invoking(c => c.DeleteFinish(Guid.NewGuid())).Should().Throw<KeyNotFoundException>().WithMessage("This finish no longer exists.");
    }

    // ---- Colour families ----

    [Fact]
    public void A_collection_starts_with_colour_families_that_are_always_the_same_ones()
    {
        var collection = MakeupCollection.New(Owner);

        collection.ColourFamilies.Select(f => f.Name).Should().Equal(ColourFamily.StarterNames).And.Equal(KnownColourFamilies.Names);
        collection.ColourFamilies.Should().Equal(MakeupCollection.New(Owner.ToUpperInvariant()).ColourFamilies, "account ids are the same in upper and lower case");
        collection.ColourFamilies.Select(f => f.Key).Should().OnlyHaveUniqueItems()
            .And.NotIntersectWith(MakeupCollection.New(Friend).ColourFamilies.Select(f => f.Key));
    }

    [Fact]
    public void Colour_families_can_be_added_renamed_and_deleted()
    {
        var added = Collection.AddColourFamily("  Red ").AddColourFamily("Lilac");
        added.Invoking(c => c.AddColourFamily("red")).Should().Throw<InvalidOperationException>().WithMessage("There already is a colour family 'Red'.");

        var renamed = added.RenameColourFamily(added.ColourFamilies[0].Key, "Dark red");
        renamed.ColourFamilies.Select(f => f.Name).Should().Equal("Dark red", "Lilac");

        renamed.DeleteColourFamily(added.ColourFamilies[0].Key).ColourFamilies.Should().Equal(added.ColourFamilies[1]);
        renamed.Invoking(c => c.DeleteColourFamily(Guid.NewGuid())).Should().Throw<KeyNotFoundException>()
            .WithMessage("This colour family no longer exists.");
    }
}
