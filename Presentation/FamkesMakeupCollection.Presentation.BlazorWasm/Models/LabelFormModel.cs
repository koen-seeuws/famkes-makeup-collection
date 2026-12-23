using System.ComponentModel.DataAnnotations;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Input for adding or renaming a label (same rules as the domain).</summary>
public sealed class LabelFormModel
{
    [Required(ErrorMessage = "Enter a name."), StringLength(CollectionItemLimits.MaxShortTextLength)]
    public string Name { get; set; } = string.Empty;
}
