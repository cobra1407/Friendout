using System.Security.Claims;
using friendout_backend.Mappers;
using friendout_backend.RequestModels.Proposal;
using Friendout.Domain.DTOs.Activity;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Infrastructure.Interfaces;
using Friendout.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace friendout_backend.Controller;

/// <summary>
/// Proposals: ideas of activity without a date, on which interested users give their availabilities.
/// Error messages are i18n keys (<c>proposal.error_*</c>) that the frontend translates.
/// </summary>
[ApiController]
public class ProposalController : ControllerBase
{
    private readonly IProposalService _proposalService;
    private readonly IProposalConversionService _conversionService;
    private readonly ILogger<ProposalController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProposalController"/> class.
    /// </summary>
    /// <param name="proposalService">The proposal service.</param>
    /// <param name="conversionService">Turns proposals into activities.</param>
    /// <param name="logger">The logger.</param>
    public ProposalController(IProposalService proposalService, IProposalConversionService conversionService, ILogger<ProposalController> logger)
    {
        _proposalService = proposalService;
        _conversionService = conversionService;
        _logger = logger;
    }

    /// <summary>
    /// Get the open proposals, most recent first, as seen by the current user.
    /// </summary>
    [Authorize]
    [HttpGet("proposals")]
    [ProducesResponseType(typeof(List<ProposalDto>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetProposals()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _proposalService.GetProposalsAsync(userId);
        return result.IsSuccess ? Ok(result.Data) : BadRequest(result.ErrorMessage);
    }

    /// <summary>
    /// Get one proposal, as seen by the current user.
    /// </summary>
    [Authorize]
    [HttpGet("proposals/{proposalId}")]
    [ProducesResponseType(typeof(ProposalDto), 200)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetProposalById([FromRoute] string proposalId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _proposalService.GetProposalByIdAsync(proposalId, userId);
        return result.IsSuccess ? Ok(result.Data) : ToErrorResult(result.ErrorMessage);
    }

    /// <summary>
    /// Create a proposal. The current user becomes its organizer and is automatically interested.
    /// </summary>
    [Authorize]
    [HttpPost("proposals")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ProposalDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> CreateProposal([FromForm] CreateProposalRequest request)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        try
        {
            var dto = ProposalMapper.ToCreateProposalDto(request);
            var result = await _proposalService.CreateProposalAsync(dto, userId);
            return result.IsSuccess ? Ok(result.Data) : ToErrorResult(result.ErrorMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled error while creating a proposal");
            return StatusCode(500, "An unexpected error occurred while creating the proposal.");
        }
    }

    /// <summary>
    /// Update an open proposal. Organizer only.
    /// </summary>
    [Authorize]
    [HttpPut("proposals/{proposalId}")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ProposalDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> UpdateProposal([FromRoute] string proposalId, [FromForm] UpdateProposalRequest request)
    {
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        try
        {
            var dto = ProposalMapper.ToUpdateProposalDto(request);
            var result = await _proposalService.UpdateProposalAsync(proposalId, dto, userId);
            return result.IsSuccess ? Ok(result.Data) : ToErrorResult(result.ErrorMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled error while updating proposal {ProposalId}", proposalId);
            return StatusCode(500, "An unexpected error occurred while updating the proposal.");
        }
    }

    /// <summary>
    /// Delete a proposal with its answers and images. Organizer only.
    /// </summary>
    [Authorize]
    [HttpDelete("proposals/{proposalId}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteProposal([FromRoute] string proposalId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _proposalService.DeleteProposalAsync(proposalId, userId);
        return result.IsSuccess ? NoContent() : ToErrorResult(result.ErrorMessage);
    }

    /// <summary>
    /// Say whether the current user is interested. Declining discards the availabilities already given.
    /// </summary>
    [Authorize]
    [HttpPut("proposals/{proposalId}/interest")]
    [ProducesResponseType(typeof(ProposalDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> SetInterest([FromRoute] string proposalId, [FromBody] SetProposalInterestRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _proposalService.SetInterestAsync(proposalId, userId, request.IsInterested!.Value);
        return result.IsSuccess ? Ok(result.Data) : ToErrorResult(result.ErrorMessage);
    }

    /// <summary>
    /// Give the days the current user is available (replaces any earlier answer). The user must be
    /// interested first. Participants can no longer answer after the response deadline.
    /// </summary>
    [Authorize]
    [HttpPut("proposals/{proposalId}/availabilities")]
    [ProducesResponseType(typeof(ProposalDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> SubmitAvailabilities([FromRoute] string proposalId, [FromBody] SubmitProposalAvailabilitiesRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _proposalService.SubmitAvailabilitiesAsync(proposalId, userId, request.Days!);
        return result.IsSuccess ? Ok(result.Data) : ToErrorResult(result.ErrorMessage);
    }

    /// <summary>
    /// Get the best dates (at most three) from the availabilities given so far. Organizer only.
    /// </summary>
    [Authorize]
    [HttpGet("proposals/{proposalId}/best-dates")]
    [ProducesResponseType(typeof(List<ProposalDateSuggestionDto>), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetBestDates([FromRoute] string proposalId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var result = await _proposalService.GetBestDatesAsync(proposalId, userId);
        return result.IsSuccess ? Ok(result.Data) : ToErrorResult(result.ErrorMessage);
    }

    /// <summary>
    /// Turn a proposal into an activity on the chosen date. Organizer only.
    /// </summary>
    [Authorize]
    [HttpPost("proposals/{proposalId}/convert")]
    [ProducesResponseType(typeof(ActivityDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    [ProducesResponseType(403)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> ConvertProposal([FromRoute] string proposalId, [FromBody] ConvertProposalRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");

        var dto = new ConvertProposalDto
        {
            Date = request.Date!.Value,
            StartAt = request.StartAt!.Value,
            Description = request.Description,
            Address = request.Address,
            MapLink = request.MapLink,
            VirtualUrl = request.VirtualUrl,
            ChannelName = request.ChannelName,
            EstimatedPrice = request.EstimatedPrice,
            MaxParticipants = request.MaxParticipants,
            RequiredEquipmentNames = ActivityMapper.NormalizeEquipmentNames(request.RequiredEquipmentNames),
            SubActivities = ActivityMapper.NormalizeSubActivities(request.StartAt!.Value, request.SubActivities ?? [])
        };
        var result = await _conversionService.ConvertAsync(proposalId, userId, dto);
        return result.IsSuccess ? Ok(result.Data) : ToErrorResult(result.ErrorMessage);
    }

    /// <summary>
    /// Maps a failure to an HTTP status from its message: not found is 404, not being the organizer
    /// is 403, and anything else is a 400. The body is the message, for the frontend to translate.
    /// </summary>
    private IActionResult ToErrorResult(string? errorMessage)
        => errorMessage switch
        {
            "proposal.error_not_found" => NotFound(errorMessage),
            "proposal.error_not_organizer" => StatusCode(403, errorMessage),
            _ => BadRequest(errorMessage)
        };
}
