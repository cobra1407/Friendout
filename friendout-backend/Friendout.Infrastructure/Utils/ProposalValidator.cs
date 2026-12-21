using System;
using System.Collections.Generic;
using System.Linq;
using Friendout.Domain.Constants;
using Friendout.Domain.DTOs.Proposal;
using Friendout.Domain.Enums;
using static Friendout.Domain.Constants.ValidationLimits;

namespace Friendout.Infrastructure.Utils;

/// <summary>
/// Business validation of a proposal and of the availabilities given to it, applied by the
/// service so that every entry point (web API, MCP) gets the same rules. Messages follow the
/// convention of <see cref="ActivityValidator"/>: French text, or an i18n key for URL errors.
/// </summary>
public static class ProposalValidator
{
    /// <summary>
    /// How far in the past a response deadline may be. Absorbs clock skew between client and server.
    /// </summary>
    public static readonly TimeSpan PastDeadlineTolerance = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Validation applied when a proposal is CREATED: everything <see cref="Validate"/> checks, plus
    /// the window must not start in the past, the deadline must not be in the past and the number
    /// of images is capped. Not used on update, so an organizer can still fix a proposal whose
    /// window has already begun.
    /// </summary>
    /// <param name="input">The proposal to create.</param>
    /// <param name="nowUtc">The current moment (UTC), passed in so the rules can be tested.</param>
    /// <returns>The first error found, or <c>null</c> when the proposal is valid.</returns>
    public static string? ValidateForCreation(CreateProposalDto input, DateTime nowUtc)
    {
        // Generic checks first: a default (unset) window must keep its own message
        // instead of being reported as "in the past".
        var error = Validate(input);
        if (error is not null)
            return error;

        // One day of tolerance: "today" is computed in UTC, and the user may already be in the
        // next day (or still in the previous one) depending on their time zone.
        var today = DateOnly.FromDateTime(nowUtc);
        if (input.WindowEnd < today)
            return "La periode ne peut pas se terminer dans le passe.";
        if (input.WindowStart < today.AddDays(-1))
            return "La periode ne peut pas commencer dans le passe.";

        if (input.ResponseDeadline.HasValue && ToUtc(input.ResponseDeadline.Value) < nowUtc - PastDeadlineTolerance)
            return "L'echeance de reponse ne peut pas etre dans le passe.";

        if (input.ResponseDeadline.HasValue && ToUtc(input.ResponseDeadline.Value) > nowUtc.AddDays(ProposalPolicy.MaxResponseDeadlineDays))
            return $"L'echeance de reponse ne peut pas depasser {ProposalPolicy.MaxResponseDeadlineDays} jours.";

        if (input.Images.Count > MaxProposalImages)
            return $"Une proposition est limitee a {MaxProposalImages} images.";

        return null;
    }

    /// <summary>
    /// Returns the first error found in the fields shared by creation and update, or <c>null</c>
    /// when the input is valid.
    /// </summary>
    /// <param name="input">The proposal fields to check.</param>
    /// <returns>The first error found, or <c>null</c>.</returns>
    public static string? Validate(IProposalInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title) || input.Title.Trim().Length > MaxNameLength)
            return $"Le titre est obligatoire et limite a {MaxNameLength} caracteres.";
        if (string.IsNullOrWhiteSpace(input.Description))
            return "La description est obligatoire.";

        if (input.WindowStart == default || input.WindowEnd == default)
            return "La periode de disponibilites est invalide.";
        if (input.WindowEnd < input.WindowStart)
            return "La fin de la periode doit etre superieure ou egale au debut.";
        if (input.WindowEnd.DayNumber - input.WindowStart.DayNumber + 1 > MaxProposalWindowDays)
            return $"La periode ne peut pas depasser {MaxProposalWindowDays} jours.";

        // Answering after the last day of the window is pointless: the dates are gone.
        if (input.ResponseDeadline.HasValue && DateOnly.FromDateTime(ToUtc(input.ResponseDeadline.Value)) > input.WindowEnd)
            return "L'echeance de reponse ne peut pas etre apres la fin de la periode.";

        if (IsTooLong(input.LinkUrl, MaxProposalLinkLength))
            return $"Le lien est limite a {MaxProposalLinkLength} caracteres.";
        if (IsTooLong(input.Address, MaxLocalisationLength) ||
            IsTooLong(input.MapLink, MaxLocalisationLength) ||
            IsTooLong(input.VirtualUrl, MaxLocalisationLength))
            return $"Les champs de localisation sont limites a {MaxLocalisationLength} caracteres.";
        if (IsTooLong(input.ChannelName, MaxChannelNameLength))
            return $"Le nom du salon est limite a {MaxChannelNameLength} caracteres.";

        var localisationFields = new[] { input.Address, input.MapLink, input.VirtualUrl };
        if (localisationFields.Count(value => !string.IsNullOrWhiteSpace(value)) > 1)
            return "Une proposition ne peut avoir qu'un seul type de localisation.";

        // i18n keys, same as ActivityValidator: the frontend translates them.
        if (!UrlSafety.IsHttpUrl(input.LinkUrl))
            return "proposal.error_link_protocol";
        if (!UrlSafety.IsHttpUrl(input.MapLink) || !UrlSafety.IsTrustedVirtualUrl(input.VirtualUrl))
            return "localisation.error_url_protocol";

        return null;
    }

    /// <summary>
    /// Validates the days a user gives as available. An empty list is valid: it means "I can't make
    /// any of these days" once the user submitted it.
    /// </summary>
    /// <param name="windowStart">First day of the proposal's window (inclusive).</param>
    /// <param name="windowEnd">Last day of the proposal's window (inclusive).</param>
    /// <param name="days">The days the user is available.</param>
    /// <returns>The first error found, or <c>null</c> when the answer is valid.</returns>
    public static string? ValidateAvailabilities(DateOnly windowStart, DateOnly windowEnd, IReadOnlyCollection<ProposalAvailabilityDayDto> days)
    {
        if (days.Count > MaxProposalWindowDays)
            return "Trop de jours dans la reponse.";
        if (days.Select(d => d.Date).Distinct().Count() != days.Count)
            return "Un jour ne peut apparaitre qu'une seule fois.";

        foreach (var day in days)
        {
            if (day.Date < windowStart || day.Date > windowEnd)
                return "Un jour est en dehors de la periode de la proposition.";
            // None means "not available": the day must be left out instead. Unknown bits are refused too.
            if (day.DayParts == DayPart.None || (day.DayParts & ~DayPart.WholeDay) != DayPart.None)
                return "Le moment de la journee est invalide.";
        }

        return null;
    }

    /// <summary>
    /// A Local value is converted; Utc and Unspecified are taken as UTC, which is how the rest
    /// of the app treats incoming dates.
    /// </summary>
    private static DateTime ToUtc(DateTime value)
        => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;

    private static bool IsTooLong(string? value, int maxLength)
        => value is not null && value.Trim().Length > maxLength;
}
