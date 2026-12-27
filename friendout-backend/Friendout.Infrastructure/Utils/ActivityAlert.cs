using System;
using System.Collections.Generic;
using System.Linq;
using Friendout.Domain.Models;

namespace Friendout.Infrastructure.Utils;

/// <summary>
/// Decides whether an edited activity is worth telling the participants about, with the same idea
/// as for proposals: only what concerns them (when, where, how much, the programme). A new title,
/// text, picture, equipment list or participant cap would just be noise.
/// </summary>
public static class ActivityAlert
{
    /// <summary>The values of a place that matter to someone going there.</summary>
    public sealed record Place(string Address, string MapLink, string VirtualUrl, string ChannelName);

    /// <summary>A step of the programme. <c>Place</c> is null when it follows the activity's place.</summary>
    public sealed record Step(string Id, DateTime Start, DateTime End, double? Price, Place? Place);

    /// <summary>What the participants care about, read at one moment.</summary>
    public sealed record Snapshot(DateTime Start, DateTime? End, double? Price, Place Place, IReadOnlyList<Step> Steps);

    /// <summary>What differs between two snapshots.</summary>
    public sealed record Changes(bool Date, bool Place, bool Price, bool Programme)
    {
        /// <summary>True when the participants must be told.</summary>
        public bool Any => Date || Place || Price || Programme;

        /// <summary>One sentence listing the changes, in the recipient's language.</summary>
        /// <param name="locale">The recipient's locale.</param>
        /// <returns>The sentence.</returns>
        public string Describe(string locale)
        {
            var french = locale.StartsWith("fr", StringComparison.OrdinalIgnoreCase);
            var parts = new List<string>();

            if (Date)
                parts.Add(french ? "la date ou l'heure" : "the date or time");
            if (Place)
                parts.Add(french ? "le lieu" : "the place");
            if (Price)
                parts.Add(french ? "le prix" : "the price");
            if (Programme)
                parts.Add(french ? "le programme" : "the programme");

            return (french ? "Ce qui change : " : "What changed: ") + string.Join(", ", parts) + ".";
        }
    }

    /// <summary>
    /// Copies the values to compare. It must be called before the entities are edited, since they
    /// are changed in place.
    /// </summary>
    /// <param name="activity">The activity, with its place loaded.</param>
    /// <param name="subActivities">Its sub-activities, with their places loaded.</param>
    /// <returns>The snapshot.</returns>
    public static Snapshot Capture(Activity activity, IEnumerable<SubActivity> subActivities)
        => new(
            activity.StartAt,
            activity.EndAt,
            activity.EstimatedPrice,
            ToPlace(activity.Localisation),
            subActivities
                .Select(sa => new Step(
                    sa.Id,
                    sa.StartTime,
                    sa.EndTime,
                    sa.Price,
                    sa.LocalisationId == activity.LocalisationId ? null : ToPlace(sa.Localisation)))
                .ToList());

    /// <summary>Compares the activity before and after an edit.</summary>
    /// <param name="before">The snapshot taken before the edit.</param>
    /// <param name="after">The snapshot taken after the edit.</param>
    /// <returns>What changed.</returns>
    public static Changes Compare(Snapshot before, Snapshot after)
    {
        var previousSteps = before.Steps.ToDictionary(s => s.Id);
        var programmeChanged = before.Steps.Count != after.Steps.Count
            || after.Steps.Any(step => !previousSteps.TryGetValue(step.Id, out var previous)
                || !SameMoment(previous.Start, step.Start)
                || !SameMoment(previous.End, step.End)
                || previous.Price != step.Price
                || previous.Place != step.Place);

        return new Changes(
            Date: !SameMoment(before.Start, after.Start) || !SameMoment(before.End, after.End),
            Place: before.Place != after.Place,
            Price: before.Price != after.Price,
            Programme: programmeChanged);
    }

    /// <summary>Forms work to the minute: seconds lost on the way are not a change.</summary>
    private static bool SameMoment(DateTime? a, DateTime? b)
        => a.HasValue && b.HasValue
            ? (a.Value - b.Value).Duration() < TimeSpan.FromMinutes(1)
            : a.HasValue == b.HasValue;

    private static Place ToPlace(Localisation? localisation)
        => new(
            localisation?.Address?.Trim() ?? "",
            localisation?.MapLink?.Trim() ?? "",
            localisation?.VirtualUrl?.Trim() ?? "",
            localisation?.ChannelName?.Trim() ?? "");
}
