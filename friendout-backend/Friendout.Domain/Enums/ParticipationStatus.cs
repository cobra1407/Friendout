namespace Friendout.Domain.Enums
{
    /// <summary>
    /// A user's answer to an activity (or sub-activity) invitation.
    /// </summary>
    public enum ParticipationStatus
    {
        /// <summary>The user confirmed they will take part.</summary>
        Participating,

        /// <summary>The user may take part.</summary>
        Maybe,

        /// <summary>The user will not take part.</summary>
        NotParticipating
    }
}
