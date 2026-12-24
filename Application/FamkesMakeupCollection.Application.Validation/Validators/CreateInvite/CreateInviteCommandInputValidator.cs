using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.CreateInvite;

namespace FamkesMakeupCollection.Application.Validation.Validators.CreateInvite;

public sealed class CreateInviteCommandInputValidator : CommandInputValidatorBase<CreateInviteCommand>
{
    public CreateInviteCommandInputValidator()
    {
        var validityMessage =
            $"An invite must be valid for some time, up to {CreateInviteCommand.MaxValidity.TotalDays} days.";

        RuleFor(c => c.ValidFor)
            .GreaterThan(TimeSpan.Zero).WithMessage(validityMessage)
            .LessThanOrEqualTo(CreateInviteCommand.MaxValidity).WithMessage(validityMessage);
        RuleFor(c => c.Note)
            .OptionalText(CreateInviteCommand.MaxNoteLength)
            .WithMessage($"Keep the note under {CreateInviteCommand.MaxNoteLength} characters.");
        RuleFor(c => c.Email)
            .OptionalText(CreateInviteCommand.MaxEmailLength)
            .WithMessage($"Keep the email address under {CreateInviteCommand.MaxEmailLength} characters.");
        RuleFor(c => c.Email)
            .EmailAddress().WithMessage("Enter a valid email address.")
            .When(c => !string.IsNullOrWhiteSpace(c.Email));
    }
}
