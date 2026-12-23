using FamkesMakeupCollection.Application.Abstractions.Commands.AddLabel;

namespace FamkesMakeupCollection.Application.Validation.Validators.AddLabel;

public sealed class AddLabelCommandInputValidator : CommandInputValidatorBase<AddLabelCommand>
{
    public AddLabelCommandInputValidator()
    {
        RuleFor(c => c.Name).LabelName();
    }
}
