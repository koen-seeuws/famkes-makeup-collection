using FamkesMakeupCollection.Application.Abstractions.Commands.ChangePreferences;

namespace FamkesMakeupCollection.Application.Validation.Validators.ChangePreferences;

/// <summary>Nothing can be wrong with a preference that is only on or off, but every command needs a validator.</summary>
public sealed class ChangePreferencesCommandInputValidator : CommandInputValidatorBase<ChangePreferencesCommand>;
