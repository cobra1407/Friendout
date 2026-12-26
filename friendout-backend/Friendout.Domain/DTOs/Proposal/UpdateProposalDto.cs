namespace Friendout.Domain.DTOs.Proposal;

/// <summary>
/// DTO used to update a proposal: the same fields as at creation, all of them replaced.
/// <see cref="CreateProposalDto.Images"/> holds the pictures to ADD, after the ones kept.
/// A <c>null</c> response deadline keeps the current one.
/// </summary>
public class UpdateProposalDto : CreateProposalDto
{
    /// <summary>Identifiers of the current images to remove.</summary>
    public List<string> RemovedImageIds { get; set; } = new();
}
