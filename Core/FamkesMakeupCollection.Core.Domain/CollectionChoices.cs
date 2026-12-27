using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Core.Domain;

/// <summary>What can be done with every kind of <see cref="CollectionChoice"/>. A kind is what users call it, e.g. "label".</summary>
internal static class CollectionChoices
{
    public static ImmutableList<TChoice> AddChoice<TChoice>(this ImmutableList<TChoice> choices, TChoice choice, string kind)
        where TChoice : CollectionChoice =>
        choices.Add(choice with { Name = choices.ValidName(choice.Name, choice.Key, kind) });

    public static ImmutableList<TChoice> RenameChoice<TChoice>(this ImmutableList<TChoice> choices, Guid key, string name, string kind)
        where TChoice : CollectionChoice
    {
        var index = choices.IndexOfChoice(key, kind);

        return choices.SetItem(index, choices[index] with { Name = choices.ValidName(name, key, kind) });
    }

    public static ImmutableList<TChoice> DeleteChoice<TChoice>(this ImmutableList<TChoice> choices, Guid key, string kind)
        where TChoice : CollectionChoice =>
        choices.RemoveAt(choices.IndexOfChoice(key, kind));

    /// <summary>
    /// The key of something a collection starts with. It is always the same one, so it can be chosen before the collection is
    /// stored, which only happens once something is in it.
    /// </summary>
    public static Guid StarterKey(string collectionKey, string kind, string name) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes($"{collectionKey.ToUpperInvariant()}/{kind}/{name}")).AsSpan(0, 16));

    /// <param name="name">What it will be called.</param>
    /// <param name="key">The one that gets the name.</param>
    private static string ValidName<TChoice>(this ImmutableList<TChoice> choices, string name, Guid key, string kind)
        where TChoice : CollectionChoice
    {
        var normalised = ItemValidation.Required(name, "name", CollectionItemLimits.MaxShortTextLength);

        return choices.Find(c => c.Key != key && string.Equals(c.Name, normalised, StringComparison.OrdinalIgnoreCase)) is { } same
            ? throw new InvalidOperationException($"There already is a {kind} '{same.Name}'.")
            : normalised;
    }

    private static int IndexOfChoice<TChoice>(this ImmutableList<TChoice> choices, Guid key, string kind) where TChoice : CollectionChoice
    {
        var index = choices.FindIndex(c => c.Key == key);

        if (index < 0)
            throw new KeyNotFoundException($"This {kind} no longer exists.");

        return index;
    }
}
