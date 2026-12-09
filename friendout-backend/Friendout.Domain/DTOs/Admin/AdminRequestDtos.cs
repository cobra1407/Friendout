using Friendout.Domain.Enums;
using Friendout.Domain.Models;

namespace Friendout.Domain.DTOs.Admin;

/// <summary>Request to add a Discord guild to the allow-list.</summary>
/// <param name="GuildId">The Discord guild identifier.</param>
/// <param name="Label">An optional label to recognise the guild in the admin panel.</param>
public record AddGuildDto(string GuildId, string? Label);

/// <summary>Request to add an email address to the allow-list.</summary>
/// <param name="Email">The email address to allow.</param>
public record AddEmailDto(string Email);

/// <summary>Request to change the role of a user.</summary>
/// <param name="Role">The new role.</param>
public record UpdateUserRoleDto(UserRole Role);

/// <summary>Request to resolve an access request.</summary>
/// <param name="Status">The decision (approved or denied).</param>
public record ResolveAccessRequestDto(AccessRequestStatus Status);

/// <summary>Request, from someone who has no access yet, to be allowed in.</summary>
/// <param name="Email">The email address of the requester.</param>
/// <param name="Message">An optional message explaining why they want access.</param>
public record SubmitAccessRequestDto(string Email, string? Message);
