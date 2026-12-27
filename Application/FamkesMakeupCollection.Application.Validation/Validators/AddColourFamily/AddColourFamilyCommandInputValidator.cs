using FamkesMakeupCollection.Application.Abstractions.Commands.AddColourFamily;

namespace FamkesMakeupCollection.Application.Validation.Validators.AddColourFamily;

public sealed class AddColourFamilyCommandInputValidator : CommandInputValidatorBase<AddColourFamilyCommand>
{
    public AddColourFamilyCommandInputValidator()
    {
        RuleFor(c => c.Name).ColourFamilyName();
    }
}
