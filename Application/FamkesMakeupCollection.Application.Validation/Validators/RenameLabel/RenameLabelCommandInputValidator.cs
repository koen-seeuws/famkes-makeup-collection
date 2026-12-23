using FamkesMakeupCollection.Application.Abstractions.Commands.RenameLabel;

namespace FamkesMakeupCollection.Application.Validation.Validators.RenameLabel;

public sealed class RenameLabelCommandInputValidator : CommandInputValidatorBase<RenameLabelCommand>
{
    public RenameLabelCommandInputValidator()
    {
        RuleFor(c => c.LabelKey).LabelKey();
        RuleFor(c => c.Name).LabelName();
    }
}
