using FamkesMakeupCollection.Application.Abstractions.Commands.RenameColourFamily;

namespace FamkesMakeupCollection.Application.Validation.Validators.RenameColourFamily;

public sealed class RenameColourFamilyCommandInputValidator : CommandInputValidatorBase<RenameColourFamilyCommand>
{
    public RenameColourFamilyCommandInputValidator()
    {
        RuleFor(c => c.ColourFamilyKey).ColourFamilyKey();
        RuleFor(c => c.Name).ColourFamilyName();
    }
}
