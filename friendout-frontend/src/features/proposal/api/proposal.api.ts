import type { toSubActivityFields } from "@/features/activity/api/activity.api";
import api from "@/lib/api/api";
import { LocalisationType, type Localisation } from "@/features/localisation/types/localisation.type";
import { pickLocalisation } from "@/features/localisation/utils/localisation.utils";
import type {
    Proposal,
    ProposalAvailabilityDay,
    ProposalDateSuggestion,
} from "@/features/proposal/types/proposal.type";
import { parseDayParts } from "@/features/proposal/utils/proposalDates";

/** What the create form gives to the API. Dates are yyyy-MM-dd, the deadline a real moment. */
export interface CreateProposalPayload {
    title: string;
    description: string;
    windowStart: string;
    windowEnd: string;
    /** Days of the window to rule out, yyyy-MM-dd. */
    excludedDays?: string[];
    /** Optional: the API defaults to two weeks from now (never after the end of the window). */
    responseDeadline?: Date;
    linkUrl?: string;
    localisation?: Localisation | null;
    /** In display order, 5 at most. */
    images: File[];
}

/** The edit form: every value replaces the current one, `images` are the pictures to add. */
export interface UpdateProposalPayload extends CreateProposalPayload {
    removedImageIds: string[];
}

/** The chosen date and time, plus what the proposal is missing to become an activity. */
export interface ConvertProposalPayload {
    date: string;
    startAt: Date;
    description?: string;
    address?: string;
    mapLink?: string;
    virtualUrl?: string;
    channelName?: string;
    estimatedPrice?: number;
    maxParticipants?: number;
    requiredEquipmentNames?: string[];
    subActivities?: ReturnType<typeof toSubActivityFields>[];
}

// The API writes the day parts as text ("WholeDay", "Morning, Evening"): converted to flags here.
type ApiAvailabilityDay = Omit<ProposalAvailabilityDay, "dayParts"> & { dayParts: string | number };

type ApiProposal = Omit<Proposal, "localisation" | "myAvailabilities"> & {
    location?: Localisation | null;
    localisation?: Localisation | null;
    myAvailabilities?: ApiAvailabilityDay[];
};

type ApiDateSuggestion = Omit<ProposalDateSuggestion, "dayParts"> & { dayParts: string | number };

const mapProposalFromApi = (proposal: ApiProposal): Proposal => ({
    ...proposal,
    localisation: pickLocalisation(proposal) ?? null,
    images: proposal.images ?? [],
    excludedDays: proposal.excludedDays ?? [],
    participants: proposal.participants ?? [],
    myAvailabilities: (proposal.myAvailabilities ?? []).map((day) => ({
        date: day.date,
        dayParts: parseDayParts(day.dayParts),
    })),
});

export interface LocalisationFields {
    address?: string;
    mapLink?: string;
    virtualUrl?: string;
    channelName?: string;
}

/** The fields the API expects for a place: only those of its type, and only when filled. */
export const toLocalisationFields = (localisation?: Localisation | null): LocalisationFields => {
    const fields: LocalisationFields = {};
    if (!localisation) return fields;

    if (localisation.type === LocalisationType.Address) {
        if (localisation.address?.trim()) fields.address = localisation.address.trim();
    } else if (localisation.type === LocalisationType.MapLink) {
        if (localisation.mapLink?.trim()) fields.mapLink = localisation.mapLink.trim();
    } else if (localisation.type === LocalisationType.Virtual) {
        const virtualUrl = localisation.virtualUrl?.trim() || localisation.serverInfo?.trim();
        if (virtualUrl) fields.virtualUrl = virtualUrl;
        if (localisation.channelName?.trim()) fields.channelName = localisation.channelName.trim();
    }
    return fields;
};

const appendLocalisationFields = (formData: FormData, localisation?: Localisation | null) => {
    const { address, mapLink, virtualUrl, channelName } = toLocalisationFields(localisation);
    if (address) formData.append("Address", address);
    if (mapLink) formData.append("MapLink", mapLink);
    if (virtualUrl) formData.append("VirtualUrl", virtualUrl);
    if (channelName) formData.append("ChannelName", channelName);
};

const buildProposalFormData = (payload: CreateProposalPayload): FormData => {
    const formData = new FormData();

    formData.append("Title", payload.title.trim());
    formData.append("Description", payload.description.trim());
    formData.append("WindowStart", payload.windowStart);
    formData.append("WindowEnd", payload.windowEnd);
    // The same field name repeated: the API reads it as a list.
    payload.excludedDays?.forEach((day) => formData.append("ExcludedDays", day));

    if (payload.responseDeadline) formData.append("ResponseDeadline", payload.responseDeadline.toISOString());
    if (payload.linkUrl?.trim()) formData.append("LinkUrl", payload.linkUrl.trim());

    appendLocalisationFields(formData, payload.localisation);

    // The same field name repeated: the API keeps the order of the files.
    payload.images.forEach((image) => formData.append("Images", image));

    return formData;
};

export async function getProposals(): Promise<Proposal[]> {
    const response = await api.get<ApiProposal[]>("/proposals");
    return response.data.map(mapProposalFromApi);
}

export async function getProposalById(id: string): Promise<Proposal> {
    const response = await api.get<ApiProposal>(`/proposals/${id}`);
    return mapProposalFromApi(response.data);
}

export async function createProposal(payload: CreateProposalPayload): Promise<Proposal> {
    const response = await api.post<ApiProposal>("/proposals", buildProposalFormData(payload));
    return mapProposalFromApi(response.data);
}

/** Organizer only. Without a response deadline the current one is kept. */
export async function updateProposal(id: string, payload: UpdateProposalPayload): Promise<Proposal> {
    const formData = buildProposalFormData(payload);
    payload.removedImageIds.forEach((imageId) => formData.append("RemovedImageIds", imageId));

    const response = await api.put<ApiProposal>(`/proposals/${id}`, formData);
    return mapProposalFromApi(response.data);
}

export async function deleteProposal(id: string): Promise<void> {
    await api.delete(`/proposals/${id}`);
}

export async function setProposalInterest(id: string, isInterested: boolean): Promise<Proposal> {
    const response = await api.put<ApiProposal>(`/proposals/${id}/interest`, { isInterested });
    return mapProposalFromApi(response.data);
}

/** Replaces the user's availabilities. An empty list is a valid answer ("none of these days"). */
export async function submitProposalAvailabilities(
    id: string,
    days: ProposalAvailabilityDay[],
): Promise<Proposal> {
    const response = await api.put<ApiProposal>(`/proposals/${id}/availabilities`, { days });
    return mapProposalFromApi(response.data);
}

/** Organizer only: creates the activity on the chosen day and closes the proposal. */
export async function convertProposal(id: string, payload: ConvertProposalPayload): Promise<{ id: string }> {
    const response = await api.post<{ id: string }>(`/proposals/${id}/convert`, {
        ...payload,
        startAt: payload.startAt.toISOString(),
    });
    return response.data;
}

/** Organizer only: the best dates (3 at most) from the answers given so far. */
export async function getProposalBestDates(id: string): Promise<ProposalDateSuggestion[]> {
    const response = await api.get<ApiDateSuggestion[]>(`/proposals/${id}/best-dates`);
    return response.data.map((suggestion) => ({
        ...suggestion,
        dayParts: parseDayParts(suggestion.dayParts),
    }));
}
