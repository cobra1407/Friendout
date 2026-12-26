import { addDays, endOfDay, format, max, min, parse, subDays } from "date-fns";
import { getLocale, getTranslation } from "@/i18n";
import { DayPart, type DayPartFlags } from "@/features/proposal/types/proposal.type";
import { PROPOSAL_LIMITS } from "@/features/proposal/utils/proposalLimits";

const DATE_ONLY_FORMAT = "yyyy-MM-dd";

/** Formats a local calendar day as yyyy-MM-dd (what the API expects for a date without time). */
export const toDateOnly = (date: Date): string => format(date, DATE_ONLY_FORMAT);

/** Reads a yyyy-MM-dd string as that day at local midnight (never shifted by the time zone). */
export const fromDateOnly = (value: string): Date => parse(value, DATE_ONLY_FORMAT, new Date());

/**
 * The last moment a response deadline can be set to, in local time: the end of the day before the
 * first day, or of today when that day is already over.
 */
export const latestResponseDeadline = (now: Date, firstDay: Date): Date =>
    max([endOfDay(subDays(firstDay, 1)), endOfDay(now)]);

/**
 * The deadline of a new proposal when the organizer picks none, in local time. Same rule as the
 * API (ProposalPolicy.DefaultResponseDeadline): the end of the day before the first day (tonight
 * when the first day is today), at most 14 days from now, and never after the last day.
 */
export const defaultResponseDeadline = (now: Date, firstDay: Date, lastDay: Date): Date => {
    return min([addDays(now, PROPOSAL_LIMITS.defaultDeadlineDays), latestResponseDeadline(now, firstDay), endOfDay(lastDay)]);
};

/** A yyyy-MM-dd day in the current language, short ('12 janv. 2027'). */
export const formatDay = (value: string): string =>
    fromDateOnly(value).toLocaleDateString(getLocale(), { day: "numeric", month: "short", year: "numeric" });

/** A yyyy-MM-dd day with its weekday ('sam. 12 janv.'). */
export const formatDayWithWeekday = (value: string): string =>
    fromDateOnly(value).toLocaleDateString(getLocale(), { weekday: "short", day: "numeric", month: "short" });

/** A set of day parts as text ('Toute la journée', 'Matin, Soir'...). */
export const dayPartsLabel = (flags: DayPartFlags): string => {
    if (flags === DayPart.WholeDay) return getTranslation("proposal.part_whole_day");
    return partsOf(flags)
        .map((part) => getTranslation(`proposal.part_${part.toLowerCase()}`))
        .join(", ");
};

/** A moment (ISO string) as a short local date and time. */
export const formatDeadline = (value: string): string =>
    new Date(value).toLocaleString(getLocale(), { day: "numeric", month: "short", hour: "2-digit", minute: "2-digit" });

/** Every day from start to end, both included, as yyyy-MM-dd strings. */
export const eachDay = (start: string, end: string): string[] => {
    const days: string[] = [];
    const last = fromDateOnly(end);
    for (let day = fromDateOnly(start); day <= last; day = addDays(day, 1)) {
        days.push(toDateOnly(day));
    }
    return days;
};

/**
 * Converts what the API sends for a day part into flags. The API writes the enum as text:
 * "WholeDay", "Evening", or several names joined by commas ("Morning, Afternoon"). Numbers are
 * accepted too. Anything unknown gives 0 (no part), never a guess.
 */
export const parseDayParts = (value: string | number): DayPartFlags => {
    if (typeof value === "number") return value;

    return value
        .split(",")
        .map((name) => name.trim())
        .reduce((flags, name) => flags | (DayPart[name as keyof typeof DayPart] ?? 0), 0);
};

/** True when a user restricted their answer to some parts of the day. */
export const isRestricted = (parts: DayPartFlags): boolean => parts !== DayPart.WholeDay;

/** The parts of a day contained in the flags, in the order of the day. */
export const partsOf = (flags: DayPartFlags): Array<"Morning" | "Afternoon" | "Evening"> => {
    const parts: Array<"Morning" | "Afternoon" | "Evening"> = [];
    if (flags & DayPart.Morning) parts.push("Morning");
    if (flags & DayPart.Afternoon) parts.push("Afternoon");
    if (flags & DayPart.Evening) parts.push("Evening");
    return parts;
};
