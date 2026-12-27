namespace Friendout.Domain.Constants;

/// <summary>
/// Identifies the fake accounts created by the development seeders.
/// </summary>
public static class SeedAccounts
{
    /// <summary>Email domain of the fake users. The .test TLD is reserved, so nothing can ever be delivered.</summary>
    public const string EmailDomain = "@seed.friendout.test";
}
