namespace Friendout.Domain.Constants;

/// <summary>
/// Single source of truth for the size limits applied to user input. Used by the
/// validators, the services and the DTO / request attributes, so a limit is changed in
/// one place only.
/// </summary>
public static class ValidationLimits
{
    // Same as the database columns (varchar(191)); beyond that the save would fail with a generic error.

    /// <summary>Maximum length of the short text fields: titles, names and identifiers.</summary>
    public const int MaxNameLength = 191;

    /// <summary>Maximum length of an address, a Maps link or a virtual (invitation) link.</summary>
    public const int MaxLocalisationLength = 500;

    /// <summary>Maximum length of the name of an online channel or room.</summary>
    public const int MaxChannelNameLength = 100;

    /// <summary>Highest value accepted for the participant cap of an activity.</summary>
    public const int MaxParticipantsPerActivity = 10000;

    /// <summary>Maximum number of items in one equipment list (after trimming and removing duplicates).</summary>
    public const int MaxEquipmentListItems = 100;

    /// <summary>Maximum number of equipment lists a user can own.</summary>
    public const int MaxEquipmentListsPerUser = 50;

    /// <summary>
    /// Maximum length, in days, of the window over which a proposal collects availabilities. One year:
    /// every unchosen day inside the window is stored, so it cannot be left unbounded.
    /// </summary>
    public const int MaxProposalWindowDays = 366;

    /// <summary>Maximum number of images on one proposal. Kept low: every viewer downloads them all.</summary>
    public const int MaxProposalImages = 5;

    /// <summary>Maximum length of the optional external link of a proposal.</summary>
    public const int MaxProposalLinkLength = 500;
}
