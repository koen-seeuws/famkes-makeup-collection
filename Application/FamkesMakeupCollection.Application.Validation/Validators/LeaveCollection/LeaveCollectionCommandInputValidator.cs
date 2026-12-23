using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.LeaveCollection;

namespace FamkesMakeupCollection.Application.Validation.Validators.LeaveCollection;

public sealed class LeaveCollectionCommandInputValidator : CommandInputValidatorBase<LeaveCollectionCommand>
{
    public LeaveCollectionCommandInputValidator()
    {
        RuleFor(c => c.CollectionKey).NotEmpty();
    }
}
