using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddProduct;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Validation.Validators.AddProduct;

public sealed class AddProductCommandInputValidator : CommandInputValidatorBase<AddProductCommand>
{
    public AddProductCommandInputValidator()
    {
        RuleFor(c => c.Name).RequiredText(CollectionItemLimits.MaxNameLength);
        RuleFor(c => c.Brand).RequiredText(CollectionItemLimits.MaxShortTextLength);
        RuleFor(c => c.Category).IsInEnum();
        RuleFor(c => c.Type).OptionalText(CollectionItemLimits.MaxShortTextLength);
        RuleFor(c => c.Line).OptionalText(CollectionItemLimits.MaxShortTextLength);
        RuleFor(c => c.Shade).OptionalText(CollectionItemLimits.MaxShortTextLength);
        RuleFor(c => c.Finish).IsInEnum();
        RuleFor(c => c.Edition).OptionalText(CollectionItemLimits.MaxShortTextLength);
        RuleFor(c => c.Size).OptionalText(CollectionItemLimits.MaxShortTextLength);
        RuleFor(c => c.LabelKeys).LabelKeys();
        RuleFor(c => c.Barcode).OptionalBarcode();
        RuleFor(c => c.Quantity).Quantity();
        RuleFor(c => c.Status).IsInEnum();
        RuleFor(c => c.UsageStatus).IsInEnum();
        RuleFor(c => c.OpenedOn).OpeningDay();
        RuleFor(c => c.PeriodAfterOpeningMonths).PeriodAfterOpening();
        RuleFor(c => c.RetailPrice).Price();
        RuleFor(c => c.PurchasePrice).Price();
        RuleFor(c => c.PurchaseOrigin).IsInEnum();
        RuleFor(c => c.Notes).OptionalText(CollectionItemLimits.MaxNotesLength);
        RuleFor(c => c.ThumbnailUrl).OptionalHttpUrl();
        RuleFor(c => c.Pictures).PictureCount();
        RuleForEach(c => c.Pictures).Picture();
        RuleFor(c => c.ThumbnailPictureIndex).PictureIndex(c => c.Pictures);
    }
}
