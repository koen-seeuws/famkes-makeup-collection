using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.ChangeMemberRole;

namespace FamkesMakeupCollection.Application.Validation.Validators.ChangeMemberRole;

public sealed class ChangeMemberRoleCommandInputValidator : CommandInputValidatorBase<ChangeMemberRoleCommand>
{
    public ChangeMemberRoleCommandInputValidator()
    {
        RuleFor(c => c.UserId).NotEmpty();
        RuleFor(c => c.Role).MemberRole();
    }
}
