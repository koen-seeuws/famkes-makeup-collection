using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteFinish;

namespace FamkesMakeupCollection.Application.Validation.Validators.DeleteFinish;

public sealed class DeleteFinishCommandInputValidator : CommandInputValidatorBase<DeleteFinishCommand>
{
    public DeleteFinishCommandInputValidator()
    {
        RuleFor(c => c.FinishKey).FinishKey();
    }
}
