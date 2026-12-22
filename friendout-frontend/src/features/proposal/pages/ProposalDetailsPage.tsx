import { useState } from "react";
import { useNavigate, useParams } from "react-router";
import { ArrowLeft, CalendarRange, Check, Clock, ExternalLink, MapPin, Trash2, UserRound } from "lucide-react";
import { toast } from "sonner";

import { Avatar, AvatarFallback, AvatarImage } from "@/components/ui/avatar";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Modal, ModalDescription, ModalHeader, ModalTitle } from "@/components/ui/modal";
import { ActivityLayout } from "@/features/activity/layout/activityLayout";
import { AvailabilityPicker } from "@/features/proposal/components/AvailabilityPicker";
import { BestDatesPanel } from "@/features/proposal/components/BestDatesPanel";
import {
    useDeleteProposal,
    useProposal,
    useSetProposalInterest,
    useSubmitProposalAvailabilities,
} from "@/features/proposal/hooks/useProposals";
import { ProposalStatus, type Proposal, type ProposalAvailabilityDay } from "@/features/proposal/types/proposal.type";
import { getProposalErrorMessage } from "@/features/proposal/utils/proposalErrors";
import { formatDay, formatDeadline } from "@/features/proposal/utils/proposalDates";
import { getTranslation } from "@/i18n";
import { getLocalisationDisplayText } from "@/lib/maps";
import { resolveMediaUrl } from "@/lib/media";
import { openExternalUrl, toSafeHttpUrl } from "@/lib/safeUrl";

const BackHeader = ({ onBack }: { onBack: () => void }) => (
    <header className="bg-background shadow-sm border-b">
        <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8">
            <div className="flex items-center h-16">
                <Button type="button" variant="ghost" onClick={onBack} className="flex items-center gap-2">
                    <ArrowLeft className="w-4 h-4" />
                    {getTranslation("common.back")}
                </Button>
            </div>
        </div>
    </header>
);

export const ProposalDetailsPage = () => {
    const { id } = useParams<{ id: string }>();
    const navigate = useNavigate();
    const goBack = () => navigate("/proposals");

    const { data: proposal, isLoading, isError } = useProposal(id);

    if (isLoading) {
        return (
            <ActivityLayout header={<BackHeader onBack={goBack} />}>
                <div className="h-64 rounded-lg bg-muted animate-pulse" />
            </ActivityLayout>
        );
    }

    if (isError || !proposal) {
        return (
            <ActivityLayout header={<BackHeader onBack={goBack} />}>
                <p className="py-12 text-center text-muted-foreground">{getTranslation("proposal.error_not_found")}</p>
            </ActivityLayout>
        );
    }

    return (
        <ActivityLayout header={<BackHeader onBack={goBack} />}>
            <ProposalContent proposal={proposal} onDeleted={goBack} />
        </ActivityLayout>
    );
};

function ProposalContent({ proposal, onDeleted }: { proposal: Proposal; onDeleted: () => void }) {
    const navigate = useNavigate();
    const [confirmDelete, setConfirmDelete] = useState(false);

    const setInterest = useSetProposalInterest(proposal.id);
    const submitAvailabilities = useSubmitProposalAvailabilities(proposal.id);
    const deleteProposal = useDeleteProposal();

    const isOpen = proposal.status === ProposalStatus.Open;
    const deadlinePassed = new Date(proposal.responseDeadline) < new Date();
    // After the deadline only the organizer can still answer.
    const canAnswer = isOpen && (proposal.isOrganizer || !deadlinePassed);
    const isInterested = proposal.isOrganizer || proposal.myInterest === true;

    const localisation = proposal.localisation;
    const localisationText = getLocalisationDisplayText(localisation);
    const localisationUrl = toSafeHttpUrl(localisation?.virtualUrl) ?? toSafeHttpUrl(localisation?.mapLink);
    const safeLink = toSafeHttpUrl(proposal.linkUrl);

    const handleInterest = (value: boolean) =>
        setInterest.mutate(value, { onError: (error) => toast.error(getProposalErrorMessage(error)) });

    const handleSubmitAvailabilities = (days: ProposalAvailabilityDay[]) =>
        submitAvailabilities.mutate(days, {
            onSuccess: () => toast.success(getTranslation("proposal.availability_saved")),
            onError: (error) => toast.error(getProposalErrorMessage(error)),
        });

    const handleDelete = () =>
        deleteProposal.mutate(proposal.id, {
            onSuccess: onDeleted,
            onError: (error) => {
                setConfirmDelete(false);
                toast.error(getProposalErrorMessage(error));
            },
        });

    return (
        <div className="max-w-4xl mx-auto w-full space-y-6">
            <Card>
                <CardHeader>
                    <div className="flex flex-wrap gap-2">
                        {proposal.isOrganizer && <Badge variant="outline">{getTranslation("proposal.badge_organizer")}</Badge>}
                        {proposal.status === ProposalStatus.Converted && <Badge variant="secondary">{getTranslation("proposal.status_converted")}</Badge>}
                        {proposal.status === ProposalStatus.Canceled && <Badge variant="secondary">{getTranslation("proposal.status_canceled")}</Badge>}
                        {proposal.status === ProposalStatus.Expired && <Badge variant="secondary">{getTranslation("proposal.status_expired")}</Badge>}
                    </div>
                    <CardTitle className="text-2xl">{proposal.title}</CardTitle>
                    <CardDescription className="flex items-center gap-1">
                        <UserRound className="h-3 w-3" />
                        {getTranslation("proposal.created_by")} <span className="font-medium">{proposal.createdBy}</span>
                    </CardDescription>
                </CardHeader>

                <CardContent className="space-y-4">
                    {proposal.images.length > 0 && (
                        <div className="grid grid-cols-2 sm:grid-cols-3 gap-2">
                            {proposal.images.map((image, index) => (
                                <img
                                    key={image.id}
                                    src={resolveMediaUrl(image.url)}
                                    alt={image.altText ?? proposal.title}
                                    className={`w-full object-cover rounded-lg ${index === 0 ? "col-span-2 row-span-2 h-60 sm:h-72" : "h-28 sm:h-35"}`}
                                    loading="lazy"
                                />
                            ))}
                        </div>
                    )}

                    <p className="whitespace-pre-wrap text-sm">{proposal.description}</p>

                    <div className="space-y-2 text-sm">
                        <div className="flex items-center gap-2">
                            <CalendarRange className="h-4 w-4 text-blue-600 shrink-0" />
                            <span>
                                {getTranslation("proposal.window", {
                                    start: formatDay(proposal.windowStart),
                                    end: formatDay(proposal.windowEnd),
                                })}
                            </span>
                        </div>

                        {isOpen && (
                            <div className="flex items-center gap-2">
                                <Clock className="h-4 w-4 text-green-600 shrink-0" />
                                <span>
                                    {deadlinePassed
                                        ? getTranslation("proposal.deadline_passed")
                                        : getTranslation("proposal.deadline", { date: formatDeadline(proposal.responseDeadline) })}
                                </span>
                            </div>
                        )}

                        {localisation && localisationText && (
                            <div className="flex items-center gap-2">
                                <MapPin className="h-4 w-4 text-red-700 shrink-0" />
                                <span className="truncate">{localisationText}</span>
                                {localisationUrl && (
                                    <Button
                                        type="button"
                                        variant="ghost"
                                        size="sm"
                                        className="h-6 w-6 p-0"
                                        onClick={() => openExternalUrl(localisationUrl)}
                                    >
                                        <ExternalLink className="h-3 w-3" />
                                    </Button>
                                )}
                            </div>
                        )}

                        {safeLink && (
                            <div className="flex items-center gap-2">
                                <ExternalLink className="h-4 w-4 text-purple-600 shrink-0" />
                                <a
                                    href={safeLink}
                                    target="_blank"
                                    rel="noopener noreferrer"
                                    className="truncate text-blue-700 dark:text-blue-400 hover:underline"
                                >
                                    {safeLink}
                                </a>
                            </div>
                        )}
                    </div>

                    {proposal.status === ProposalStatus.Converted && proposal.convertedActivityId && (
                        <Button type="button" onClick={() => navigate(`/activities/${proposal.convertedActivityId}`)}>
                            {getTranslation("proposal.see_activity")}
                        </Button>
                    )}

                    {proposal.isOrganizer && isOpen && (
                        <Button
                            type="button"
                            variant="outline"
                            className="text-destructive"
                            onClick={() => setConfirmDelete(true)}
                        >
                            <Trash2 className="mr-2 h-4 w-4" />
                            {getTranslation("proposal.delete")}
                        </Button>
                    )}
                </CardContent>
            </Card>

            {/* The organizer sees the answer first: the best dates. */}
            <BestDatesPanel proposalId={proposal.id} enabled={proposal.isOrganizer && isOpen} />

            {isOpen && !proposal.isOrganizer && (
                <Card>
                    <CardHeader>
                        <CardTitle>{getTranslation("proposal.interest_title")}</CardTitle>
                        {!canAnswer && <CardDescription>{getTranslation("proposal.deadline_passed")}</CardDescription>}
                    </CardHeader>
                    {canAnswer && (
                        <CardContent className="flex flex-wrap gap-2">
                            <Button
                                type="button"
                                variant={proposal.myInterest === true ? "default" : "outline"}
                                disabled={setInterest.isPending}
                                onClick={() => handleInterest(true)}
                            >
                                {getTranslation("proposal.interest_yes")}
                            </Button>
                            <Button
                                type="button"
                                variant={proposal.myInterest === false ? "default" : "outline"}
                                disabled={setInterest.isPending}
                                onClick={() => handleInterest(false)}
                            >
                                {getTranslation("proposal.interest_no")}
                            </Button>
                        </CardContent>
                    )}
                </Card>
            )}

            {canAnswer && isInterested && (
                <Card>
                    <CardHeader>
                        <CardTitle>{getTranslation("proposal.availability_title")}</CardTitle>
                        <CardDescription>{getTranslation("proposal.availability_description")}</CardDescription>
                    </CardHeader>
                    <CardContent>
                        {/* Remounted after each save so the picker starts again from the saved answer. */}
                        <AvailabilityPicker
                            key={proposal.myAvailabilitySubmittedAt ?? "none"}
                            proposal={proposal}
                            isSaving={submitAvailabilities.isPending}
                            onSubmit={handleSubmitAvailabilities}
                        />
                    </CardContent>
                </Card>
            )}

            <Card>
                <CardHeader>
                    <CardTitle>
                        {getTranslation("proposal.participants_title", { count: proposal.interestedCount })}
                    </CardTitle>
                </CardHeader>
                <CardContent>
                    {proposal.participants.length === 0 ? (
                        <p className="text-sm text-muted-foreground">{getTranslation("proposal.participants_empty")}</p>
                    ) : (
                        <ul className="space-y-2">
                            {proposal.participants.map((participant) => (
                                <li key={participant.username} className="flex items-center gap-2 text-sm">
                                    <Avatar size="sm">
                                        <AvatarImage src={resolveMediaUrl(participant.avatarUrl ?? undefined)} alt="" />
                                        <AvatarFallback>{participant.username.charAt(0).toUpperCase()}</AvatarFallback>
                                    </Avatar>
                                    <span>{participant.username}</span>
                                    {participant.hasSubmittedAvailability && (
                                        <span className="ml-auto flex items-center gap-1 text-xs text-green-700 dark:text-green-400">
                                            <Check className="h-3 w-3" />
                                            {getTranslation("proposal.participant_answered")}
                                        </span>
                                    )}
                                </li>
                            ))}
                        </ul>
                    )}
                </CardContent>
            </Card>

            <Modal open={confirmDelete} onClose={() => setConfirmDelete(false)} className="max-w-sm">
                <ModalHeader>
                    <ModalTitle>{getTranslation("proposal.delete_title")}</ModalTitle>
                    <ModalDescription>{getTranslation("proposal.delete_description")}</ModalDescription>
                </ModalHeader>
                <div className="flex justify-end gap-2 mt-4">
                    <Button variant="outline" onClick={() => setConfirmDelete(false)} disabled={deleteProposal.isPending}>
                        {getTranslation("proposal.form_cancel")}
                    </Button>
                    <Button variant="destructive" onClick={handleDelete} disabled={deleteProposal.isPending}>
                        {getTranslation("proposal.delete")}
                    </Button>
                </div>
            </Modal>
        </div>
    );
}
