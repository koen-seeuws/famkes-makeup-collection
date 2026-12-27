using FamkesMakeupCollection.Application.Abstractions.Commands.AddFinish;

namespace FamkesMakeupCollection.Application.Validation.Validators.AddFinish;

public sealed class AddFinishCommandInputValidator : CommandInputValidatorBase<AddFinishCommand>
{
    public AddFinishCommandInputValidator()
    {
        RuleFor(c => c.Name).FinishName();
    }
}
