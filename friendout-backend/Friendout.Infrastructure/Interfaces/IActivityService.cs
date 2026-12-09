using System.Collections.Generic;
using System.Threading.Tasks;
using Friendout.Domain.DTOs;
using Friendout.Domain.DTOs.Activity;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Business operations on activities: listing, CRUD and public sharing.
/// Shared by the web API and the MCP server, so validation rules live in the implementation.
/// </summary>
public interface IActivityService
{
    /// <summary>
    /// Gets the activities visible to a user, narrowed by the given filter.
    /// </summary>
    /// <param name="userId">The identifier of the user requesting the list.</param>
    /// <param name="filterDto">The filter criteria (time range, search, etc.).</param>
    /// <returns>The matching activities, or a failure.</returns>
    public Task<ServiceResult<List<ActivityDto>>> GetActivitiesAsync(string userId, ActivityFilterDto filterDto);

    /// <summary>
    /// Gets the full details of an activity.
    /// </summary>
    /// <param name="activityid">The activity identifier.</param>
    /// <param name="userId">The identifier of the user requesting the details.</param>
    /// <returns>The activity details, or a failure if it cannot be found.</returns>
    public Task<ServiceResult<ActivityDetailsDto>> GetActivityByIdAsync(string activityid, string userId);

    /// <summary>
    /// Creates an activity. The start date must not be in the past (a small tolerance applies).
    /// </summary>
    /// <param name="activityDto">The data of the activity to create.</param>
    /// <param name="userId">The identifier of the user creating the activity (its owner).</param>
    /// <returns>The created activity, or a failure if validation fails.</returns>
    public Task<ServiceResult<ActivityDto>> CreateActivityAsync(CreateActivityDto activityDto, string userId);

    /// <summary>
    /// Updates an activity. Editing an activity that already started is allowed.
    /// </summary>
    /// <param name="activityDto">The new data of the activity.</param>
    /// <param name="userId">The identifier of the user performing the update.</param>
    /// <returns>The updated activity, or a failure if validation or authorization fails.</returns>
    public Task<ServiceResult<ActivityDto>> UpdateActivityAsync(UpdateActivityDto activityDto, string userId);

    /// <summary>
    /// Deletes an activity.
    /// </summary>
    /// <param name="activityId">The identifier of the activity to delete.</param>
    /// <param name="userId">The identifier of the user performing the deletion.</param>
    /// <returns>The deleted activity, or a failure if it cannot be found or the user is not allowed to delete it.</returns>
    public Task<ServiceResult<ActivityDto>> DeleteActivityAsync(string activityId, string userId);

    /// <summary>
    /// Returns the activity's public share link, generating one on first use.
    /// Idempotent: once a token exists it's reused, so a link already handed out
    /// keeps working no matter who else clicks "Share" afterwards.
    /// Any participant (or the creator) can call this — anyone who can already see
    /// the activity can share it.
    /// </summary>
    /// <param name="activityId">The activity identifier.</param>
    /// <param name="userId">The identifier of the user asking for the link.</param>
    /// <returns>The share link, or a failure if the user cannot see the activity.</returns>
    public Task<ServiceResult<ShareLinkDto>> GetOrCreateShareLinkAsync(string activityId, string userId);

    /// <summary>
    /// Returns the read-only public view of an activity for the given share token.
    /// No authentication required — used by the anonymous /share/{token} page.
    /// </summary>
    /// <param name="shareToken">The public share token.</param>
    /// <returns>The public view of the activity, or a failure if the token is unknown.</returns>
    public Task<ServiceResult<PublicActivityDto>> GetPublicActivityAsync(string shareToken);
}
