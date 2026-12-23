using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.SubmitProductBarcode;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Validation.Validators.SubmitProductBarcode;

public sealed class SubmitProductBarcodeCommandInputValidator : CommandInputValidatorBase<SubmitProductBarcodeCommand>
{
    public SubmitProductBarcodeCommandInputValidator()
    {
        RuleFor(c => c.Barcode).NotEmpty().WithMessage("Enter a barcode.");
        RuleFor(c => c.Barcode).OptionalBarcode();
        RuleFor(c => c.Name).RequiredText(CollectionItemLimits.MaxNameLength);
        RuleFor(c => c.Brand).RequiredText(CollectionItemLimits.MaxShortTextLength);
    }
}
