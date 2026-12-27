namespace FamkesMakeupCollection.Core.Domain;

public partial record MakeupCollection
{
    /// <summary>The collection of somebody who has none stored yet: it only is once something is in it, or once it is shared.</summary>
    public static MakeupCollection New(string key) => new()
    {
        Key = key,
        ColourFamilies = ColourFamily.Starters(key),
        Finishes = CollectionFinish.Starters(key)
    };
}
