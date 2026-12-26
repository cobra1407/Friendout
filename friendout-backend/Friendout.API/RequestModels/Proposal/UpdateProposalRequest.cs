namespace friendout_backend.RequestModels.Proposal;

/// <summary>
/// Request model for updating a proposal (multipart/form-data). Every field replaces the current
/// value; <see cref="CreateProposalRequest.Images"/> holds the pictures to add.
/// </summary>
public class UpdateProposalRequest : CreateProposalRequest
{
    /// <summary>Identifiers of the current images to remove, sent as a repeated field.</summary>
    public List<string>? RemovedImageIds { get; set; }
}
