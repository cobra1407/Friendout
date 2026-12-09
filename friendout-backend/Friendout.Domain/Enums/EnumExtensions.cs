using System;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;

/// <summary>
/// Extension methods to convert enums to and from their <see cref="EnumMemberAttribute"/> value.
/// </summary>
public static class EnumExtensions
{
    /// <summary>
    /// Gets the <c>[EnumMember(Value = ...)]</c> value of an enum member, or its name if it has none.
    /// </summary>
    /// <param name="value">The enum member.</param>
    /// <returns>The string representing the member.</returns>
    public static string GetEnumMemberValue(this Enum value)
    {
        var member = value.GetType()
            .GetMember(value.ToString())
            .FirstOrDefault();

        var attribute = member?
            .GetCustomAttribute<EnumMemberAttribute>();

        return attribute?.Value ?? value.ToString();
    }

    /// <summary>
    /// Reverse of GetEnumMemberValue: finds the enum member whose [EnumMember(Value = ...)]
    /// matches the given string. Falls back to the member's own name if no attribute matches.
    /// Used to map database-stored string values (e.g. "DISCORD") back to their enum
    /// (e.g. ProviderEnum.Discord) in EF Core value converters.
    /// </summary>
    /// <typeparam name="TEnum">The enum type to parse into.</typeparam>
    /// <param name="value">The string value to parse.</param>
    /// <returns>The matching enum member.</returns>
    /// <exception cref="ArgumentException">No member matches the given value.</exception>
    public static TEnum ParseEnumMemberValue<TEnum>(this string value) where TEnum : struct, Enum
    {
        foreach (var candidate in Enum.GetValues<TEnum>())
        {
            if (((Enum)(object)candidate).GetEnumMemberValue() == value)
                return candidate;
        }

        throw new ArgumentException($"Unknown enum member value '{value}' for {typeof(TEnum)}");
    }
}