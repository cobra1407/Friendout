namespace Friendout.Domain.Enums;

/// <summary>
/// The lifecycle of a proposal: it collects interest and availabilities while open, then ends
/// either as an activity or canceled.
/// </summary>
public enum ProposalStatus
{
    /// <summary>The proposal is collecting interest and availabilities.</summary>
    Open,

    /// <summary>The organizer picked a date and the proposal became an activity.</summary>
    Converted,

    /// <summary>The organizer canceled the proposal.</summary>
    Canceled
}
