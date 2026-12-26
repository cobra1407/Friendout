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
/// service so that every entry point (web API, MCP) gets the same rules. Every error is an i18n key
/// (<c>proposal.error_*</c>) that the frontend translates; the keys carry no parameters, so the
/// translations state the limits (see <see cref="ValidationLimits"/> and <see cref="ProposalPolicy"/>).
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
            return "proposal.error_window_end_past";
        if (input.WindowStart < today.AddDays(-1))
            return "proposal.error_window_start_past";

        if (input.ResponseDeadline.HasValue && ToUtc(input.ResponseDeadline.Value) < nowUtc - PastDeadlineTolerance)
            return "proposal.error_deadline_past";

        if (input.ResponseDeadline.HasValue && ToUtc(input.ResponseDeadline.Value) > nowUtc.AddDays(ProposalPolicy.MaxResponseDeadlineDays))
            return "proposal.error_deadline_too_far";

        if (input.ResponseDeadline.HasValue && IsAfterTheLatestDay(ToUtc(input.ResponseDeadline.Value), input.WindowStart, nowUtc))
            return "proposal.error_deadline_after_window";

        if (input.Images.Count > MaxProposalImages)
            return "proposal.error_too_many_images";

        return null;
    }

    /// <summary>
    /// Validation applied when a proposal is UPDATED: everything <see cref="Validate"/> checks. The
    /// "not in the past" rules only apply to what the organizer changes, so a proposal whose window
    /// has begun or whose deadline has passed can still be edited.
    /// </summary>
    /// <param name="input">The new values.</param>
    /// <param name="currentStart">The window's first day before the change.</param>
    /// <param name="currentEnd">The window's last day before the change.</param>
    /// <param name="currentDeadline">The response deadline before the change (UTC).</param>
    /// <param name="nowUtc">The current moment (UTC).</param>
    /// <returns>The first error found, or <c>null</c> when the change is valid.</returns>
    public static string? ValidateForUpdate(
        IProposalInput input, DateOnly currentStart, DateOnly currentEnd, DateTime currentDeadline, DateTime nowUtc)
    {
        var error = Validate(input);
        if (error is not null)
            return error;

        var today = DateOnly.FromDateTime(nowUtc);
        if (input.WindowEnd != currentEnd && input.WindowEnd < today)
            return "proposal.error_window_end_past";
        if (input.WindowStart != currentStart && input.WindowStart < today.AddDays(-1))
            return "proposal.error_window_start_past";

        if (input.ResponseDeadline.HasValue)
        {
            var deadline = ToUtc(input.ResponseDeadline.Value);
            // A form sends the deadline back to the minute: that is not a change.
            if ((deadline - currentDeadline).Duration() >= TimeSpan.FromMinutes(1))
            {
                if (deadline < nowUtc - PastDeadlineTolerance)
                    return "proposal.error_deadline_past";
                if (deadline > nowUtc.AddDays(ProposalPolicy.MaxResponseDeadlineDays))
                    return "proposal.error_deadline_too_far";
                if (IsAfterTheLatestDay(deadline, input.WindowStart, nowUtc))
                    return "proposal.error_deadline_after_window";
            }
        }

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
            return "proposal.error_title_invalid";
        // The description is optional: a title and a period are enough to ask "who is in?".

        if (input.WindowStart == default || input.WindowEnd == default)
            return "proposal.error_window_invalid";
        if (input.WindowEnd < input.WindowStart)
            return "proposal.error_window_order";
        if (input.WindowEnd.DayNumber - input.WindowStart.DayNumber + 1 > MaxProposalWindowDays)
            return "proposal.error_window_too_long";

        var windowLength = input.WindowEnd.DayNumber - input.WindowStart.DayNumber + 1;
        if (input.ExcludedDays.Any(day => day < input.WindowStart || day > input.WindowEnd))
            return "proposal.error_excluded_day_outside_window";
        // Nothing left to choose from.
        if (input.ExcludedDays.Distinct().Count() >= windowLength)
            return "proposal.error_all_days_excluded";

        // Answering after the last day of the window is pointless: the dates are gone.
        if (input.ResponseDeadline.HasValue && DateOnly.FromDateTime(ToUtc(input.ResponseDeadline.Value)) > input.WindowEnd)
            return "proposal.error_deadline_after_window";

        if (IsTooLong(input.LinkUrl, MaxProposalLinkLength))
            return "proposal.error_link_too_long";
        if (IsTooLong(input.Address, MaxLocalisationLength) ||
            IsTooLong(input.MapLink, MaxLocalisationLength) ||
            IsTooLong(input.VirtualUrl, MaxLocalisationLength))
            return "proposal.error_localisation_too_long";
        if (IsTooLong(input.ChannelName, MaxChannelNameLength))
            return "proposal.error_channel_name_too_long";

        var localisationFields = new[] { input.Address, input.MapLink, input.VirtualUrl };
        if (localisationFields.Count(value => !string.IsNullOrWhiteSpace(value)) > 1)
            return "proposal.error_localisation_single_type";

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
    /// <param name="excludedDays">Days of the window the organizer ruled out, which nobody can pick.</param>
    /// <returns>The first error found, or <c>null</c> when the answer is valid.</returns>
    public static string? ValidateAvailabilities(
        DateOnly windowStart,
        DateOnly windowEnd,
        IReadOnlyCollection<ProposalAvailabilityDayDto> days,
        IReadOnlyCollection<DateOnly>? excludedDays = null)
    {
        if (days.Count > MaxProposalWindowDays)
            return "proposal.error_too_many_days";
        if (days.Select(d => d.Date).Distinct().Count() != days.Count)
            return "proposal.error_duplicate_day";

        foreach (var day in days)
        {
            if (day.Date < windowStart || day.Date > windowEnd)
                return "proposal.error_day_outside_window";
            if (excludedDays is not null && excludedDays.Contains(day.Date))
                return "proposal.error_day_excluded";
            // None means "not available": the day must be left out instead. Unknown bits are refused too.
            if (day.DayParts == DayPart.None || (day.DayParts & ~DayPart.WholeDay) != DayPart.None)
                return "proposal.error_day_part_invalid";
        }

        return null;
    }

    /// <summary>
    /// A Local value is converted; Utc and Unspecified are taken as UTC, which is how the rest
    /// of the app treats incoming dates.
    /// </summary>
    private static DateTime ToUtc(DateTime value)
        => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;

    private static bool IsAfterTheLatestDay(DateTime deadlineUtc, DateOnly windowStart, DateTime nowUtc)
        => DateOnly.FromDateTime(deadlineUtc) > ProposalPolicy.LatestResponseDeadlineDay(nowUtc, windowStart);

    private static bool IsTooLong(string? value, int maxLength)
        => value is not null && value.Trim().Length > maxLength;
}
