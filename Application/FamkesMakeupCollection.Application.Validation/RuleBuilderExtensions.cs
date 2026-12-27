using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands;
using FamkesMakeupCollection.Application.Abstractions.Services.Pictures;
using FamkesMakeupCollection.Core.Domain.Abstractions;

namespace FamkesMakeupCollection.Application.Validation;

/// <summary>Rules shared by several commands, matching how the domain normalises (trims) and bounds the values.</summary>
public static class RuleBuilderExtensions
{
    public static IRuleBuilderOptions<T, string> RequiredText<T>(this IRuleBuilder<T, string> ruleBuilder, int maxLength) =>
        ruleBuilder
            .NotEmpty().WithMessage("{PropertyName} is required.")
            .Must(value => value.Trim().Length <= maxLength)
            .WithMessage($"{{PropertyName}} cannot be longer than {maxLength} characters.")
            .Must(CanBeStored)
            .WithMessage("{PropertyName} contains a character that cannot be stored.");

    public static IRuleBuilderOptions<T, string?> OptionalText<T>(this IRuleBuilder<T, string?> ruleBuilder, int maxLength) =>
        ruleBuilder
            .Must(value => value is null || value.Trim().Length <= maxLength)
            .WithMessage($"{{PropertyName}} cannot be longer than {maxLength} characters.")
            .Must(CanBeStored)
            .WithMessage("{PropertyName} contains a character that cannot be stored.");

    /// <summary>Empty, or an absolute http(s) URL, e.g. of a thumbnail image.</summary>
    public static IRuleBuilderOptions<T, string?> OptionalHttpUrl<T>(this IRuleBuilder<T, string?> ruleBuilder) =>
        ruleBuilder
            .OptionalText(CollectionItemLimits.MaxUrlLength)
            .Must(value => string.IsNullOrWhiteSpace(value) || IsHttpUrl(value.Trim()))
            .WithMessage("{PropertyName} must be an absolute http(s) URL.");

    /// <summary>At most <see cref="CollectionItemLimits.MaxLabels"/> different labels.</summary>
    public static IRuleBuilderOptions<T, IReadOnlyList<Guid>> LabelKeys<T>(this IRuleBuilder<T, IReadOnlyList<Guid>> ruleBuilder) =>
        ruleBuilder
            .Must(keys => keys.Distinct().Count() <= CollectionItemLimits.MaxLabels)
            .WithMessage($"A product cannot have more than {CollectionItemLimits.MaxLabels} labels.");

    /// <summary>What a colour family is called.</summary>
    public static IRuleBuilderOptions<T, string> ColourFamilyName<T>(this IRuleBuilder<T, string> ruleBuilder) =>
        ruleBuilder.RequiredText(CollectionItemLimits.MaxShortTextLength);

    /// <summary>The colour family to change.</summary>
    public static IRuleBuilderOptions<T, Guid> ColourFamilyKey<T>(this IRuleBuilder<T, Guid> ruleBuilder) =>
        ruleBuilder
            .NotEmpty()
            .WithMessage("Choose a colour family.");

    /// <summary>What a label is called.</summary>
    public static IRuleBuilderOptions<T, string> LabelName<T>(this IRuleBuilder<T, string> ruleBuilder) =>
        ruleBuilder.RequiredText(CollectionItemLimits.MaxShortTextLength);

    /// <summary>The label to change.</summary>
    public static IRuleBuilderOptions<T, Guid> LabelKey<T>(this IRuleBuilder<T, Guid> ruleBuilder) =>
        ruleBuilder
            .NotEmpty()
            .WithMessage("Choose a label.");

    /// <summary>What a finish is called.</summary>
    public static IRuleBuilderOptions<T, string> FinishName<T>(this IRuleBuilder<T, string> ruleBuilder) =>
        ruleBuilder.RequiredText(CollectionItemLimits.MaxShortTextLength);

    /// <summary>The finish to change.</summary>
    public static IRuleBuilderOptions<T, Guid> FinishKey<T>(this IRuleBuilder<T, Guid> ruleBuilder) =>
        ruleBuilder
            .NotEmpty()
            .WithMessage("Choose a finish.");

    /// <summary>Empty, or an EAN or UPC barcode.</summary>
    public static IRuleBuilderOptions<T, string?> OptionalBarcode<T>(this IRuleBuilder<T, string?> ruleBuilder) =>
        ruleBuilder
            .Must(value => string.IsNullOrWhiteSpace(value) || Barcode.TryParse(value, out _))
            .WithMessage("This is not a barcode. Enter the 8 to 14 digits under the stripes.");

    /// <summary>Empty, or a number of months a product can keep once opened.</summary>
    public static IRuleBuilderOptions<T, int?> PeriodAfterOpening<T>(this IRuleBuilder<T, int?> ruleBuilder) =>
        ruleBuilder
            .InclusiveBetween(1, CollectionItemLimits.MaxPeriodAfterOpeningMonths)
            .WithMessage($"The period after opening must be between 1 and {CollectionItemLimits.MaxPeriodAfterOpeningMonths} months.");

    /// <summary>Empty, or a day a product can have been opened on: not one that is yet to come.</summary>
    public static IRuleBuilderOptions<T, DateOnly?> OpeningDay<T>(this IRuleBuilder<T, DateOnly?> ruleBuilder) =>
        ruleBuilder
            .Must(day => day is null || day <= ProductShelfLife.LatestOpeningDay)
            .WithMessage("A product cannot have been opened in the future.");

    public static IRuleBuilderOptions<T, decimal?> Price<T>(this IRuleBuilder<T, decimal?> ruleBuilder) =>
        ruleBuilder
            .GreaterThanOrEqualTo(0m)
            .WithMessage("A price cannot be negative.")
            .LessThanOrEqualTo(CollectionItemLimits.MaxPrice)
            .WithMessage($"A price cannot be higher than {CollectionItemLimits.MaxPrice}.");

    /// <summary>How many of the same item: at least one, at most <see cref="CollectionItemLimits.MaxQuantity"/>.</summary>
    public static IRuleBuilderOptions<T, int> Quantity<T>(this IRuleBuilder<T, int> ruleBuilder) =>
        ruleBuilder
            .InclusiveBetween(1, CollectionItemLimits.MaxQuantity)
            .WithMessage($"The quantity must be between 1 and {CollectionItemLimits.MaxQuantity}.");

    public static IRuleBuilderOptions<T, Guid> ItemKey<T>(this IRuleBuilder<T, Guid> ruleBuilder) =>
        ruleBuilder
            .NotEmpty()
            .WithMessage("Choose an item.");

    /// <summary>What somebody may do with a collection that is shared with them: it has only one owner.</summary>
    public static IRuleBuilderOptions<T, CollectionRole> MemberRole<T>(this IRuleBuilder<T, CollectionRole> ruleBuilder) =>
        ruleBuilder
            .Must(role => role is CollectionRole.Viewer or CollectionRole.Editor)
            .WithMessage("Choose whether they can view or edit the collection.");

    /// <summary>What changes about an item's pictures (see <see cref="PictureChangesValidator"/>).</summary>
    public static IRuleBuilderOptions<T, PictureChanges> PictureChanges<T>(this IRuleBuilder<T, PictureChanges> ruleBuilder) =>
        ruleBuilder.SetValidator(new PictureChangesValidator());

    /// <summary>New pictures of an item: at most <see cref="CollectionItemLimits.MaxPictures"/>.</summary>
    public static IRuleBuilderOptions<T, IReadOnlyList<byte[]>> PictureCount<T>(this IRuleBuilder<T, IReadOnlyList<byte[]>> ruleBuilder) =>
        ruleBuilder
            .Must(pictures => pictures.Count <= CollectionItemLimits.MaxPictures)
            .WithMessage($"An item cannot have more than {CollectionItemLimits.MaxPictures} pictures.");

    /// <summary>Empty, or the position of one of the new pictures.</summary>
    public static IRuleBuilderOptions<T, int?> PictureIndex<T>(this IRuleBuilder<T, int?> ruleBuilder,
        Func<T, IReadOnlyList<byte[]>> pictures) =>
        ruleBuilder
            .Must((command, index) => index is null || (index >= 0 && index < pictures(command).Count))
            .WithMessage("Choose one of the item's pictures as its thumbnail.");

    /// <summary>A JPEG, PNG or WebP image of at most <see cref="CollectionItemLimits.MaxPictureBytes"/>.</summary>
    public static IRuleBuilderOptions<T, byte[]> Picture<T>(this IRuleBuilderInitialCollection<T, byte[]> ruleBuilder) =>
        ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Choose a picture.")
            .Must(content => content.Length <= CollectionItemLimits.MaxPictureBytes)
            .WithMessage($"A picture cannot be larger than {CollectionItemLimits.MaxPictureBytes / 1024 / 1024} MB.")
            .Must(content => PictureFormat.ContentTypeOf(content) is not null)
            .WithMessage("The file is not a picture that can be added. Use a JPEG, PNG or WebP.");

    /// <summary>PostgreSQL cannot store a null character in a text.</summary>
    private static bool CanBeStored(string? value) => value?.Contains('\0') is not true;

    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
