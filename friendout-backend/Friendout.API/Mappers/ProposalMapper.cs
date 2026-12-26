using friendout_backend.RequestModels.Proposal;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Domain.Models;

namespace friendout_backend.Mappers;

/// <summary>
/// Converts proposal request models (web layer) into the DTOs of the service layer.
/// </summary>
public static class ProposalMapper
{
    /// <summary>
    /// Builds the DTO used to create a proposal. Empty image files are skipped; the order of
    /// the remaining ones is kept.
    /// </summary>
    /// <param name="request">The request received by the API.</param>
    /// <returns>The DTO to give to the service.</returns>
    public static CreateProposalDto ToCreateProposalDto(CreateProposalRequest request)
        => Map<CreateProposalDto>(request);

    /// <summary>
    /// Builds the DTO used to update a proposal, with the same handling of the images as at creation.
    /// </summary>
    /// <param name="request">The request received by the API.</param>
    /// <returns>The DTO to give to the service.</returns>
    public static UpdateProposalDto ToUpdateProposalDto(UpdateProposalRequest request)
    {
        var dto = Map<UpdateProposalDto>(request);
        dto.RemovedImageIds = request.RemovedImageIds ?? [];
        return dto;
    }

    private static TDto Map<TDto>(CreateProposalRequest request)
        where TDto : CreateProposalDto, new()
        => new()
        {
            Title = request.Title,
            Description = request.Description ?? string.Empty,
            WindowStart = request.WindowStart,
            WindowEnd = request.WindowEnd,
            ExcludedDays = request.ExcludedDays ?? [],
            ResponseDeadline = request.ResponseDeadline,
            LinkUrl = request.LinkUrl,
            Address = request.Address,
            MapLink = request.MapLink,
            VirtualUrl = request.VirtualUrl,
            ChannelName = request.ChannelName,
            Images = (request.Images ?? [])
                .Select(FileUploadMapper.ToFileUpload)
                .OfType<FileUpload>()
                .ToList()
        };
}
