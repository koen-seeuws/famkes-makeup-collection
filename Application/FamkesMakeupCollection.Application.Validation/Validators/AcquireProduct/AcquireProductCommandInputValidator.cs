using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.AcquireProduct;

namespace FamkesMakeupCollection.Application.Validation.Validators.AcquireProduct;

public sealed class AcquireProductCommandInputValidator : CommandInputValidatorBase<AcquireProductCommand>
{
    public AcquireProductCommandInputValidator()
    {
        RuleFor(c => c.Key).ItemKey();
        RuleFor(c => c.PurchaseDate).NotEmpty().WithMessage("Enter the purchase date.");
        RuleFor(c => c.PurchasePrice).Price();
        RuleFor(c => c.PurchaseOrigin).IsInEnum();
    }
}
