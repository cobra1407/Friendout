using Friendout.Domain.Enums;
using Friendout.Domain.Models;

namespace Friendout.Domain.DTOs.Admin;

/// <summary>An allowed Discord guild.</summary>
/// <param name="Id">The allow-list entry identifier.</param>
/// <param name="GuildId">The Discord guild identifier.</param>
/// <param name="Label">The label shown in the admin panel, if any.</param>
/// <param name="CreatedAt">When the guild was added (UTC).</param>
public record GuildDto(int Id, string GuildId, string? Label, DateTime CreatedAt);

/// <summary>An allowed email address.</summary>
/// <param name="Id">The allow-list entry identifier.</param>
/// <param name="Email">The allowed email address.</param>
/// <param name="CreatedAt">When the email was added (UTC).</param>
public record EmailDto(int Id, string Email, DateTime CreatedAt);

/// <summary>A user as shown in the admin panel.</summary>
/// <param name="Id">The user identifier.</param>
/// <param name="Name">The display name.</param>
/// <param name="Email">The email address, if any.</param>
/// <param name="AvatarUrl">The avatar URL, if any.</param>
/// <param name="Role">The user's role.</param>
/// <param name="CreatedAt">When the account was created (UTC).</param>
public record UserAdminDto(string Id, string Name, string? Email, string? AvatarUrl, UserRole Role, DateTime CreatedAt);

/// <summary>
/// An access request as shown in the admin panel.
/// </summary>
/// <param name="Id">The request identifier.</param>
/// <param name="Email">The email address of the requester.</param>
/// <param name="Message">The message left by the requester, if any.</param>
/// <param name="Status">The current state of the request.</param>
/// <param name="CreatedAt">When the request was submitted (UTC).</param>
/// <param name="ResolvedAt">When the request was resolved (UTC), if it was.</param>
/// <param name="HasAccount">
/// An account with the same email already exists (e.g. the requester signed up through
/// Discord and now wants to sign in with Google). Purely informational for the admin reviewing the request.
/// </param>
public record AccessRequestDto(int Id, string Email, string? Message, AccessRequestStatus Status, DateTime CreatedAt, DateTime? ResolvedAt, bool HasAccount = false);

/// <summary>
/// Access mode DTO with summary counts for the admin dashboard.
/// </summary>
/// <param name="IsDiscordOpenMode">Discord restriction toggle is off — anyone with a Discord account can log in.</param>
/// <param name="IsDiscordRestrictionLocksEveryone">
/// Discord restriction toggle is on but no guild is configured yet, meaning Discord is effectively
/// disabled as a login method (this is a valid admin choice, not necessarily a problem on its own).
/// </param>
/// <param name="IsGoogleOpenMode">Google restriction toggle is off — anyone with a Google account can log in.</param>
/// <param name="IsGoogleRestrictionLocksEveryone">
/// Google restriction toggle is on but no email is configured yet, meaning Google is effectively
/// disabled as a login method (same as above).
/// </param>
/// <param name="NoLoginMethodAvailable">
/// Both Discord and Google are unusable at the same time — nobody can log in at all. The backend
/// already refuses to reach this state via <c>UpdateAccessSettingsAsync</c>, but it's surfaced here
/// too as a defensive signal for the admin UI.
/// </param>
/// <param name="GuildCount">The number of allowed Discord guilds.</param>
/// <param name="EmailCount">The number of allowed email addresses.</param>
public record AccessModeDto(
    bool IsDiscordOpenMode,
    bool IsDiscordRestrictionLocksEveryone,
    bool IsGoogleOpenMode,
    bool IsGoogleRestrictionLocksEveryone,
    bool NoLoginMethodAvailable,
    int GuildCount,
    int EmailCount);

/// <summary>An application log entry as shown in the admin panel.</summary>
/// <param name="Id">The log entry identifier.</param>
/// <param name="Level">The severity (Info, Warning or Error).</param>
/// <param name="Category">The area of the application the entry belongs to.</param>
/// <param name="Message">The log message.</param>
/// <param name="Exception">The exception details, if any.</param>
/// <param name="CreatedAt">When the entry was written (UTC).</param>
public record AppLogDto(int Id, string Level, string Category, string Message, string? Exception, DateTime CreatedAt);
