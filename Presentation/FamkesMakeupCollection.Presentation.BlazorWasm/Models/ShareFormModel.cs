using System.ComponentModel.DataAnnotations;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Input for sharing the user's collection with somebody.</summary>
public sealed class ShareFormModel
{
    [Required(ErrorMessage = "Enter their email address."), EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    public CollectionRole Role { get; set; } = CollectionRole.Viewer;
}
