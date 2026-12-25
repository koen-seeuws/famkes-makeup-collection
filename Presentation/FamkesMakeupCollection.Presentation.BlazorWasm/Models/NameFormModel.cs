using System.ComponentModel.DataAnnotations;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Input for changing the user's name.</summary>
public sealed class NameFormModel
{
    [Required(ErrorMessage = "Enter your first name.")]
    [StringLength(ChangeNameRequest.MaxNameLength, ErrorMessage = "Keep it under 100 characters.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your last name.")]
    [StringLength(ChangeNameRequest.MaxNameLength, ErrorMessage = "Keep it under 100 characters.")]
    public string LastName { get; set; } = string.Empty;
}
