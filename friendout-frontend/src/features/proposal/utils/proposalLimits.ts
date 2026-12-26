/** Same limits as the API (ValidationLimits / ProposalPolicy), checked early to spare a round trip. */
export const PROPOSAL_LIMITS = {
    maxWindowDays: 366,
    maxDeadlineDays: 30,
    defaultDeadlineDays: 14,
    maxImages: 5,
} as const;
