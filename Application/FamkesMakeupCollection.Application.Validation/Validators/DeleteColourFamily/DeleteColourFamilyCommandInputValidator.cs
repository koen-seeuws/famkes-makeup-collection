using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteColourFamily;

namespace FamkesMakeupCollection.Application.Validation.Validators.DeleteColourFamily;

public sealed class DeleteColourFamilyCommandInputValidator : CommandInputValidatorBase<DeleteColourFamilyCommand>
{
    public DeleteColourFamilyCommandInputValidator()
    {
        RuleFor(c => c.ColourFamilyKey).ColourFamilyKey();
    }
}
