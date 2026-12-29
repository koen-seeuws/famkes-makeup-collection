namespace FamkesMakeupCollection.Application.Abstractions.Commands.ChangePreferences;

/// <summary>Changes how the app works for the signed-in user.</summary>
public record ChangePreferencesCommand : ICommand
{
    /// <summary>Whether every word in the name of an item starts with a capital letter when they fill it in.</summary>
    public required bool CapitaliseNames { get; init; }
}
