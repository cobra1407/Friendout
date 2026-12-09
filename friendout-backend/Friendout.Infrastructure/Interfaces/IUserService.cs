using System;
using System.Threading.Tasks;
using Friendout.Domain.DTOs.User;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// User account operations: lookup, creation from OAuth data and profile management.
/// </summary>
public interface IUserService
{
    /// <summary>
    /// Returns the user with the given provider and provider account id.
    /// </summary>
    /// <param name="provider">The OAuth provider (Discord, Google, ...).</param>
    /// <param name="providerAccountId">The account identifier on that provider.</param>
    /// <returns>The user, or a failure if none matches.</returns>
    Task<ServiceResult<User>> GetUserByProviderAccountIdAsync(ProviderEnum provider, string providerAccountId);

    /// <summary>
    /// Creates a new user from OAuth data.
    /// </summary>
    /// <param name="provider">The OAuth provider the user logged in with.</param>
    /// <param name="providerId">The account identifier on that provider.</param>
    /// <param name="username">The display name provided by the provider.</param>
    /// <param name="email">The email provided by the provider, if any.</param>
    /// <param name="avatarUrl">The avatar URL provided by the provider, if any.</param>
    /// <returns>The created user, or a failure if the data is invalid.</returns>
    Task<ServiceResult<User>> CreateUserFromOAuthAsync(
        ProviderEnum provider,
        string providerId,
        string username,
        string? email,
        string? avatarUrl);

    /// <summary>
    /// Returns the email of the user with the given id.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>The email, or a failure if the user does not exist or has no email.</returns>
    Task<ServiceResult<string>> GetUserEmailAsync(string userId);

    /// <summary>
    /// Returns the authenticated user's profile (name, email, avatar).
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>The profile, or a failure if the user does not exist.</returns>
    Task<ServiceResult<UserProfileDto>> GetUserProfileAsync(string userId);

    /// <summary>
    /// Updates the authenticated user's editable profile fields (name only for now).
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="dto">The new profile values.</param>
    /// <returns>The updated profile, or a failure if validation fails.</returns>
    Task<ServiceResult<UserProfileDto>> UpdateUserProfileAsync(string userId, UpdateUserProfileDto dto);

    /// <summary>
    /// Uploads and sets a custom avatar for the authenticated user, replacing any previous
    /// custom avatar on disk. An OAuth-provided avatar URL is only overwritten, never deleted,
    /// since it lives on the provider's servers.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="avatar">The uploaded image.</param>
    /// <returns>The updated profile, or a failure if the file is rejected.</returns>
    Task<ServiceResult<UserProfileDto>> UploadAvatarAsync(string userId, FileUpload avatar);

    /// <summary>
    /// Clears the authenticated user's avatar entirely, deleting any custom uploaded avatar from disk.
    /// The frontend then falls back to its generated avatar (initials + background color);
    /// the OAuth avatar is not restored.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>The updated profile, or a failure if the user does not exist.</returns>
    Task<ServiceResult<UserProfileDto>> ResetAvatarAsync(string userId);
}
