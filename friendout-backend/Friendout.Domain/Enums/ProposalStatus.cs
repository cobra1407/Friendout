namespace Friendout.Domain.Enums;

/// <summary>
/// The lifecycle of a proposal: it collects interest and availabilities while open, then ends
/// as an activity, canceled or expired.
/// </summary>
public enum ProposalStatus
{
    /// <summary>The proposal is collecting interest and availabilities.</summary>
    Open,

    /// <summary>The organizer picked a date and the proposal became an activity.</summary>
    Converted,

    /// <summary>The organizer canceled the proposal.</summary>
    Canceled,

    /// <summary>
    /// The deadline passed and the organizer did not confirm a date during the grace period:
    /// the proposal was closed automatically and will be deleted after a while.
    /// </summary>
    Expired
}
