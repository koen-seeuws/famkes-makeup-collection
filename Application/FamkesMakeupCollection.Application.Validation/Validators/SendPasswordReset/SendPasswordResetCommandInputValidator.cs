using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.SendPasswordReset;

namespace FamkesMakeupCollection.Application.Validation.Validators.SendPasswordReset;

public sealed class SendPasswordResetCommandInputValidator : CommandInputValidatorBase<SendPasswordResetCommand>
{
    public SendPasswordResetCommandInputValidator()
    {
        RuleFor(c => c.Email).NotEmpty().WithMessage("Enter your email address.");
    }
}
