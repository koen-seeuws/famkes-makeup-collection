using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangeEmail;

namespace FamkesMakeupCollection.Application.Validation.Validators.ChangeEmail;

public sealed class ChangeEmailCommandInputValidator : CommandInputValidatorBase<ChangeEmailCommand>
{
    public ChangeEmailCommandInputValidator()
    {
        RuleFor(c => c.Email)
            .NotEmpty().WithMessage("Enter your new email address.")
            .EmailAddress().WithMessage("Enter a valid email address.")
            .Must(email => email.Trim().Length <= ChangeEmailCommand.MaxEmailLength)
            .WithMessage($"Keep the email address under {ChangeEmailCommand.MaxEmailLength} characters.");
        RuleFor(c => c.Password).NotEmpty().WithMessage("Enter your current password.");
    }
}
