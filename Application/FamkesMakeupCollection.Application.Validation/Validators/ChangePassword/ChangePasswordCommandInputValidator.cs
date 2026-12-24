using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangePassword;

namespace FamkesMakeupCollection.Application.Validation.Validators.ChangePassword;

public sealed class ChangePasswordCommandInputValidator : CommandInputValidatorBase<ChangePasswordCommand>
{
    public ChangePasswordCommandInputValidator()
    {
        RuleFor(c => c.CurrentPassword).NotEmpty().WithMessage("Enter your current password.");
        RuleFor(c => c.NewPassword).NotEmpty().WithMessage("Choose a password.");
    }
}
