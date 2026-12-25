using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangeName;

namespace FamkesMakeupCollection.Application.Validation.Validators.ChangeName;

public sealed class ChangeNameCommandInputValidator : CommandInputValidatorBase<ChangeNameCommand>
{
    public ChangeNameCommandInputValidator()
    {
        RuleFor(c => c.FirstName).RequiredText(ChangeNameCommand.MaxNameLength);
        RuleFor(c => c.LastName).RequiredText(ChangeNameCommand.MaxNameLength);
    }
}
