import { useState } from "react";
import { useNavigate, useParams } from "react-router";
import { differenceInCalendarDays } from "date-fns";
import { ArrowLeft, CalendarRange, Check, CircleCheck, Clock, ExternalLink, Hourglass, Lightbulb, MapPin, Pencil, Share2, Sparkles, Trash2, Users } from "lucide-react";
import { toast } from "sonner";

import { Avatar, AvatarFallback, AvatarGroup, AvatarGroupCount, AvatarImage } from "@/components/ui/avatar";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Modal, ModalDescription, ModalHeader, ModalTitle } from "@/components/ui/modal";
import { PageBreadcrumb } from "@/components/PageBreadcrumb";
import { ActivityLayout } from "@/features/activity/layout/activityLayout";
import { AvailabilityPicker } from "@/features/proposal/components/AvailabilityPicker";
import { BestDatesPanel } from "@/features/proposal/components/BestDatesPanel";
import { ProposalImageCarousel } from "@/features/proposal/components/ProposalImageCarousel";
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
import { shareLink } from "@/lib/share";

interface BackHeaderProps {
    onBack: () => void;
    /** Given once the proposal is loaded. */
    onShare?: () => void;
    /** Only given to the organizer of an open proposal. */
    onEdit?: () => void;
    /** Only given to the organizer of an open proposal. */
    onDelete?: () => void;
}

const BackHeader = ({ onBack, onShare, onEdit, onDelete }: BackHeaderProps) => (
    <header className="bg-background shadow-sm border-b">
        <div className="mx-auto max-w-6xl px-4 sm:px-6 lg:px-8">
            <div className="flex h-16 items-center justify-between gap-3">
                <Button type="button" variant="ghost" onClick={onBack} className="flex shrink-0 cursor-pointer items-center gap-2">
                    <ArrowLeft className="h-4 w-4" />
                    {getTranslation("common.back")}
                </Button>

                <div className="flex shrink-0 items-center gap-2">
                    {onShare && (
                        <Button type="button" variant="outline" className="flex cursor-pointer items-center gap-2" onClick={onShare}>
                            <Share2 className="h-4 w-4" />
                            <span className="hidden sm:inline">{getTranslation("common.share")}</span>
                        </Button>
                    )}
                    {onEdit && (
                        <Button type="button" variant="outline" className="flex cursor-pointer items-center gap-2" onClick={onEdit}>
                            <Pencil className="h-4 w-4" />
                            <span className="hidden sm:inline">{getTranslation("proposal.edit")}</span>
                        </Button>
                    )}
                    {onDelete && (
                        <Button
                            type="button"
                            variant="outline"
                            className="cursor-pointer gap-2 text-destructive"
                            onClick={onDelete}
                        >
                            <Trash2 className="h-4 w-4" />
                            <span className="hidden sm:inline">{getTranslation("proposal.delete")}</span>
                        </Button>
                    )}
                </div>
            </div>
        </div>
    </header>
);

export const ProposalDetailsPage = () => {
    const { id } = useParams<{ id: string }>();
    const navigate = useNavigate();
    const goBack = () => navigate("/activities");

    const { data: proposal, isLoading, isError } = useProposal(id);
    const deleteProposal = useDeleteProposal();
    const [confirmDelete, setConfirmDelete] = useState(false);

    const handleDelete = () => {
        if (!proposal) return;
        deleteProposal.mutate(proposal.id, {
            onSuccess: goBack,
            onError: (error) => {
                setConfirmDelete(false);
                toast.error(getProposalErrorMessage(error));
            },
        });
    };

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

    const canManage = proposal.isOrganizer && proposal.status === ProposalStatus.Open;

    // A proposal has no public page: the link leads to this one, which needs an account.
    const handleShare = () => shareLink(proposal.title, window.location.href);

    return (
        <ActivityLayout
            header={
                <BackHeader
                    onBack={goBack}
                    onShare={handleShare}
                    onEdit={canManage ? () => navigate(`/proposals/${proposal.id}/edit`) : undefined}
                    onDelete={canManage ? () => setConfirmDelete(true) : undefined}
                />
            }
        >
            <PageBreadcrumb
                className="mx-auto mb-4 flex w-full max-w-6xl justify-center"
                items={[
                    { label: getTranslation("proposal.breadcrumb_home"), to: "/activities" },
                    { label: getTranslation("proposal.breadcrumb_root"), to: "/activities?scope=proposals" },
                    { label: proposal.title, to: `/activities/proposals/${proposal.id}` },
                ]}
            />
            <ProposalContent proposal={proposal} />

            <Modal open={confirmDelete} onClose={() => setConfirmDelete(false)} className="max-w-sm">
                <ModalHeader>
                    <ModalTitle>{getTranslation("proposal.delete_title")}</ModalTitle>
                    <ModalDescription>{getTranslation("proposal.delete_description")}</ModalDescription>
                </ModalHeader>
                <div className="mt-4 flex justify-end gap-2">
                    <Button variant="outline" onClick={() => setConfirmDelete(false)} disabled={deleteProposal.isPending}>
                        {getTranslation("proposal.form_cancel")}
                    </Button>
                    <Button variant="destructive" onClick={handleDelete} disabled={deleteProposal.isPending}>
                        {getTranslation("proposal.delete")}
                    </Button>
                </div>
            </Modal>
        </ActivityLayout>
    );
};

function ProposalContent({ proposal }: { proposal: Proposal }) {
    const navigate = useNavigate();

    const setInterest = useSetProposalInterest(proposal.id);
    const submitAvailabilities = useSubmitProposalAvailabilities(proposal.id);
    // Once answered, the calendar is tucked away behind an "Edit" button instead of taking the page.
    const [editingAvailability, setEditingAvailability] = useState(false);
    const [descriptionOpen, setDescriptionOpen] = useState(false);

    const isOpen = proposal.status === ProposalStatus.Open;
    const deadlinePassed = new Date(proposal.responseDeadline) < new Date();
    // After the deadline only the organizer can still answer.
    const canAnswer = isOpen && (proposal.isOrganizer || !deadlinePassed);
    const isInterested = proposal.isOrganizer || proposal.myInterest === true;

    const localisation = proposal.localisation;
    const localisationText = getLocalisationDisplayText(localisation);
    const localisationUrl = toSafeHttpUrl(localisation?.virtualUrl) ?? toSafeHttpUrl(localisation?.mapLink);
    const safeLink = toSafeHttpUrl(proposal.linkUrl);

    // The organizer is among the participants (always interested): that is where their avatar is.
    const organizer = proposal.participants.find((p) => p.username === proposal.createdBy);

    const daysLeft = differenceInCalendarDays(new Date(proposal.responseDeadline), new Date());
    const shownParticipants = proposal.participants.slice(0, 4);
    const hiddenParticipants = Math.max(0, proposal.interestedCount - shownParticipants.length);

    const handleInterest = (value: boolean) =>
        setInterest.mutate(value, {
            // Saying yes leads straight to the next question: "when are you free?".
            onSuccess: () => {
                if (value && !proposal.myAvailabilitySubmittedAt) setEditingAvailability(true);
            },
            onError: (error) => toast.error(getProposalErrorMessage(error)),
        });

    const handleSubmitAvailabilities = (days: ProposalAvailabilityDay[]) =>
        submitAvailabilities.mutate(days, {
            onSuccess: () => {
                toast.success(getTranslation("proposal.availability_saved"));
                setEditingAvailability(false);
            },
            onError: (error) => toast.error(getProposalErrorMessage(error)),
        });

    const hasAnswered = !!proposal.myAvailabilitySubmittedAt;
    const longDescription = proposal.description.trim().length > 180;

    // Shown while an answer is still expected.
    const answerPrompt = canAnswer && isInterested && !hasAnswered && (
        <Card className="py-0">
            <CardContent className="space-y-3 p-4">
                <div className="space-y-1">
                    <p className="flex items-center gap-2 font-semibold">
                        <CalendarRange className="h-5 w-5 shrink-0 text-muted-foreground" />
                        {getTranslation("proposal.availability_title")}
                    </p>
                    <p className="text-sm text-muted-foreground">{getTranslation("proposal.availability_waiting")}</p>
                </div>
                <Button type="button" className="w-full cursor-pointer" onClick={() => setEditingAvailability(true)}>
                    {getTranslation("proposal.idea_give_availability")}
                </Button>
            </CardContent>
        </Card>
    );

    return (
        <div className="mx-auto grid w-full max-w-6xl gap-6 lg:grid-cols-[minmax(0,1fr)_360px]">
            {/* Main column: the idea, then what the person has to do. */}
            <div className="min-w-0 space-y-6">
                {/* On a phone the side column ends up at the bottom: the call to answer stays up here. */}
                <div className="lg:hidden empty:hidden">{answerPrompt}</div>

                <Card className="gap-0 overflow-hidden py-0">
                    <ProposalImageCarousel images={proposal.images} fallbackAlt={proposal.title} />

                    <CardContent className="space-y-4 p-4 sm:p-6">
                        {/* Status chips on the left, time left on the right. */}
                        <div className="flex flex-wrap items-center gap-2">
                            <span className="flex items-center gap-1.5 rounded-full border border-orange-200 bg-orange-50 px-3 py-1 text-sm font-medium text-orange-700 dark:border-orange-900/60 dark:bg-orange-950/30 dark:text-orange-300">
                                <Lightbulb className="h-3.5 w-3.5" />
                                {getTranslation("proposal.chip_proposal")}
                            </span>
                            {proposal.isOrganizer && isOpen && (
                                <span className="flex items-center gap-1.5 rounded-full border px-3 py-1 text-sm text-muted-foreground">
                                    <Sparkles className="h-3.5 w-3.5" />
                                    {getTranslation("proposal.badge_your_idea")}
                                </span>
                            )}
                            {isOpen && !deadlinePassed && (
                                <span className="rounded-full border px-3 py-1 text-sm text-muted-foreground">
                                    {getTranslation("proposal.chip_voting")}
                                </span>
                            )}
                            {proposal.status === ProposalStatus.Converted && <Badge variant="secondary">{getTranslation("proposal.status_converted")}</Badge>}
                            {proposal.status === ProposalStatus.Canceled && <Badge variant="secondary">{getTranslation("proposal.status_canceled")}</Badge>}
                            {proposal.status === ProposalStatus.Expired && <Badge variant="secondary">{getTranslation("proposal.status_expired")}</Badge>}

                            {isOpen && (
                                <span className="ml-auto flex items-center gap-1.5 rounded-full border px-3 py-1 text-sm text-muted-foreground">
                                    <Hourglass className="h-3.5 w-3.5" />
                                    {deadlinePassed
                                        ? getTranslation("proposal.deadline_passed")
                                        : daysLeft <= 0
                                            ? getTranslation("proposal.last_day")
                                            : getTranslation(daysLeft === 1 ? "proposal.days_left_one" : "proposal.days_left_other", { count: daysLeft })}
                                </span>
                            )}
                        </div>

                        <div className="space-y-2">
                            <h1 className="text-2xl font-bold leading-tight [overflow-wrap:anywhere] sm:text-3xl">{proposal.title}</h1>
                            <p className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
                                <Avatar size="sm">
                                    <AvatarImage src={resolveMediaUrl(organizer?.avatarUrl ?? undefined)} alt="" />
                                    <AvatarFallback>{proposal.createdBy.charAt(0).toUpperCase()}</AvatarFallback>
                                </Avatar>
                                <span>
                                    {getTranslation("proposal.proposed_by")} <span className="font-medium text-foreground">{proposal.createdBy}</span>
                                </span>
                                <span className="rounded-full border px-2 py-0.5 text-xs">{getTranslation("proposal.organizer_label")}</span>
                            </p>
                        </div>

                        {proposal.description.trim() && (
                            <div>
                                {/* On a phone a long text is cut after a few lines; wider screens show it all. */}
                                <p
                                    className={`whitespace-pre-wrap [overflow-wrap:anywhere] ${descriptionOpen ? "" : "line-clamp-4 sm:line-clamp-none"}`}
                                >
                                    {proposal.description}
                                </p>
                                {longDescription && (
                                    <button
                                        type="button"
                                        onClick={() => setDescriptionOpen((open) => !open)}
                                        className="mt-1 cursor-pointer text-sm font-medium text-orange-700 underline-offset-4 hover:underline sm:hidden"
                                    >
                                        {getTranslation(descriptionOpen ? "proposal.description_less" : "proposal.description_more")}
                                    </button>
                                )}
                            </div>
                        )}

                        {/* When, and until when people can answer. */}
                        <div className={`grid gap-3 ${isOpen ? "sm:grid-cols-2" : ""}`}>
                            <div className="flex items-center gap-3 rounded-xl border bg-muted/30 p-3">
                                <CalendarRange className="h-6 w-6 shrink-0 text-sky-700 dark:text-sky-400" />
                                <div className="min-w-0">
                                    <p className="text-xs text-muted-foreground">{getTranslation("proposal.window_label")}</p>
                                    <p className="font-semibold">
                                        {getTranslation("proposal.window", {
                                            start: formatDay(proposal.windowStart),
                                            end: formatDay(proposal.windowEnd),
                                        })}
                                    </p>
                                </div>
                            </div>

                            {isOpen && (
                                <div className="flex items-center gap-3 rounded-xl border bg-muted/30 p-3">
                                    <Clock className="h-6 w-6 shrink-0 text-orange-600 dark:text-orange-400/80" />
                                    <div className="min-w-0">
                                        <p className="text-xs text-muted-foreground">{getTranslation("proposal.deadline_label")}</p>
                                        <p className="font-semibold">{formatDeadline(proposal.responseDeadline)}</p>
                                    </div>
                                </div>
                            )}
                        </div>

                        {/* Who is in so far. */}
                        <div className="flex items-center gap-3 rounded-xl border bg-muted/30 px-3 py-2.5 text-sm">
                            <Users className="h-4 w-4 shrink-0 text-muted-foreground" />
                            <span className="min-w-0 flex-1">
                                <span className="font-semibold">
                                    {getTranslation(
                                        proposal.interestedCount === 1 ? "proposal.interested_one" : "proposal.interested_other",
                                        { count: proposal.interestedCount },
                                    )}
                                </span>
                                {isOpen && (
                                    <span className="text-muted-foreground">
                                        {" · "}
                                        {proposal.answeredCount < proposal.interestedCount
                                            ? getTranslation("proposal.strip_waiting")
                                            : getTranslation("proposal.strip_all_answered")}
                                    </span>
                                )}
                            </span>
                            {shownParticipants.length > 0 && (
                                <AvatarGroup>
                                    {shownParticipants.map((participant) => (
                                        <Avatar key={participant.username} size="sm">
                                            <AvatarImage src={resolveMediaUrl(participant.avatarUrl ?? undefined)} alt={participant.username} />
                                            <AvatarFallback>{participant.username.charAt(0).toUpperCase()}</AvatarFallback>
                                        </Avatar>
                                    ))}
                                    {hiddenParticipants > 0 && (
                                        <AvatarGroupCount className="size-6 text-xs">+{hiddenParticipants}</AvatarGroupCount>
                                    )}
                                </AvatarGroup>
                            )}
                        </div>

                        <div className="space-y-2 text-sm">
                            {localisation && localisationText && (
                                <div className="flex items-center gap-2">
                                    <MapPin className="h-4 w-4 shrink-0 text-red-700" />
                                    <span className="truncate">{localisationText}</span>
                                    {localisationUrl && (
                                        <Button
                                            type="button"
                                            variant="ghost"
                                            size="sm"
                                            className="h-6 w-6 cursor-pointer p-0"
                                            onClick={() => openExternalUrl(localisationUrl)}
                                        >
                                            <ExternalLink className="h-3 w-3" />
                                        </Button>
                                    )}
                                </div>
                            )}

                            {safeLink && (
                                <div className="flex items-center gap-2">
                                    <ExternalLink className="h-4 w-4 shrink-0 text-purple-600" />
                                    <a
                                        href={safeLink}
                                        target="_blank"
                                        rel="noopener noreferrer"
                                        className="truncate text-blue-700 hover:underline dark:text-blue-400"
                                    >
                                        {safeLink}
                                    </a>
                                </div>
                            )}
                        </div>

                        {proposal.status === ProposalStatus.Converted && proposal.convertedActivityId && (
                            <Button type="button" className="cursor-pointer" onClick={() => navigate(`/activities/${proposal.convertedActivityId}`)}>
                                {getTranslation("proposal.see_activity")}
                            </Button>
                        )}
                    </CardContent>
                </Card>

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
                                    className="cursor-pointer"
                                    disabled={setInterest.isPending}
                                    onClick={() => handleInterest(true)}
                                >
                                    {getTranslation("proposal.interest_yes")}
                                </Button>
                                <Button
                                    type="button"
                                    variant={proposal.myInterest === false ? "default" : "outline"}
                                    className="cursor-pointer"
                                    disabled={setInterest.isPending}
                                    onClick={() => handleInterest(false)}
                                >
                                    {getTranslation("proposal.interest_no")}
                                </Button>
                            </CardContent>
                        )}
                    </Card>
                )}

                {canAnswer && isInterested && hasAnswered && (
                        <Card className="py-0">
                            <CardContent className="flex items-center gap-3 p-4">
                                <CircleCheck className="h-5 w-5 shrink-0 text-green-600" />
                                <p className="min-w-0 flex-1 text-sm font-medium">
                                    {getTranslation(
                                        proposal.myAvailabilities.length === 1
                                            ? "proposal.availability_answered_one"
                                            : "proposal.availability_answered_other",
                                        { count: proposal.myAvailabilities.length },
                                    )}
                                </p>
                                <Button
                                    type="button"
                                    variant="outline"
                                    size="sm"
                                    className="shrink-0 cursor-pointer gap-1.5"
                                    onClick={() => setEditingAvailability(true)}
                                >
                                    <Pencil className="h-3.5 w-3.5" />
                                    {getTranslation("proposal.availability_edit")}
                                </Button>
                            </CardContent>
                        </Card>
                )}

                <Modal
                    open={editingAvailability && canAnswer && isInterested}
                    onClose={() => setEditingAvailability(false)}
                    className="max-h-[90vh] overflow-y-auto sm:max-w-xl"
                >
                    <ModalHeader>
                        <ModalTitle>{getTranslation("proposal.availability_title")}</ModalTitle>
                        <ModalDescription>{getTranslation("proposal.availability_description")}</ModalDescription>
                    </ModalHeader>
                    <div className="mt-4">
                        {/* Remounted after each save so the picker starts again from the saved answer. */}
                        <AvailabilityPicker
                            key={proposal.myAvailabilitySubmittedAt ?? "none"}
                            proposal={proposal}
                            isSaving={submitAvailabilities.isPending}
                            onSubmit={handleSubmitAvailabilities}
                        />
                    </div>
                </Modal>
            </div>

            {/* Side column: the result for the organizer, and who is in. */}
            <aside className="min-w-0 space-y-6 lg:sticky lg:top-6 lg:self-start">
                <div className="hidden lg:block empty:hidden">{answerPrompt}</div>

                <BestDatesPanel
                    proposal={proposal}
                    enabled={proposal.isOrganizer && isOpen}
                    answeredCount={proposal.answeredCount}
                    interestedCount={proposal.interestedCount}
                />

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
                            <ul className="space-y-3">
                                {proposal.participants.map((participant) => (
                                    <li key={participant.username} className="flex items-center gap-3 text-sm">
                                        <Avatar>
                                            <AvatarImage src={resolveMediaUrl(participant.avatarUrl ?? undefined)} alt="" />
                                            <AvatarFallback>{participant.username.charAt(0).toUpperCase()}</AvatarFallback>
                                        </Avatar>
                                        <div className="min-w-0 flex-1">
                                            <p className="truncate font-medium">{participant.username}</p>
                                            {participant.username === proposal.createdBy && (
                                                <p className="text-xs text-muted-foreground">
                                                    {getTranslation("proposal.organizer_label")}
                                                </p>
                                            )}
                                        </div>
                                        {participant.hasSubmittedAvailability && (
                                            <span className="flex shrink-0 items-center gap-1 rounded-full bg-green-50 px-2 py-0.5 text-xs text-green-700 dark:bg-green-950/40 dark:text-green-400">
                                                <Check className="h-3 w-3" />
                                                {getTranslation("proposal.participant_answered")}
                                            </span>
                                        )}
                                    </li>
                                ))}
                            </ul>
                        )}

                        {isOpen && proposal.participants.length <= 1 && (
                            <p className="mt-4 border-t pt-3 text-xs text-muted-foreground">
                                {getTranslation("proposal.participants_waiting")}
                            </p>
                        )}
                    </CardContent>
                </Card>
            </aside>
        </div>
    );
}
