using System;
using System.Linq;
using Friendout.Domain.DTOs.Activity;

namespace Friendout.Infrastructure.Utils;

/// <summary>
/// Business validation of an activity, applied by the service so that every entry point
/// (web API, MCP) gets the same rules.
/// </summary>
public static class ActivityValidator
{
    private const int MaxNameLength = 191;
    private const int MaxLocalisationLength = 500;
    private const int MaxChannelNameLength = 100;
    private const int MaxParticipantsLimit = 10000;

    /// <summary>
    /// How far in the past a new activity may start. Absorbs clock skew between client and
    /// server and the time a person spends filling the form, so "starting right now" still works.
    /// </summary>
    public static readonly TimeSpan PastStartTolerance = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Validation applied when an activity is CREATED: everything <see cref="Validate"/> checks,
    /// plus the activity must not start in the past. Not used on update, so the organizer can
    /// still edit an activity that already took place (fix a typo, change the description...).
    /// </summary>
    public static string? ValidateForCreation(IActivityInput input)
    {
        // Run the generic checks first: a default (unset) StartAt must keep its own message
        // instead of being reported as "in the past".
        var error = Validate(input);
        if (error is not null)
            return error;

        if (ToUtc(input.StartAt) < DateTime.UtcNow - PastStartTolerance)
            return "La date de debut ne peut pas etre dans le passe.";

        return null;
    }

    /// <summary>
    /// A Local value is converted; Utc and Unspecified are taken as UTC, which is how the rest
    /// of the app treats incoming dates.
    /// </summary>
    private static DateTime ToUtc(DateTime value)
        => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;

    /// <summary>
    /// Returns the first error found, or null when the input is valid.
    /// </summary>
    public static string? Validate(IActivityInput input)
    {
        if (input.StartAt == default)
            return "La date de debut est invalide.";
        if (input.EndAt < input.StartAt)
            return "La date de fin doit etre superieure ou egale a la date de debut.";
        if (input.EstimatedPrice.HasValue && input.EstimatedPrice.Value < 0)
            return "Le prix estime ne peut pas etre negatif.";
        if (input.MaxParticipants.HasValue && input.MaxParticipants.Value < 1)
            return "Le nombre maximum de participants doit etre d'au moins 1.";
        if (input.SubActivities.Any(sa => sa.Price.HasValue && sa.Price.Value < 0))
            return "Le prix d'une sous-activite ne peut pas etre negatif.";
        if (input.SubActivities.Any(sa => sa.EndTime <= sa.StartTime))
            return "L'heure de fin d'une sous-activite doit etre strictement apres l'heure de debut.";

        if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Trim().Length > MaxNameLength)
            return $"Le titre est obligatoire et limite a {MaxNameLength} caracteres.";
        if (string.IsNullOrWhiteSpace(input.Description))
            return "La description est obligatoire.";
        if (input.MaxParticipants > MaxParticipantsLimit)
            return $"Le nombre maximum de participants ne peut pas depasser {MaxParticipantsLimit}.";
        if (IsTooLong(input.Address, MaxLocalisationLength) ||
            IsTooLong(input.MapLink, MaxLocalisationLength) ||
            IsTooLong(input.VirtualUrl, MaxLocalisationLength))
            return $"Les champs de localisation sont limites a {MaxLocalisationLength} caracteres.";
        if (IsTooLong(input.ChannelName, MaxChannelNameLength))
            return $"Le nom du salon est limite a {MaxChannelNameLength} caracteres.";
        if (input.RequiredEquipmentNames.Any(name => IsTooLong(name, MaxNameLength)))
            return $"Le nom d'un equipement est limite a {MaxNameLength} caracteres.";

        foreach (var sub in input.SubActivities)
        {
            if (string.IsNullOrWhiteSpace(sub.Name) || sub.Name.Trim().Length > MaxNameLength)
                return $"Le nom d'une sous-activite est obligatoire et limite a {MaxNameLength} caracteres.";

            var localisationFields = new[] { sub.Address, sub.MapLink, sub.VirtualUrl };
            if (localisationFields.Any(value => IsTooLong(value, MaxLocalisationLength)))
                return $"Les champs de localisation sont limites a {MaxLocalisationLength} caracteres.";
            if (localisationFields.Count(value => !string.IsNullOrWhiteSpace(value)) > 1)
                return "Une sous-activite ne peut avoir qu'un seul type de localisation.";
            if (IsTooLong(sub.ChannelName, MaxChannelNameLength))
                return $"Le nom du salon est limite a {MaxChannelNameLength} caracteres.";
        }

        if (HasUnsafeLocalisationUrls(input.MapLink, input.VirtualUrl) ||
            input.SubActivities.Any(sa => HasUnsafeLocalisationUrls(sa.MapLink, sa.VirtualUrl)))
            return "localisation.error_url_protocol";

        return null;
    }

    private static bool IsTooLong(string? value, int maxLength)
        => value is not null && value.Trim().Length > maxLength;

    /// <summary>
    /// True when any user-supplied URL of a localisation is unsafe: the Maps link must be an
    /// http(s) URL, the virtual (invitation) link must be http(s) on a trusted platform.
    /// Must be applied to the main activity AND to every sub-activity.
    /// </summary>
    private static bool HasUnsafeLocalisationUrls(string? mapLink, string? virtualUrl)
        => !UrlSafety.IsHttpUrl(mapLink) || !UrlSafety.IsTrustedVirtualUrl(virtualUrl);
}
