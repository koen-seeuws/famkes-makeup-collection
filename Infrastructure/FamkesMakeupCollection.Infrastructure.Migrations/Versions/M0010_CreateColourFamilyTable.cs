using FluentMigrator;

namespace FamkesMakeupCollection.Infrastructure.Migrations.Versions;

/// <summary>
/// The colour families of a collection (see ColourFamily in Infrastructure.EFC). Every collection gets the common ones. Its
/// products have none yet: what they are called doesn't tell their colour.
/// </summary>
[Migration(10, "Create the colour family table")]
public sealed class M0010_CreateColourFamilyTable : ProductChoiceMigration
{
    private static readonly string[] CommonColourFamilies =
    [
        "Red", "Pink", "Fuchsia", "Purple", "Plum", "Burgundy", "Berry", "Coral", "Orange",
        "Peach", "Nude", "Beige", "Brown", "Taupe", "Bronze", "Gold", "Silver", "Yellow",
        "Green", "Turquoise", "Blue", "Grey", "Black", "White", "Clear", "Multicolour"
    ];

    public override void Up()
    {
        CreateChoiceTable("ColourFamilies", CommonColourFamilies);
        AddProductColumn("ColourFamilyId", "ColourFamilies");
    }

    public override void Down()
    {
        DeleteProductColumn("ColourFamilyId");
        Delete.Table("ColourFamilies");
    }
}
