using System.ComponentModel.DataAnnotations;

namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Input for moving a wishlist item into the collection.</summary>
public sealed class AcquireFormModel
{
    [Required(ErrorMessage = "Enter the purchase date.")]
    public DateTime? PurchaseDate { get; set; } = DateTime.Today;

    public decimal? PurchasePrice { get; set; }

    /// <summary>Bought new, got as a gift or secondhand; empty when unknown.</summary>
    public PurchaseOrigin? PurchaseOrigin { get; set; }
}
