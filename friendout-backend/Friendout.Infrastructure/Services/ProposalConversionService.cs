using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Friendout.Domain.Context;
using Friendout.Domain.DTOs.Activity;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Enums;
using Friendout.Infrastructure.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Friendout.Infrastructure.Services;

/// <summary>
/// Default implementation of <see cref="IProposalConversionService"/>. The activity is created by
/// <see cref="IActivityService"/>, so it follows the same rules as any other activity.
/// </summary>
public class ProposalConversionService : IProposalConversionService
{
    private readonly FriendoutDbContext _db;
    private readonly IActivityService _activityService;
    private readonly IFileService _fileService;
    private readonly ILogger<ProposalConversionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProposalConversionService"/> class.
    /// </summary>
    /// <param name="db">The database context.</param>
    /// <param name="activityService">Creates the activity.</param>
    /// <param name="fileService">Gives access to the proposal images.</param>
    /// <param name="logger">The logger.</param>
    public ProposalConversionService(
        FriendoutDbContext db,
        IActivityService activityService,
        IFileService fileService,
        ILogger<ProposalConversionService> logger)
    {
        _db = db;
        _activityService = activityService;
        _fileService = fileService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ActivityDto>> ConvertAsync(string proposalId, string userId, ConvertProposalDto details)
    {
        try
        {
            var date = details.Date;
            var startAt = details.StartAt;

            var proposal = await _db.Proposals
                .Include(p => p.Localisation)
                .Include(p => p.ExcludedDays)
                .Include(p => p.Images).ThenInclude(pi => pi.Image)
                .Include(p => p.Interests).ThenInclude(i => i.Availabilities)
                .FirstOrDefaultAsync(p => p.Id == proposalId);

            if (proposal is null)
                return Failure("proposal.error_not_found");
            if (!string.Equals(proposal.CreatedBy, userId, StringComparison.Ordinal))
                return Failure("proposal.error_not_organizer");
            if (proposal.Status != ProposalStatus.Open)
                return Failure("proposal.error_closed");
            if (date < proposal.WindowStart || date > proposal.WindowEnd)
                return Failure("proposal.error_day_outside_window");
            if (proposal.ExcludedDays.Any(e => e.Date == date))
                return Failure("proposal.error_day_excluded");
            // A time sent with an offset arrives as local time: everything is stored in UTC.
            if (startAt.Kind == DateTimeKind.Local)
                startAt = startAt.ToUniversalTime();
            // The start is in UTC, so it can fall on the day before or after the local day picked.
            if (Math.Abs(DateOnly.FromDateTime(startAt).DayNumber - date.DayNumber) > 1)
                return Failure("proposal.error_day_outside_window");

            // A description is optional on a proposal but required on an activity.
            if (string.IsNullOrWhiteSpace(proposal.Description) && string.IsNullOrWhiteSpace(details.Description))
                return Failure("proposal.error_description_required");

            var givenPlaces = new[] { details.Address, details.MapLink, details.VirtualUrl };
            if (givenPlaces.Count(p => !string.IsNullOrWhiteSpace(p)) > 1)
                return Failure("proposal.error_localisation_single_type");

            // Everyone free that day is registered as participating: the cap cannot be lower.
            var participating = proposal.Interests.Count(i => i.IsInterested && IsAvailable(proposal, i, date));
            if (details.MaxParticipants < participating)
                return Failure("proposal.error_max_participants_too_low");

            // The activity gets its own copy of the cover: deleting one must not break the other.
            await using var cover = OpenCover(proposal);

            var created = await _activityService.CreateActivityAsync(BuildActivity(proposal, details, startAt, cover), userId);
            if (!created.IsSuccess)
                return created;

            var activityId = created.Data!.Id;

            foreach (var interest in proposal.Interests.Where(i => i.IsInterested))
            {
                _db.UserParticipation.Add(new UserParticipation
                {
                    ActivityId = activityId,
                    UserId = interest.UserId,
                    Status = IsAvailable(proposal, interest, date) ? ParticipationStatus.Participating : ParticipationStatus.Maybe
                });
            }

            proposal.Status = ProposalStatus.Converted;
            proposal.ConvertedActivityId = activityId;
            proposal.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return created;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to convert proposal {ProposalId}", proposalId);
            return Failure("proposal.error_generic");
        }
    }

    private static ServiceResult<ActivityDto> Failure(string message)
        => ServiceResult<ActivityDto>.Failure(message);

    /// <summary>Opens the file of the first image, or returns <c>null</c> when there is none to copy.</summary>
    private FileStream? OpenCover(Proposal proposal)
    {
        var url = proposal.Images.OrderBy(i => i.SortOrder).FirstOrDefault()?.Image.Url;
        if (string.IsNullOrWhiteSpace(url))
            return null;

        var path = _fileService.GetFilePath(Path.GetFileName(url), FileCategory.ActivityImage);
        return File.Exists(path) ? File.OpenRead(path) : null;
    }

    /// <summary>The organizer picked the date, so they are available even without having said so.</summary>
    private static bool IsAvailable(Proposal proposal, ProposalInterest interest, DateOnly date)
        => interest.UserId == proposal.CreatedBy || interest.Availabilities.Any(a => a.Date == date);

    /// <summary>An activity has no link field, so the proposal's link is kept at the end of the text.</summary>
    private static string BuildDescription(Proposal proposal, ConvertProposalDto details)
    {
        var text = string.IsNullOrWhiteSpace(proposal.Description) ? details.Description!.Trim() : proposal.Description;
        return proposal.LinkUrl is null ? text : $"{text}\n\n{proposal.LinkUrl}";
    }

    private static CreateActivityDto BuildActivity(
        Proposal proposal, ConvertProposalDto details, DateTime startAt, FileStream? cover)
    {
        // The proposal's own place wins: what was given only fills a missing one.
        var place = proposal.Localisation;

        return new CreateActivityDto
        {
            Title = proposal.Title,
            Description = BuildDescription(proposal, details),
            EstimatedPrice = details.EstimatedPrice,
            MaxParticipants = details.MaxParticipants,
            RequiredEquipmentNames = details.RequiredEquipmentNames,
            SubActivities = details.SubActivities,
            StartAt = startAt,
            EndAt = startAt,
            Time = startAt.ToString("HH:mm", CultureInfo.InvariantCulture),
            Address = place is null ? details.Address : place.Address,
            MapLink = place is null ? details.MapLink : place.MapLink,
            VirtualUrl = place is null ? details.VirtualUrl : place.VirtualUrl,
            ChannelName = place is null ? details.ChannelName : place.ChannelName,
            ActivityImage = cover is null
                ? null
                : new FileUpload
                {
                    FileName = Path.GetFileName(cover.Name),
                    ContentType = "image/webp",
                    Length = cover.Length,
                    Stream = cover
                }
        };
    }
}
