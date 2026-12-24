using System.ComponentModel.DataAnnotations;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Input for changing the user's email address.</summary>
public sealed class EmailFormModel
{
    [Required(ErrorMessage = "Enter your new email address.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(ChangeEmailRequest.MaxEmailLength, ErrorMessage = "Keep it under 256 characters.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your current password.")]
    public string Password { get; set; } = string.Empty;
}
