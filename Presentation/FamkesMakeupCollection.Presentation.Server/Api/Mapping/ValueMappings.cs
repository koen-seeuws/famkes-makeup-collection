namespace FamkesMakeupCollection.Presentation.Server.Api.Mapping;

/// <summary>Converts the values that the domain and the API contracts both know, each in their own type.</summary>
internal static class ValueMappings
{
    /// <summary>The enum value of the same name in <typeparamref name="TTo"/>; the contract enums copy the domain's.</summary>
    public static TTo Map<TTo>(this Enum value) where TTo : struct, Enum => Enum.Parse<TTo>(value.ToString());
}
