using System.Security.Claims;
using Friendout.Domain.DTOs.Participant;
using Friendout.Infrastructure.Command.Participant;
using Friendout.Infrastructure.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace friendout_backend.Controller;
/// <summary>
/// Participant controller
/// </summary>
[ApiController]
public class ParticipantController : ControllerBase
{
    /// <summary>
    ///  Participant service
    /// </summary>
    private IParticipantService _participantService;
    
    /// <summary>
    /// Creates the controller.
    /// </summary>
    /// <param name="participantService">Reads and saves the participation of users in activities.</param>
    public ParticipantController(IParticipantService participantService)
    {
        _participantService = participantService;
    }


    /// <summary>
    /// Lists the participants of an activity with their participation status.
    /// Returns 400 when the activity identifier is empty or the request is refused.
    /// </summary>
    /// <param name="activityId">Identifier of the activity.</param>
    [Authorize]
    [ProducesResponseType(typeof(List<ParticipantDto>), 200)]
    [ProducesResponseType(401)]
    [HttpGet("activities/{activityId}/participants")]
    public async Task<IActionResult> GetActivityParticipants([FromRoute] string activityId)
    {

        if (string.IsNullOrEmpty(activityId))
            return BadRequest("ActivityId required");
        
        var restult = await _participantService.GetActivityParticipantsAsync(activityId);

        if (restult.IsSuccess)
        {
            return Ok(restult.Data);
        }
        
        return BadRequest(restult.ErrorMessage);
        
    }


    /// <summary>
    /// Sets the participation status of the current user in an activity, along with the
    /// sub-activities they join. Returns 401 when the token has no user identifier and 400
    /// when the request is refused.
    /// </summary>
    /// <param name="activityId">Identifier of the activity.</param>
    /// <param name="dto">The status and the sub-activities the user takes part in.</param>
    [Authorize]
    [HttpPut("activities/{activityId}/participation")]
    [ProducesResponseType(typeof(ParticipantDto), 200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> UpsertParticipation(
        [FromRoute] string activityId, 
        [FromBody] UpdateParticipationDto dto)
    {
        
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
            return Unauthorized("User ID not found in token");
        
        var result = await _participantService. SaveParticipationAsync(new UpdateParticipationCommand
        {
            Status = dto.Status,
            ActivityId = activityId,
            SubActivityIds = dto.SubActivityIds
        }, userId);
        
        if(result.IsSuccess)
            return Ok(result.Data);
        
        return BadRequest(result.ErrorMessage);
    }

}