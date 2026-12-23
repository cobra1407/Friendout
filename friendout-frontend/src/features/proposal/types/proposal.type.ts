import type { Image } from "@/features/activity/types/image.type";
import type { Localisation } from "@/features/localisation/types/localisation.type";

/**
 * Parts of a day, as flags: a day is a sum of parts. WholeDay (7) is the default answer; a smaller
 * sum means the user restricted their answer. The API writes them as text ("WholeDay",
 * "Morning, Evening") and accepts numbers, so the api module converts them: in the app they are
 * always numbers.
 */
export const DayPart = {
    Morning: 1,
    Afternoon: 2,
    Evening: 4,
    WholeDay: 7,
} as const;

/** A sum of {@link DayPart} values (1 to 7). */
export type DayPartFlags = number;

/** The backend writes enums as text (JsonStringEnumConverter). */
export const ProposalStatus = {
    Open: "Open",
    Converted: "Converted",
    Canceled: "Canceled",
    Expired: "Expired",
} as const;

export type ProposalStatus = typeof ProposalStatus[keyof typeof ProposalStatus];

/** One day on which a user is available. `date` is formatted yyyy-MM-dd, with no time zone. */
export interface ProposalAvailabilityDay {
    date: string;
    dayParts: DayPartFlags;
}

export interface ProposalParticipant {
    username: string;
    avatarUrl?: string | null;
    hasSubmittedAvailability: boolean;
}

export interface Proposal {
    id: string;
    title: string;
    description: string;
    /** First day (yyyy-MM-dd) people can choose from. */
    windowStart: string;
    /** Last day (yyyy-MM-dd) people can choose from. */
    windowEnd: string;
    /** Days (yyyy-MM-dd) of the window that the organizer ruled out: nobody can pick them. */
    excludedDays: string[];
    /** After this moment (UTC) only the organizer can still answer. */
    responseDeadline: string;
    status: ProposalStatus;
    linkUrl?: string | null;
    localisation?: Localisation | null;
    images: Image[];
    createdBy: string;
    isOrganizer: boolean;
    convertedActivityId?: string | null;
    interestedCount: number;
    /** Interested people who gave their availabilities. */
    answeredCount: number;
    participants: ProposalParticipant[];
    /** The current user's answer: true, false, or null/undefined when they did not answer. */
    myInterest?: boolean | null;
    myAvailabilitySubmittedAt?: string | null;
    myAvailabilities: ProposalAvailabilityDay[];
    createdAt: string;
    updatedAt: string;
}

/** One of the best dates computed for the organizer. */
export interface ProposalDateSuggestion {
    date: string;
    /** The slot that suits the most people (WholeDay when no one is restricted). */
    dayParts: DayPartFlags;
    availableCount: number;
    interestedCount: number;
    availableUsernames: string[];
    unavailableUsernames: string[];
    pendingUsernames: string[];
}
