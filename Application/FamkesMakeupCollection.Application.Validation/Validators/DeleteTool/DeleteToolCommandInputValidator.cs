using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteTool;

namespace FamkesMakeupCollection.Application.Validation.Validators.DeleteTool;

public sealed class DeleteToolCommandInputValidator : CommandInputValidatorBase<DeleteToolCommand>
{
    public DeleteToolCommandInputValidator()
    {
        RuleFor(c => c.Key).ItemKey();
    }
}
