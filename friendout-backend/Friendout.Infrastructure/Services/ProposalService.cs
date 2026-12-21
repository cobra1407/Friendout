using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Friendout.Domain.Context;
using Friendout.Domain.DTOs.Image;
using Friendout.Domain.DTOs.Localisation;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Domain.Enums;
using Friendout.Domain.Models;
using Friendout.Infrastructure.Enums;
using Friendout.Infrastructure.Interfaces;
using Friendout.Infrastructure.Utils;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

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
    private readonly ILogger<ProposalService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProposalService"/> class.
    /// </summary>
    /// <param name="db">The database context.</param>
    /// <param name="fileService">Stores and deletes proposal images.</param>
    /// <param name="logger">The logger.</param>
    public ProposalService(FriendoutDbContext db, IFileService fileService, ILogger<ProposalService> logger)
    {
        _db = db;
        _fileService = fileService;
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
                ? ServiceResult<ProposalDto>.Failure("Proposal not found")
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
                ResponseDeadline = dto.ResponseDeadline.HasValue ? ToUtc(dto.ResponseDeadline.Value) : null,
                LinkUrl = string.IsNullOrWhiteSpace(dto.LinkUrl) ? null : dto.LinkUrl.Trim(),
                Status = ProposalStatus.Open,
                CreatedBy = userId,
                CreatedAt = now,
                UpdatedAt = now
            };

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
                    await DeleteFilesQuietlyAsync(savedFiles);
                    return ServiceResult<ProposalDto>.Failure($"Image invalide : {ex.Message}");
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
    public async Task<ServiceResult<bool>> DeleteProposalAsync(string proposalId, string userId)
    {
        try
        {
            var proposal = await _db.Proposals
                .Include(p => p.Images).ThenInclude(pi => pi.Image)
                .Include(p => p.Localisation)
                .FirstOrDefaultAsync(p => p.Id == proposalId);

            if (proposal is null)
                return ServiceResult<bool>.Failure("Proposal not found");
            if (!string.Equals(proposal.CreatedBy, userId, StringComparison.Ordinal))
                return ServiceResult<bool>.Failure("You are not allowed to delete this proposal.");

            var fileNames = proposal.Images
                .Select(pi => FileNameFromUrl(pi.Image.Url))
                .OfType<string>()
                .ToList();

            // The database cascade removes the answers, availabilities and image links; the image
            // rows and the place are not owned by a cascade, so they are removed here.
            _db.Images.RemoveRange(proposal.Images.Select(pi => pi.Image));
            if (proposal.Localisation is not null)
                _db.Localisations.Remove(proposal.Localisation);
            _db.Proposals.Remove(proposal);
            await _db.SaveChangesAsync();

            // Files last: if the save above had failed, the proposal would still point at them.
            await DeleteFilesQuietlyAsync(fileNames);

            return ServiceResult<bool>.Success(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete proposal {ProposalId}", proposalId);
            return ServiceResult<bool>.Failure("An error occurred while deleting the proposal");
        }
    }

    /// <inheritdoc />
    public async Task<ServiceResult<ProposalDto>> SetInterestAsync(string proposalId, string userId, bool isInterested)
    {
        try
        {
            var proposal = await _db.Proposals.FirstOrDefaultAsync(p => p.Id == proposalId);
            if (proposal is null)
                return ServiceResult<ProposalDto>.Failure("Proposal not found");
            if (proposal.Status != ProposalStatus.Open)
                return ServiceResult<ProposalDto>.Failure("Cette proposition n'accepte plus de reponses.");
            if (!isInterested && proposal.CreatedBy == userId)
                return ServiceResult<ProposalDto>.Failure("L'organisateur participe forcement a sa proposition.");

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
                return ServiceResult<ProposalDto>.Failure("Proposal not found");
            if (proposal.Status != ProposalStatus.Open)
                return ServiceResult<ProposalDto>.Failure("Cette proposition n'accepte plus de reponses.");

            var validationError = ProposalValidator.ValidateAvailabilities(proposal.WindowStart, proposal.WindowEnd, days);
            if (validationError is not null)
                return ServiceResult<ProposalDto>.Failure(validationError);

            var interest = await _db.ProposalInterests
                .Include(i => i.Availabilities)
                .FirstOrDefaultAsync(i => i.ProposalId == proposalId && i.UserId == userId && i.IsInterested);
            if (interest is null)
                return ServiceResult<ProposalDto>.Failure("Indiquez d'abord que vous etes interesse.");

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

            var result = await LoadDtoAsync(proposalId, userId);
            return ServiceResult<ProposalDto>.Success(result!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save the availabilities for proposal {ProposalId}", proposalId);
            return ServiceResult<ProposalDto>.Failure("An error occurred while saving the availabilities");
        }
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
    private static Localisation? BuildLocalisation(CreateProposalDto dto)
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

    private static Localisation NewLocalisation(LocalisationType type, CreateProposalDto dto, string displayName)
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
