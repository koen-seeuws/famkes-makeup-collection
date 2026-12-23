using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.StopSharingCollection;

namespace FamkesMakeupCollection.Application.Validation.Validators.StopSharingCollection;

public sealed class StopSharingCollectionCommandInputValidator : CommandInputValidatorBase<StopSharingCollectionCommand>
{
    public StopSharingCollectionCommandInputValidator()
    {
        RuleFor(c => c.UserId).NotEmpty();
    }
}
