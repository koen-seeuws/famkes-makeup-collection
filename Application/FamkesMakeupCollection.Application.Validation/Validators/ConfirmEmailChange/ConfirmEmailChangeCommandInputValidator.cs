using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.ConfirmEmailChange;

namespace FamkesMakeupCollection.Application.Validation.Validators.ConfirmEmailChange;

public sealed class ConfirmEmailChangeCommandInputValidator : CommandInputValidatorBase<ConfirmEmailChangeCommand>
{
    public ConfirmEmailChangeCommandInputValidator()
    {
        RuleFor(c => c.Token).NotEmpty().WithMessage("This link is invalid.");
    }
}
