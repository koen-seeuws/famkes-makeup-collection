using System.ComponentModel.DataAnnotations;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Input for adding or renaming a label, or something else the user manages (same rules as the domain).</summary>
public sealed class ChoiceFormModel
{
    [Required(ErrorMessage = "Enter a name."), StringLength(CollectionItemLimits.MaxShortTextLength)]
    public string Name { get; set; } = string.Empty;
}
