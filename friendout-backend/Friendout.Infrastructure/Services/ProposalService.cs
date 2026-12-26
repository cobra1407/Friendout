using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Friendout.Domain.Constants;
using Friendout.Domain.Context;
using Friendout.Domain.DTOs.Image;
using Friendout.Domain.DTOs.Localisation;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Enums;
using Friendout.Infrastructure.Interfaces;
using Friendout.Infrastructure.Options;
using Friendout.Infrastructure.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Friendout.Infrastructure.Services;

/// <summary>
/// Default implementation of <see cref="IProposalService"/>. Validation is delegated to
/// <see cref="ProposalValidator"/> so the web API and the MCP server share the same rules.
/// </summary>
public class ProposalService : IProposalService
{
    /// <summary>Longest display name the <c>localisations</c> table can hold.</summary>
    private const int MaxDisplayNameLength = 100;

    private readonly FriendoutDbContext _db;
    private readonly IFileService _fileService;
    private readonly INotificationDispatcher _notificationDispatcher;
    private readonly IActivitiesHubNotifier _hubNotifier;
    private readonly AppOptions _appOptions;
    private readonly ILogger<ProposalService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProposalService"/> class.
    /// </summary>
    /// <param name="db">The database context.</param>
    /// <param name="fileService">Stores and deletes proposal images.</param>
    /// <param name="notificationDispatcher">Tells the interested people about the changes that concern them.</param>
    /// <param name="hubNotifier">Pushes real-time updates to connected clients.</param>
    /// <param name="appOptions">The application options.</param>
    /// <param name="logger">The logger.</param>
    public ProposalService(
        FriendoutDbContext db,
        IFileService fileService,
        INotificationDispatcher notificationDispatcher,
        IActivitiesHubNotifier hubNotifier,
        IOptions<AppOptions> appOptions,
        ILogger<ProposalService> logger)
    {
        _db = db;
        _fileService = fileService;
        _notificationDispatcher = notificationDispatcher;
        _hubNotifier = hubNotifier;
        _appOptions = appOptions.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<List<ProposalDto>>> GetProposalsAsync(string userId)
    {
        try
        {
            var query = _db.Proposals
                .AsNoTracking()
                .Where(p => p.Status == ProposalStatus.Open)
                .OrderByDescending(p => p.CreatedAt);

            var proposals = await ProjectToDto(query, userId).ToListAsync();
            return ServiceResult<List<ProposalDto>>.Success(proposals);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve proposals");
            return ServiceResult<List<ProposalDto>>.Failure("An error occurred while retrieving proposals");
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ProposalDto>> GetProposalByIdAsync(string proposalId, string userId)
    {
        try
        {
            var proposal = await LoadDtoAsync(proposalId, userId);
            return proposal is null
                ? ServiceResult<ProposalDto>.Failure("proposal.error_not_found")
                : ServiceResult<ProposalDto>.Success(proposal);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve proposal {ProposalId}", proposalId);
            return ServiceResult<ProposalDto>.Failure("An error occurred while retrieving the proposal");
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ProposalDto>> CreateProposalAsync(CreateProposalDto dto, string userId)
    {
        // Files written to disk so far: removed again if the proposal ends up not being saved.
        var savedFiles = new List<string>();
        var saved = false;

        try
        {
            // Validate everything before any side effect (image upload, DB writes).
            var now = DateTime.UtcNow;
            var validationError = ProposalValidator.ValidateForCreation(dto, now);
            if (validationError is not null)
                return ServiceResult<ProposalDto>.Failure(validationError);

            var proposal = new Proposal
            {
                Id = Guid.NewGuid().ToString(),
                Title = dto.Title.Trim(),
                Description = dto.Description.Trim(),
                WindowStart = dto.WindowStart,
                WindowEnd = dto.WindowEnd,
                ResponseDeadline = dto.ResponseDeadline.HasValue
                    ? ToUtc(dto.ResponseDeadline.Value)
                    : ProposalPolicy.DefaultResponseDeadline(now, dto.WindowStart, dto.WindowEnd),
                LinkUrl = string.IsNullOrWhiteSpace(dto.LinkUrl) ? null : dto.LinkUrl.Trim(),
                Status = ProposalStatus.Open,
                CreatedBy = userId,
                CreatedAt = now,
                UpdatedAt = now
            };

            foreach (var excludedDay in dto.ExcludedDays.Distinct())
                proposal.ExcludedDays.Add(new ProposalExcludedDay { ProposalId = proposal.Id, Date = excludedDay });

            var localisation = BuildLocalisation(dto);
            if (localisation is not null)
            {
                _db.Localisations.Add(localisation);
                proposal.LocalisationId = localisation.Id;
            }

            for (var position = 0; position < dto.Images.Count; position++)
            {
                var upload = dto.Images[position];

                string fileName;
                try { fileName = await _fileService.SaveFileAsync(upload, FileCategory.ActivityImage); }
                catch (ArgumentException ex)
                {
                    _logger.LogInformation(ex, "Rejected an invalid proposal image");
                    await DeleteFilesQuietlyAsync(savedFiles);
                    return ServiceResult<ProposalDto>.Failure("proposal.error_image_invalid");
                }
                savedFiles.Add(fileName);

                var image = new Image
                {
                    Id = Guid.NewGuid().ToString(),
                    Url = _fileService.GetFileUrl(fileName, FileCategory.ActivityImage),
                    Name = upload.FileName,
                    MimeType = upload.ContentType,
                    Size = upload.Length,
                    CreatedBy = userId
                };
                _db.Images.Add(image);
                proposal.Images.Add(new ProposalImage { ProposalId = proposal.Id, ImageId = image.Id, SortOrder = position });
            }

            // The organizer is interested by definition, and their availabilities are needed to
            // find a date, so they get an answer row from the start.
            proposal.Interests.Add(new ProposalInterest
            {
                ProposalId = proposal.Id,
                UserId = userId,
                IsInterested = true,
                CreatedAt = now,
                UpdatedAt = now
            });

            _db.Proposals.Add(proposal);
            await _db.SaveChangesAsync();
            saved = true;

            await _hubNotifier.NotifyProposalChangedAsync(proposal.Id);

            var created = await LoadDtoAsync(proposal.Id, userId);
            return ServiceResult<ProposalDto>.Success(created!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create proposal");
            if (!saved)
                await DeleteFilesQuietlyAsync(savedFiles);
            return ServiceResult<ProposalDto>.Failure("An error occurred while creating the proposal");
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ProposalDto>> UpdateProposalAsync(string proposalId, UpdateProposalDto dto, string userId)
    {
        // New files written to disk so far: removed again if the change ends up not being saved.
        var savedFiles = new List<string>();
        var saved = false;

        try
        {
            var proposal = await _db.Proposals
                .Include(p => p.ExcludedDays)
                .Include(p => p.Images).ThenInclude(pi => pi.Image)
                .Include(p => p.Localisation)
                .Include(p => p.Interests).ThenInclude(i => i.Availabilities)
                .FirstOrDefaultAsync(p => p.Id == proposalId);

            if (proposal is null)
                return ServiceResult<ProposalDto>.Failure("proposal.error_not_found");
            if (!string.Equals(proposal.CreatedBy, userId, StringComparison.Ordinal))
                return ServiceResult<ProposalDto>.Failure("proposal.error_not_organizer");
            if (proposal.Status != ProposalStatus.Open)
                return ServiceResult<ProposalDto>.Failure("proposal.error_closed");

            var now = DateTime.UtcNow;
            var validationError = ProposalValidator.ValidateForUpdate(
                dto, proposal.WindowStart, proposal.WindowEnd, proposal.ResponseDeadline, now);
            if (validationError is not null)
                return ServiceResult<ProposalDto>.Failure(validationError);

            var removedImages = proposal.Images.Where(pi => dto.RemovedImageIds.Contains(pi.ImageId)).ToList();
            var keptImages = proposal.Images.Except(removedImages).OrderBy(pi => pi.SortOrder).ToList();
            if (keptImages.Count + dto.Images.Count > ValidationLimits.MaxProposalImages)
                return ServiceResult<ProposalDto>.Failure("proposal.error_too_many_images");

            for (var position = 0; position < keptImages.Count; position++)
                keptImages[position].SortOrder = position;

            for (var index = 0; index < dto.Images.Count; index++)
            {
                var upload = dto.Images[index];

                string fileName;
                try { fileName = await _fileService.SaveFileAsync(upload, FileCategory.ActivityImage); }
                catch (ArgumentException ex)
                {
                    _logger.LogInformation(ex, "Rejected an invalid proposal image");
                    await DeleteFilesQuietlyAsync(savedFiles);
                    return ServiceResult<ProposalDto>.Failure("proposal.error_image_invalid");
                }
                savedFiles.Add(fileName);

                var image = new Image
                {
                    Id = Guid.NewGuid().ToString(),
                    Url = _fileService.GetFileUrl(fileName, FileCategory.ActivityImage),
                    Name = upload.FileName,
                    MimeType = upload.ContentType,
                    Size = upload.Length,
                    CreatedBy = userId
                };
                _db.Images.Add(image);
                _db.Add(new ProposalImage { ProposalId = proposal.Id, ImageId = image.Id, SortOrder = keptImages.Count + index });
            }

            // What the interested people will be told about, read before the values are replaced.
            var today = DateOnly.FromDateTime(now);
            var previousDays = PossibleDays(
                proposal.WindowStart, proposal.WindowEnd, proposal.ExcludedDays.Select(e => e.Date), today);
            var newDays = PossibleDays(dto.WindowStart, dto.WindowEnd, dto.ExcludedDays, today);
            var previousDeadline = proposal.ResponseDeadline;
            var placeChanged = !IsSamePlace(proposal.Localisation, dto);
            var startChanged = proposal.WindowStart != dto.WindowStart;

            var removedFiles = removedImages
                .Select(pi => FileNameFromUrl(pi.Image.Url))
                .OfType<string>()
                .ToList();
            _db.RemoveRange(removedImages);
            _db.Images.RemoveRange(removedImages.Select(pi => pi.Image));

            proposal.Title = dto.Title.Trim();
            proposal.Description = dto.Description.Trim();
            proposal.LinkUrl = string.IsNullOrWhiteSpace(dto.LinkUrl) ? null : dto.LinkUrl.Trim();
            proposal.WindowStart = dto.WindowStart;
            proposal.WindowEnd = dto.WindowEnd;
            if (dto.ResponseDeadline.HasValue)
                proposal.ResponseDeadline = ToUtc(dto.ResponseDeadline.Value);
            // A window made shorter or moved earlier must not leave a deadline that is now too late.
            else if (DateOnly.FromDateTime(proposal.ResponseDeadline) > dto.WindowEnd
                || (startChanged && DateOnly.FromDateTime(proposal.ResponseDeadline)
                    > ProposalPolicy.LatestResponseDeadlineDay(now, dto.WindowStart)))
                proposal.ResponseDeadline = ProposalPolicy.DefaultResponseDeadline(now, dto.WindowStart, dto.WindowEnd);
            proposal.UpdatedAt = now;

            // Only what changes is touched: a day removed and added again would hit the unique index.
            var excludedDays = dto.ExcludedDays.ToHashSet();
            _db.RemoveRange(proposal.ExcludedDays.Where(e => !excludedDays.Contains(e.Date)).ToList());
            foreach (var day in excludedDays.Except(proposal.ExcludedDays.Select(e => e.Date)).ToList())
                _db.Add(new ProposalExcludedDay { ProposalId = proposal.Id, Date = day });

            // Availabilities on days that can no longer be chosen are dropped, the others are kept.
            _db.ProposalAvailabilities.RemoveRange(proposal.Interests
                .SelectMany(i => i.Availabilities)
                .Where(a => a.Date < dto.WindowStart || a.Date > dto.WindowEnd || excludedDays.Contains(a.Date))
                .ToList());

            if (placeChanged)
            {
                var previous = proposal.Localisation;
                var localisation = BuildLocalisation(dto);
                if (localisation is not null)
                    _db.Localisations.Add(localisation);
                proposal.Localisation = localisation;
                proposal.LocalisationId = localisation?.Id;
                if (previous is not null)
                    _db.Localisations.Remove(previous);
            }

            await _db.SaveChangesAsync();
            saved = true;

            // Files last: if the save had failed, the proposal would still point at them.
            await DeleteFilesQuietlyAsync(removedFiles);

            await _hubNotifier.NotifyProposalChangedAsync(proposal.Id);

            // Only what concerns them: a new title, text, link or picture would just be noise.
            var changes = new ProposalChanges(
                DaysAdded: newDays.Except(previousDays).Any(),
                DaysRemoved: previousDays.Except(newDays).Any(),
                PlaceChanged: placeChanged,
                DeadlineEarlier: previousDeadline - proposal.ResponseDeadline >= TimeSpan.FromMinutes(1));
            if (changes.Any)
                await NotifyChangesAsync(proposal, changes);

            var updated = await LoadDtoAsync(proposalId, userId);
            return ServiceResult<ProposalDto>.Success(updated!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update proposal {ProposalId}", proposalId);
            if (!saved)
                await DeleteFilesQuietlyAsync(savedFiles);
            return ServiceResult<ProposalDto>.Failure("An error occurred while updating the proposal");
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<bool>> DeleteProposalAsync(string proposalId, string userId)
    {
        try
        {
            var proposal = await _db.Proposals
                .Include(p => p.Images).ThenInclude(pi => pi.Image)
                .Include(p => p.Localisation)
                .FirstOrDefaultAsync(p => p.Id == proposalId);

            if (proposal is null)
                return ServiceResult<bool>.Failure("proposal.error_not_found");
            if (!string.Equals(proposal.CreatedBy, userId, StringComparison.Ordinal))
                return ServiceResult<bool>.Failure("proposal.error_not_organizer");

            await RemoveProposalAsync(proposal);
            await _hubNotifier.NotifyProposalChangedAsync(proposalId);

            return ServiceResult<bool>.Success(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete proposal {ProposalId}", proposalId);
            return ServiceResult<bool>.Failure("An error occurred while deleting the proposal");
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<List<ProposalDateSuggestionDto>>> GetBestDatesAsync(string proposalId, string userId)
    {
        try
        {
            var proposal = await _db.Proposals
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == proposalId);

            if (proposal is null)
                return ServiceResult<List<ProposalDateSuggestionDto>>.Failure("proposal.error_not_found");
            if (!string.Equals(proposal.CreatedBy, userId, StringComparison.Ordinal))
                return ServiceResult<List<ProposalDateSuggestionDto>>.Failure("proposal.error_not_organizer");
            if (proposal.Status != ProposalStatus.Open)
                return ServiceResult<List<ProposalDateSuggestionDto>>.Failure("proposal.error_closed");

            var interests = await _db.ProposalInterests
                .AsNoTracking()
                .Where(i => i.ProposalId == proposalId && i.IsInterested)
                .OrderBy(i => i.CreatedAt)
                .Select(i => new
                {
                    i.UserId,
                    i.User.Name,
                    Submitted = i.AvailabilitySubmittedAt != null,
                    Days = i.Availabilities.Select(a => new { a.Date, a.DayParts }).ToList()
                })
                .ToListAsync();

            var participants = interests
                .Select(i => new ProposalDateFinder.Participant(
                    i.UserId,
                    i.Name,
                    i.UserId == proposal.CreatedBy,
                    i.Submitted,
                    i.Days.ToDictionary(d => d.Date, d => d.DayParts)))
                .ToList();

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var suggestions = ProposalDateFinder.FindBestDates(proposal.WindowStart, proposal.WindowEnd, participants, today);
            return ServiceResult<List<ProposalDateSuggestionDto>>.Success(suggestions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to compute the best dates of proposal {ProposalId}", proposalId);
            return ServiceResult<List<ProposalDateSuggestionDto>>.Failure("An error occurred while computing the best dates");
        }
    }

    /// <inheritdoc />
    public async Task<int> ExpireOverdueProposalsAsync()
    {
        var now = DateTime.UtcNow;
        var limit = now.AddDays(-ProposalPolicy.OrganizerGraceDays);

        var overdue = await _db.Proposals
            .Where(p => p.Status == ProposalStatus.Open && p.ResponseDeadline < limit)
            .ToListAsync();

        foreach (var proposal in overdue)
        {
            proposal.Status = ProposalStatus.Expired;
            // UpdatedAt doubles as "expired at": the purge counts its retention from it.
            proposal.UpdatedAt = now;
        }

        if (overdue.Count > 0)
            await _db.SaveChangesAsync();

        foreach (var proposal in overdue)
            await _hubNotifier.NotifyProposalChangedAsync(proposal.Id);

        return overdue.Count;
    }

    /// <inheritdoc />
    public async Task<int> PurgeExpiredProposalsAsync()
    {
        var limit = DateTime.UtcNow.AddDays(-ProposalPolicy.ExpiredRetentionDays);

        var expired = await _db.Proposals
            .Include(p => p.Images).ThenInclude(pi => pi.Image)
            .Include(p => p.Localisation)
            .Where(p => p.Status == ProposalStatus.Expired && p.UpdatedAt < limit)
            .ToListAsync();

        var purged = 0;
        foreach (var proposal in expired)
        {
            try
            {
                await RemoveProposalAsync(proposal);
                purged++;
            }
            catch (Exception ex)
            {
                // One failing proposal must not block the others; it will be retried next run.
                _logger.LogError(ex, "Failed to purge the expired proposal {ProposalId}", proposal.Id);
            }
        }

        return purged;
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ProposalDto>> SetInterestAsync(string proposalId, string userId, bool isInterested)
    {
        try
        {
            var proposal = await _db.Proposals.FirstOrDefaultAsync(p => p.Id == proposalId);
            if (proposal is null)
                return ServiceResult<ProposalDto>.Failure("proposal.error_not_found");
            if (proposal.Status != ProposalStatus.Open)
                return ServiceResult<ProposalDto>.Failure("proposal.error_closed");
            if (IsDeadlinePassedFor(proposal, userId))
                return ServiceResult<ProposalDto>.Failure(DeadlinePassedMessage);
            if (!isInterested && proposal.CreatedBy == userId)
                return ServiceResult<ProposalDto>.Failure("proposal.error_organizer_cannot_decline");

            var interest = await _db.ProposalInterests
                .Include(i => i.Availabilities)
                .FirstOrDefaultAsync(i => i.ProposalId == proposalId && i.UserId == userId);

            var now = DateTime.UtcNow;
            if (interest is null)
            {
                interest = new ProposalInterest { ProposalId = proposalId, UserId = userId, CreatedAt = now };
                _db.ProposalInterests.Add(interest);
            }

            interest.IsInterested = isInterested;
            interest.UpdatedAt = now;

            // Someone who declines no longer has availabilities, and is back to "not answered".
            if (!isInterested)
            {
                _db.ProposalAvailabilities.RemoveRange(interest.Availabilities);
                interest.AvailabilitySubmittedAt = null;
            }

            await _db.SaveChangesAsync();
            await _hubNotifier.NotifyProposalChangedAsync(proposalId);

            var result = await LoadDtoAsync(proposalId, userId);
            return ServiceResult<ProposalDto>.Success(result!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save the interest in proposal {ProposalId}", proposalId);
            return ServiceResult<ProposalDto>.Failure("An error occurred while saving the answer");
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ProposalDto>> SubmitAvailabilitiesAsync(string proposalId, string userId, List<ProposalAvailabilityDayDto> days)
    {
        try
        {
            var proposal = await _db.Proposals.FirstOrDefaultAsync(p => p.Id == proposalId);
            if (proposal is null)
                return ServiceResult<ProposalDto>.Failure("proposal.error_not_found");
            if (proposal.Status != ProposalStatus.Open)
                return ServiceResult<ProposalDto>.Failure("proposal.error_closed");
            if (IsDeadlinePassedFor(proposal, userId))
                return ServiceResult<ProposalDto>.Failure(DeadlinePassedMessage);

            var excludedDays = await _db.ProposalExcludedDays
                .AsNoTracking()
                .Where(e => e.ProposalId == proposalId)
                .Select(e => e.Date)
                .ToListAsync();

            var validationError = ProposalValidator.ValidateAvailabilities(proposal.WindowStart, proposal.WindowEnd, days, excludedDays);
            if (validationError is not null)
                return ServiceResult<ProposalDto>.Failure(validationError);

            var interest = await _db.ProposalInterests
                .Include(i => i.Availabilities)
                .FirstOrDefaultAsync(i => i.ProposalId == proposalId && i.UserId == userId && i.IsInterested);
            if (interest is null)
                return ServiceResult<ProposalDto>.Failure("proposal.error_not_interested");

            // Update in place rather than delete-and-reinsert: removing and re-adding the same day
            // in one save could hit the unique (interest, day) index depending on statement order.
            var wanted = days.ToDictionary(d => d.Date, d => d.DayParts);
            foreach (var existing in interest.Availabilities.ToList())
            {
                if (wanted.TryGetValue(existing.Date, out var parts))
                {
                    existing.DayParts = parts;
                    wanted.Remove(existing.Date);
                }
                else
                {
                    _db.ProposalAvailabilities.Remove(existing);
                }
            }
            foreach (var (date, parts) in wanted)
            {
                _db.ProposalAvailabilities.Add(new ProposalAvailability { InterestId = interest.Id, Date = date, DayParts = parts });
            }

            var now = DateTime.UtcNow;
            interest.AvailabilitySubmittedAt = now;
            interest.UpdatedAt = now;
            await _db.SaveChangesAsync();
            await _hubNotifier.NotifyProposalChangedAsync(proposalId);

            var result = await LoadDtoAsync(proposalId, userId);
            return ServiceResult<ProposalDto>.Success(result!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save the availabilities for proposal {ProposalId}", proposalId);
            return ServiceResult<ProposalDto>.Failure("An error occurred while saving the availabilities");
        }
    }

    private sealed record ProposalChanges(bool DaysAdded, bool DaysRemoved, bool PlaceChanged, bool DeadlineEarlier)
    {
        public bool Any => DaysAdded || DaysRemoved || PlaceChanged || DeadlineEarlier;
    }

    /// <summary>The days still to come that people can choose.</summary>
    private static HashSet<DateOnly> PossibleDays(
        DateOnly start, DateOnly end, IEnumerable<DateOnly> excluded, DateOnly today)
    {
        var days = new HashSet<DateOnly>();
        for (var day = start > today ? start : today; day <= end; day = day.AddDays(1))
            days.Add(day);

        days.ExceptWith(excluded);
        return days;
    }

    /// <summary>
    /// Tells the interested people, except the organizer, what changed. The sending itself is not
    /// awaited, and a failure here never fails the update, which is already saved.
    /// </summary>
    private async Task NotifyChangesAsync(Proposal proposal, ProposalChanges changes)
    {
        try
        {
            var organizerName = await _db.Users
                .AsNoTracking()
                .Where(u => u.Id == proposal.CreatedBy)
                .Select(u => u.Name)
                .FirstOrDefaultAsync();

            var recipients = await _db.ProposalInterests
                .AsNoTracking()
                .Where(i => i.ProposalId == proposal.Id && i.IsInterested && i.UserId != proposal.CreatedBy)
                .Select(i => new { i.UserId, i.User.Name, Locale = i.User.Preferences != null ? i.User.Preferences.Locale : "en" })
                .ToListAsync();

            foreach (var recipient in recipients)
            {
                var data = new Dictionary<string, string>
                {
                    { "UserName", recipient.Name },
                    { "ActivityName", proposal.Title },
                    { "OrganizerName", organizerName ?? "" },
                    { "Changes", DescribeChanges(changes, recipient.Locale) },
                    { "AppUrl", _appOptions.Url },
                    { "ProposalId", proposal.Id },
                    { "Locale", recipient.Locale }
                };

                _ = _notificationDispatcher.DispatchNotificationAsync(
                    Guid.Parse(recipient.UserId), NotificationType.ProposalModified, data);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to notify the changes of proposal {ProposalId}", proposal.Id);
        }
    }

    /// <summary>Says what changed: the email templates have no conditions.</summary>
    private static string DescribeChanges(ProposalChanges changes, string locale)
    {
        var french = locale.StartsWith("fr", StringComparison.OrdinalIgnoreCase);
        var parts = new List<string>();

        if (changes.DaysAdded)
            parts.Add(french ? "des jours ont été ajoutés" : "days were added");
        if (changes.DaysRemoved)
            parts.Add(french ? "des jours ont été retirés" : "days were removed");
        if (changes.PlaceChanged)
            parts.Add(french ? "le lieu a changé" : "the place changed");
        if (changes.DeadlineEarlier)
            parts.Add(french ? "la date limite de réponse a été avancée" : "the answer deadline is now earlier");

        var text = (french ? "Ce qui change : " : "What changed: ") + string.Join(", ", parts) + ".";
        if (changes.DaysAdded || changes.DaysRemoved)
            text += french ? " Vérifiez vos disponibilités." : " Check your availabilities.";

        return text;
    }

    private const string DeadlinePassedMessage = "proposal.error_deadline_passed";

    /// <summary>After the deadline only the organizer can still answer: they need their own availabilities to confirm a date.</summary>
    private static bool IsDeadlinePassedFor(Proposal proposal, string userId)
        => proposal.CreatedBy != userId && proposal.ResponseDeadline < DateTime.UtcNow;

    /// <summary>
    /// Removes a proposal whose images and place are already loaded, then its files. The database
    /// cascade removes the answers, availabilities and image links; the image rows and the place are
    /// not owned by a cascade, so they are removed here.
    /// </summary>
    private async Task RemoveProposalAsync(Proposal proposal)
    {
        var fileNames = proposal.Images
            .Select(pi => FileNameFromUrl(pi.Image.Url))
            .OfType<string>()
            .ToList();

        _db.Images.RemoveRange(proposal.Images.Select(pi => pi.Image));
        if (proposal.Localisation is not null)
            _db.Localisations.Remove(proposal.Localisation);
        _db.Proposals.Remove(proposal);
        await _db.SaveChangesAsync();

        // Files last: if the save above had failed, the proposal would still point at them.
        await DeleteFilesQuietlyAsync(fileNames);
    }

    private Task<ProposalDto?> LoadDtoAsync(string proposalId, string userId)
        => ProjectToDto(_db.Proposals.AsNoTracking().Where(p => p.Id == proposalId), userId)
            .FirstOrDefaultAsync();

    /// <summary>
    /// The single mapping from proposals to DTOs, translated to SQL, used by the list, the details
    /// and the results of every change so they all show the same thing.
    /// </summary>
    private static IQueryable<ProposalDto> ProjectToDto(IQueryable<Proposal> query, string userId)
        => query.Select(p => new ProposalDto
        {
            Id = p.Id,
            Title = p.Title,
            Description = p.Description,
            WindowStart = p.WindowStart,
            WindowEnd = p.WindowEnd,
            ExcludedDays = p.ExcludedDays.OrderBy(e => e.Date).Select(e => e.Date).ToList(),
            ResponseDeadline = p.ResponseDeadline,
            Status = p.Status,
            LinkUrl = p.LinkUrl,
            Localisation = p.Localisation == null ? null : new LocalisationDto
            {
                Type = p.Localisation.Type,
                Address = p.Localisation.Address,
                MapLink = p.Localisation.MapLink,
                VirtualUrl = p.Localisation.VirtualUrl,
                ChannelName = p.Localisation.ChannelName,
                DisplayName = p.Localisation.DisplayName
            },
            Images = p.Images
                .OrderBy(pi => pi.SortOrder)
                .Select(pi => new ImageDto { Id = pi.Image.Id, Url = pi.Image.Url, AltText = pi.Image.Name })
                .ToList(),
            CreatedBy = p.Creator.Name,
            IsOrganizer = p.CreatedBy == userId,
            ConvertedActivityId = p.ConvertedActivityId,
            InterestedCount = p.Interests.Count(i => i.IsInterested),
            AnsweredCount = p.Interests.Count(i => i.IsInterested && i.AvailabilitySubmittedAt != null),
            Participants = p.Interests
                .Where(i => i.IsInterested)
                .OrderBy(i => i.CreatedAt)
                .Select(i => new ProposalParticipantDto
                {
                    Username = i.User.Name,
                    AvatarUrl = i.User.AvatarUrl,
                    HasSubmittedAvailability = i.AvailabilitySubmittedAt != null
                })
                .ToList(),
            MyInterest = p.Interests.Where(i => i.UserId == userId).Select(i => (bool?)i.IsInterested).FirstOrDefault(),
            MyAvailabilitySubmittedAt = p.Interests.Where(i => i.UserId == userId).Select(i => i.AvailabilitySubmittedAt).FirstOrDefault(),
            MyAvailabilities = p.Interests
                .Where(i => i.UserId == userId)
                .SelectMany(i => i.Availabilities)
                .OrderBy(a => a.Date)
                .Select(a => new ProposalAvailabilityDayDto { Date = a.Date, DayParts = a.DayParts })
                .ToList(),
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        });

    /// <summary>
    /// Builds the optional place from the DTO, or <c>null</c> when none was given. The validator
    /// guarantees at most one of the three fields is filled. The display name is deliberately simple:
    /// the place is only resolved (reverse geocoding of map links) when the proposal becomes an activity.
    /// </summary>
    private static Localisation? BuildLocalisation(IProposalInput dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Address))
            return NewLocalisation(LocalisationType.Address, dto, dto.Address.Trim());
        if (!string.IsNullOrWhiteSpace(dto.MapLink))
            return NewLocalisation(LocalisationType.MapLink, dto, "Lieu sur la carte");
        if (!string.IsNullOrWhiteSpace(dto.VirtualUrl))
            return NewLocalisation(LocalisationType.Virtual, dto,
                string.IsNullOrWhiteSpace(dto.ChannelName) ? "Lieu virtuel" : dto.ChannelName.Trim());

        return null;
    }

    /// <summary>Whether the place given is the one already saved, so it can be left as it is.</summary>
    private static bool IsSamePlace(Localisation? current, IProposalInput dto)
    {
        static bool Same(string? a, string? b)
            => string.Equals(a?.Trim() ?? "", b?.Trim() ?? "", StringComparison.Ordinal);

        return Same(current?.Address, dto.Address)
            && Same(current?.MapLink, dto.MapLink)
            && Same(current?.VirtualUrl, dto.VirtualUrl)
            && Same(current?.ChannelName, dto.ChannelName);
    }

    private static Localisation NewLocalisation(LocalisationType type, IProposalInput dto, string displayName)
        => new()
        {
            Id = Guid.NewGuid().ToString(),
            Type = type,
            Address = dto.Address,
            MapLink = dto.MapLink,
            VirtualUrl = dto.VirtualUrl,
            ChannelName = dto.ChannelName,
            DisplayName = displayName.Length > MaxDisplayNameLength ? displayName[..MaxDisplayNameLength] : displayName
        };

    /// <summary>Same convention as the activity images: the file name is the last segment of the URL.</summary>
    private static string? FileNameFromUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        var parts = url.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[^1] : null;
    }

    /// <summary>Deletes files without ever throwing: a file left behind is harmless, a failed request is not.</summary>
    private async Task DeleteFilesQuietlyAsync(IEnumerable<string> fileNames)
    {
        foreach (var fileName in fileNames)
        {
            try { await _fileService.DeleteFileAsync(fileName, FileCategory.ActivityImage); }
            catch (Exception ex) { _logger.LogWarning(ex, "Could not delete the file {FileName}", fileName); }
        }
    }

    /// <summary>A Local value is converted; Utc and Unspecified are taken as UTC, like the rest of the app.</summary>
    private static DateTime ToUtc(DateTime value)
        => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;
}
