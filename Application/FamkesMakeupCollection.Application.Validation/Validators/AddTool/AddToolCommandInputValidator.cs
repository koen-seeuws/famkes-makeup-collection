using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands.AddTool;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Validation.Validators.AddTool;

public sealed class AddToolCommandInputValidator : CommandInputValidatorBase<AddToolCommand>
{
    public AddToolCommandInputValidator()
    {
        RuleFor(c => c.Name).RequiredText(CollectionItemLimits.MaxNameLength);
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.Brand).OptionalText(CollectionItemLimits.MaxShortTextLength);
        RuleFor(c => c.Model).OptionalText(CollectionItemLimits.MaxShortTextLength);
        RuleFor(c => c.Colour).OptionalText(CollectionItemLimits.MaxShortTextLength);
        RuleFor(c => c.Quantity).Quantity();
        RuleFor(c => c.Condition).IsInEnum();
        RuleFor(c => c.Status).IsInEnum();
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
