using FamkesMakeupCollection.Application.Abstractions.Commands.DeleteLabel;

namespace FamkesMakeupCollection.Application.Validation.Validators.DeleteLabel;

public sealed class DeleteLabelCommandInputValidator : CommandInputValidatorBase<DeleteLabelCommand>
{
    public DeleteLabelCommandInputValidator()
    {
        RuleFor(c => c.LabelKey).LabelKey();
    }
}
