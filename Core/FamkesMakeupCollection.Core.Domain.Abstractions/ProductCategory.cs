namespace FamkesMakeupCollection.Core.Domain.Abstractions;

/// <summary>What part of a routine a product is for.</summary>
public enum ProductCategory
{
    /// <summary>Foundation, concealer, powder, primer, setting spray...</summary>
    Face,

    /// <summary>Blush, bronzer, highlighter, contour.</summary>
    Cheeks,

    /// <summary>Eyeshadow, eyeliner, mascara, lashes.</summary>
    Eyes,

    /// <summary>Brow pencil, gel, pomade.</summary>
    Brows,

    /// <summary>Lipstick, gloss, liner, balm, tint.</summary>
    Lips,

    /// <summary>Nail polish, base and top coat, nail care.</summary>
    Nails,

    /// <summary>Cleanser, serum, moisturiser, mask.</summary>
    Skincare,

    /// <summary>Sunscreen, after sun, self tan.</summary>
    SunCare,

    /// <summary>Body lotion, scrub, bath and shower.</summary>
    Body,

    /// <summary>Shampoo, styling, hair colour.</summary>
    Hair,

    /// <summary>Perfume, body mist.</summary>
    Fragrance,

    /// <summary>A mixed palette or gift set, and anything else.</summary>
    Other
}
