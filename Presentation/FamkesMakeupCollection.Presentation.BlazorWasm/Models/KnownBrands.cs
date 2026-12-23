namespace FamkesMakeupCollection.Presentation.BlazorWasm.Models;

/// <summary>Well-known brands of makeup and what goes with it, offered as suggestions when entering products and tools.</summary>
public static class KnownBrands
{
    public static IReadOnlyList<string> All { get; } =
    [
        "Anastasia Beverly Hills",
        "Armani Beauty",
        "Artdeco",
        "Aveda",
        "Avène",
        "Bare Minerals",
        "Beauty of Joseon",
        "Beautyblender",
        "Benefit Cosmetics",
        "Biotherm",
        "Bobbi Brown",
        "Bourjois",
        "Burberry",
        "Catrice",
        "Caudalie",
        "Cent Pur Cent",
        "CeraVe",
        "Chanel",
        "Charlotte Tilbury",
        "Clarins",
        "Clinique",
        "ColourPop",
        "COSRX",
        "Danessa Myricks Beauty",
        "Deborah Milano",
        "Dior",
        "Dolce & Gabbana",
        "Douglas",
        "Dr. Jart+",
        "Drunk Elephant",
        "EcoTools",
        "e.l.f. Cosmetics",
        "Elizabeth Arden",
        "essence",
        "Essie",
        "Estée Lauder",
        "Etude",
        "Fenty Beauty",
        "Garnier",
        "Givenchy",
        "Glossier",
        "Glow Recipe",
        "Gosh",
        "Gucci",
        "Guerlain",
        "Haus Labs",
        "Hourglass",
        "Huda Beauty",
        "Innisfree",
        "Isadora",
        "Jo Malone London",
        "Juvia's Place",
        "Kérastase",
        "Kiehl's",
        "KIKO Milano",
        "Kylie Cosmetics",
        "La Roche-Posay",
        "Lancôme",
        "Laneige",
        "Laura Mercier",
        "L'Occitane",
        "L'Oréal Paris",
        "Lush",
        "MAC",
        "Make Up For Ever",
        "Makeup Revolution",
        "Make-up Studio",
        "Mario Badescu",
        "Max Factor",
        "Maybelline",
        "Merit",
        "Milani",
        "Milk Makeup",
        "Morphe",
        "Nabla",
        "NARS",
        "Natasha Denona",
        "Neutrogena",
        "Nivea",
        "NYX Professional Makeup",
        "Olaplex",
        "OPI",
        "Pat McGrath Labs",
        "Paula's Choice",
        "Pixi",
        "Rare Beauty",
        "Real Techniques",
        "Refy",
        "Rhode",
        "Rimmel",
        "Rituals",
        "Rom&nd",
        "Sephora Collection",
        "Shiseido",
        "Shu Uemura",
        "Sigma Beauty",
        "Sisley",
        "Smashbox",
        "Sol de Janeiro",
        "Stila",
        "Summer Fridays",
        "Supergoop!",
        "Tarte",
        "Tatcha",
        "The Body Shop",
        "The Inkey List",
        "The Ordinary",
        "Tom Ford",
        "Too Faced",
        "Tower 28",
        "Tweezerman",
        "Urban Decay",
        "Valentino",
        "Vichy",
        "Wet n wild",
        "Yves Rocher",
        "Yves Saint Laurent",
        "Zoeva"
    ];

    /// <summary>
    /// Fixes the spelling of a brand ("loreal paris" becomes "L'Oréal Paris"): the one from <paramref name="own"/>, so one
    /// brand doesn't end up under two names, else the well-known one, else the name as it is, trimmed.
    /// </summary>
    /// <param name="own">The brands that are already used in the collection.</param>
    public static string Normalize(IEnumerable<string> own, string? brand)
    {
        var trimmed = brand?.Trim() ?? string.Empty;

        return trimmed.Length == 0 ? trimmed
            : own.FirstOrDefault(name => SearchText.AreSame(name, trimmed)) ?? All.FirstOrDefault(name => SearchText.AreSame(name, trimmed)) ?? trimmed;
    }

    /// <summary>Suggestions matching <paramref name="search"/>: the brands that are already used first, then the well-known ones.</summary>
    /// <param name="own">The brands that are already used in the collection.</param>
    public static IEnumerable<string> Suggest(IEnumerable<string> own, string? search) =>
        own.Order(StringComparer.CurrentCultureIgnoreCase)
            .Concat(All)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(name => SearchText.Contains(name, search));
}
