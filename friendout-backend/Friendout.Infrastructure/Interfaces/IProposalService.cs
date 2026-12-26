using System.Collections.Generic;
using System.Threading.Tasks;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Business operations on proposals: an idea of activity without a date, on which interested
/// users give their availabilities. Shared by the web API and the MCP server, so validation
/// rules live in the implementation.
/// </summary>
public interface IProposalService
{
    /// <summary>
    /// Gets the open proposals, most recent first, each seen from the point of view of a user.
    /// </summary>
    /// <param name="userId">The identifier of the user requesting the list.</param>
    /// <returns>The open proposals, or a failure.</returns>
    Task<ServiceResult<List<ProposalDto>>> GetProposalsAsync(string userId);

    /// <summary>
    /// Gets one proposal, seen from the point of view of a user.
    /// </summary>
    /// <param name="proposalId">The proposal identifier.</param>
    /// <param name="userId">The identifier of the user requesting the proposal.</param>
    /// <returns>The proposal, or a failure if it cannot be found.</returns>
    Task<ServiceResult<ProposalDto>> GetProposalByIdAsync(string proposalId, string userId);

    /// <summary>
    /// Creates a proposal. The organizer is automatically interested in it. The window must not
    /// start in the past (a one-day tolerance applies).
    /// </summary>
    /// <param name="dto">The data of the proposal to create.</param>
    /// <param name="userId">The identifier of the organizer.</param>
    /// <returns>The created proposal, or a failure if validation fails.</returns>
    Task<ServiceResult<ProposalDto>> CreateProposalAsync(CreateProposalDto dto, string userId);

    /// <summary>
    /// Updates an open proposal. Availabilities on days that are no longer possible (outside the
    /// window or excluded) are removed, the others are kept.
    /// </summary>
    /// <param name="proposalId">The identifier of the proposal to update.</param>
    /// <param name="dto">The new values, the images to remove and the images to add.</param>
    /// <param name="userId">The identifier of the user performing the change; must be the organizer.</param>
    /// <returns>The updated proposal, or a failure if it cannot be found, is not open, the user is not its organizer or validation fails.</returns>
    Task<ServiceResult<ProposalDto>> UpdateProposalAsync(string proposalId, UpdateProposalDto dto, string userId);

    /// <summary>
    /// Permanently deletes a proposal with its answers, its images (database rows and files) and its place.
    /// </summary>
    /// <param name="proposalId">The identifier of the proposal to delete.</param>
    /// <param name="userId">The identifier of the user performing the deletion; must be the organizer.</param>
    /// <returns>A success, or a failure if the proposal cannot be found or the user is not its organizer.</returns>
    Task<ServiceResult<bool>> DeleteProposalAsync(string proposalId, string userId);

    /// <summary>
    /// Saves a user's first answer: interested or not. Declining discards any availabilities already
    /// given. The organizer cannot decline their own proposal.
    /// </summary>
    /// <param name="proposalId">The proposal identifier.</param>
    /// <param name="userId">The identifier of the answering user.</param>
    /// <param name="isInterested"><c>true</c> to take part, <c>false</c> to decline.</param>
    /// <returns>The proposal as seen by the user, or a failure if it is not open or cannot be found.</returns>
    Task<ServiceResult<ProposalDto>> SetInterestAsync(string proposalId, string userId, bool isInterested);

    /// <summary>
    /// Replaces the availabilities of an interested user. An empty list is a valid answer
    /// ("I can't make any of these days").
    /// </summary>
    /// <param name="proposalId">The proposal identifier.</param>
    /// <param name="userId">The identifier of the answering user, who must be interested.</param>
    /// <param name="days">The days (and parts of days) the user is available.</param>
    /// <returns>The proposal as seen by the user, or a failure if validation fails or the user is not interested.</returns>
    Task<ServiceResult<ProposalDto>> SubmitAvailabilitiesAsync(string proposalId, string userId, List<ProposalAvailabilityDayDto> days);

    /// <summary>
    /// Computes the best dates (at most three) from the availabilities given so far. Reserved to
    /// the organizer, who is the one choosing the date.
    /// </summary>
    /// <param name="proposalId">The proposal identifier.</param>
    /// <param name="userId">The identifier of the requesting user, who must be the organizer.</param>
    /// <returns>The suggested dates, best first (possibly none), or a failure if the proposal cannot be found, is not open or the user is not its organizer.</returns>
    Task<ServiceResult<List<ProposalDateSuggestionDto>>> GetBestDatesAsync(string proposalId, string userId);

    /// <summary>
    /// Marks as expired the open proposals whose deadline passed more than the organizer's grace
    /// period ago. Called by a scheduled job.
    /// </summary>
    /// <returns>The number of proposals that expired.</returns>
    Task<int> ExpireOverdueProposalsAsync();

    /// <summary>
    /// Permanently deletes the proposals that have been expired for longer than the retention period,
    /// with their images (rows and files) and place. Called by a scheduled job.
    /// </summary>
    /// <returns>The number of proposals deleted.</returns>
    Task<int> PurgeExpiredProposalsAsync();
}
