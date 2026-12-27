namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Something the user manages to describe products with, such as a label.</summary>
/// <param name="ProductCount">How many products have it, on the wishlist too.</param>
public sealed record Choice(Guid Key, string Name, int ProductCount);
