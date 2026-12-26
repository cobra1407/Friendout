import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
    convertProposal,
    createProposal,
    deleteProposal,
    getProposalBestDates,
    getProposalById,
    getProposals,
    setProposalInterest,
    submitProposalAvailabilities,
    updateProposal,
    type ConvertProposalPayload,
    type CreateProposalPayload,
    type UpdateProposalPayload,
} from "@/features/proposal/api/proposal.api";
import type { Proposal, ProposalAvailabilityDay } from "@/features/proposal/types/proposal.type";

const PROPOSALS_KEY = ["proposals"] as const;
const proposalKey = (id: string) => ["proposals", id] as const;
const bestDatesKey = (id: string) => ["proposals", id, "best-dates"] as const;

/** The open proposals, most recent first. */
export function useProposals() {
    return useQuery({ queryKey: PROPOSALS_KEY, queryFn: getProposals });
}

/** One proposal, with its answers as seen by the current user. */
export function useProposal(id: string | undefined) {
    return useQuery({
        queryKey: proposalKey(id ?? ""),
        queryFn: () => getProposalById(id!),
        enabled: !!id,
    });
}

/**
 * The best dates, for the organizer only (the API refuses anyone else). Pass `enabled: false`
 * for the others so no request is made.
 */
export function useProposalBestDates(id: string | undefined, enabled: boolean) {
    return useQuery({
        queryKey: bestDatesKey(id ?? ""),
        queryFn: () => getProposalBestDates(id!),
        enabled: !!id && enabled,
    });
}

export function useCreateProposal() {
    const qc = useQueryClient();

    return useMutation({
        mutationFn: (payload: CreateProposalPayload) => createProposal(payload),
        onSuccess: (proposal) => {
            qc.setQueryData(proposalKey(proposal.id), proposal);
            qc.invalidateQueries({ queryKey: PROPOSALS_KEY, exact: true });
        },
    });
}

export function useDeleteProposal() {
    const qc = useQueryClient();

    return useMutation({
        mutationFn: (id: string) => deleteProposal(id),
        onSuccess: (_, id) => {
            qc.removeQueries({ queryKey: proposalKey(id) });
            qc.invalidateQueries({ queryKey: PROPOSALS_KEY, exact: true });
        },
    });
}

/** Turns the proposal into an activity: it leaves the ideas and joins the activities. */
export function useConvertProposal(id: string) {
    const qc = useQueryClient();

    return useMutation({
        mutationFn: (payload: ConvertProposalPayload) => convertProposal(id, payload),
        onSuccess: () => {
            qc.invalidateQueries({ queryKey: PROPOSALS_KEY, exact: true });
            qc.invalidateQueries({ queryKey: proposalKey(id), exact: true });
            qc.invalidateQueries({ queryKey: ["activities"] });
        },
    });
}

/**
 * Answering changes the proposal (counts, participants, my answer) and what the organizer sees
 * as best dates, so both are refreshed from the server's answer.
 */
function useAnswerMutation<TVariables>(
    id: string,
    mutationFn: (variables: TVariables) => Promise<Proposal>,
) {
    const qc = useQueryClient();

    return useMutation({
        mutationFn,
        onSuccess: (proposal) => {
            qc.setQueryData(proposalKey(id), proposal);
            qc.invalidateQueries({ queryKey: PROPOSALS_KEY, exact: true });
            qc.invalidateQueries({ queryKey: bestDatesKey(id) });
        },
    });
}

/** A change can drop availabilities, so the best dates are refreshed too. */
export function useUpdateProposal(id: string) {
    return useAnswerMutation(id, (payload: UpdateProposalPayload) => updateProposal(id, payload));
}

export function useSetProposalInterest(id: string) {
    return useAnswerMutation(id, (isInterested: boolean) => setProposalInterest(id, isInterested));
}

export function useSubmitProposalAvailabilities(id: string) {
    return useAnswerMutation(id, (days: ProposalAvailabilityDay[]) => submitProposalAvailabilities(id, days));
}
