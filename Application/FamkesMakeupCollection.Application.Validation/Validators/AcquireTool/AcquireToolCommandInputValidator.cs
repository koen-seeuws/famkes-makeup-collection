using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireTool;

namespace FamkesMakeupCollection.Application.Validation.Validators.AcquireTool;

public sealed class AcquireToolCommandInputValidator : CommandInputValidatorBase<AcquireToolCommand>
{
    public AcquireToolCommandInputValidator()
    {
        RuleFor(c => c.Key).ItemKey();
        RuleFor(c => c.PurchaseDate).NotEmpty().WithMessage("Enter the purchase date.");
        RuleFor(c => c.PurchasePrice).Price();
        RuleFor(c => c.PurchaseOrigin).IsInEnum();
    }
}
