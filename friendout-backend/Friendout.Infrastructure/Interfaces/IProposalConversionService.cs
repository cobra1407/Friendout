using System;
using System.Threading.Tasks;
using Friendout.Domain.DTOs.Activity;
using Friendout.Infrastructure.Services;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Turns a proposal into a real activity once its organizer has picked a date.
/// </summary>
public interface IProposalConversionService
{
    /// <summary>
    /// Creates the activity of an open proposal and marks the proposal as converted. The interested
    /// people who are available on the chosen day are registered as participating, the other
    /// interested people as "maybe".
    /// </summary>
    /// <param name="proposalId">The proposal identifier.</param>
    /// <param name="userId">The identifier of the requesting user, who must be the organizer.</param>
    /// <param name="date">The chosen day, as picked in the availabilities.</param>
    /// <param name="startAt">The start of the activity (UTC) on that day.</param>
    /// <returns>The created activity, or a failure.</returns>
    Task<ServiceResult<ActivityDto>> ConvertAsync(string proposalId, string userId, DateOnly date, DateTime startAt);
}
