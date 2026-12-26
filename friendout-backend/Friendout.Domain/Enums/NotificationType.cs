namespace Friendout.Domain.Enums;

/// <summary>
/// Defines the types of notifications that can be triggered in the system.
/// This is a domain concept — it belongs in the Domain layer, not Infrastructure.
/// </summary>
public enum NotificationType
{
    /// <summary>Triggered when an activity is modified.</summary>
    ActivityModified,

    /// <summary>Triggered when an activity is canceled.</summary>
    ActivityCanceled,

    /// <summary>Triggered as a reminder for an upcoming activity.</summary>
    ActivityReminder,

    /// <summary>Triggered when a user is invited to an activity.</summary>
    InvitationReceived,

    /// <summary>Triggered when a user account is deleted.</summary>
    AccountDeleted,

    /// <summary>Triggered when a user requests deletion of their personal data via the
    /// out-of-band (no-login-required) account deletion flow. Carries the confirmation link.</summary>
    AccountDeletionRequested,

    /// <summary>Triggered when an access request is approved by an admin.</summary>
    AccessRequestApproved,

    /// <summary>Triggered when an access request is denied by an admin.</summary>
    AccessRequestDenied,

    /// <summary>Triggered for admins when a new access request is submitted.</summary>
    AccessRequestReceived,

    /// <summary>General-purpose fallback notification.</summary>
    General,

    /// <summary>Triggered when an account deletion has been scheduled. Carries the date and the
    /// cancellation link.</summary>
    AccountDeletionScheduled,

    /// <summary>Triggered for the interested people when a proposal gets its date and becomes an
    /// activity.</summary>
    ProposalConfirmed,

    /// <summary>A proposal the person is interested in changed in a way that concerns them.</summary>
    ProposalModified
}
