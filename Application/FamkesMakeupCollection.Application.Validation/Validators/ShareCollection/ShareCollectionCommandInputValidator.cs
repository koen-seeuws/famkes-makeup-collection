using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.ShareCollection;

namespace FamkesMakeupCollection.Application.Validation.Validators.ShareCollection;

public sealed class ShareCollectionCommandInputValidator : CommandInputValidatorBase<ShareCollectionCommand>
{
    public ShareCollectionCommandInputValidator()
    {
        RuleFor(c => c.Email)
            .NotEmpty().WithMessage("Enter their email address.")
            .EmailAddress().WithMessage("Enter a valid email address.");
        RuleFor(c => c.Role).MemberRole();
    }
}
