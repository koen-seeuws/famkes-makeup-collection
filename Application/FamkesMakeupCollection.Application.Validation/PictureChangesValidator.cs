using FluentValidation;
using FamkesMakeupCollection.Application.Abstractions.Commands;

namespace FamkesMakeupCollection.Application.Validation;

/// <summary>The rules for changing an item's pictures, part of the validators of the commands that update an item.</summary>
internal sealed class PictureChangesValidator : AbstractValidator<PictureChanges>
{
    public PictureChangesValidator()
    {
        RuleFor(p => p.Added).PictureCount();
        RuleForEach(p => p.Added).Picture();
        When(p => p.Thumbnail is not null, () =>
        {
            RuleFor(p => p.Thumbnail!.AddedIndex).PictureIndex(p => p.Added);
            RuleFor(p => p.Thumbnail!.PictureKey).Null().When(p => p.Thumbnail!.AddedIndex is not null)
                .WithMessage("Choose only one picture as the item's thumbnail.");
        });
    }
}
