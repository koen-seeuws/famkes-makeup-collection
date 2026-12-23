using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.RevokeInvite;

namespace FamkesMakeupCollection.Application.Validation.Validators.RevokeInvite;

public sealed class RevokeInviteCommandInputValidator : CommandInputValidatorBase<RevokeInviteCommand>
{
    public RevokeInviteCommandInputValidator()
    {
        RuleFor(c => c.Id).GreaterThan(0).WithMessage("Choose an invite.");
    }
}
