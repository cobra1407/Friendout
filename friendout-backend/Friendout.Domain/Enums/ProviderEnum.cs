using System.Runtime.Serialization;

namespace Friendout.Domain.Enums;

/// <summary>
/// The OAuth providers a user can log in with. The <see cref="EnumMemberAttribute"/> value is the
/// string stored in the database.
/// </summary>
public enum ProviderEnum
{
    /// <summary>Discord.</summary>
    [EnumMember(Value = "DISCORD")]
    Discord,

    /// <summary>Google.</summary>
    [EnumMember(Value = "GOOGLE")]
    Google
}
