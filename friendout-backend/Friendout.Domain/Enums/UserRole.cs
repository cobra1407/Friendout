using System.Runtime.Serialization;


namespace Friendout.Domain.Enums
{
    /// <summary>
    /// The role of a user. The <see cref="EnumMemberAttribute"/> value is the string stored in the database.
    /// </summary>
    public enum UserRole
    {
        /// <summary>A regular user.</summary>
        [EnumMember(Value = "USER")]
        User,

        /// <summary>An administrator, allowed to use the admin panel.</summary>
        [EnumMember(Value = "ADMIN")]
        Admin
    }
}
