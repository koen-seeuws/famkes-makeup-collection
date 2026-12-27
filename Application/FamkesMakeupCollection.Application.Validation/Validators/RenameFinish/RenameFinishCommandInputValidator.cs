using FamkesMakeupCollection.Application.Abstractions.Commands.RenameFinish;

namespace FamkesMakeupCollection.Application.Validation.Validators.RenameFinish;

public sealed class RenameFinishCommandInputValidator : CommandInputValidatorBase<RenameFinishCommand>
{
    public RenameFinishCommandInputValidator()
    {
        RuleFor(c => c.FinishKey).FinishKey();
        RuleFor(c => c.Name).FinishName();
    }
}
