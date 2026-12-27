import { useState } from "react";
import { CalendarRange, Check, Users } from "lucide-react";
import { differenceInCalendarDays } from "date-fns";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Modal, ModalDescription, ModalHeader, ModalTitle } from "@/components/ui/modal";
import { AvailabilityPicker } from "@/features/proposal/components/AvailabilityPicker";
import { getTranslation } from "@/i18n";
import type { Proposal, ProposalAvailabilityDay } from "@/features/proposal/types/proposal.type";
import { useSetProposalInterest, useSubmitProposalAvailabilities } from "@/features/proposal/hooks/useProposals";
import { getProposalErrorMessage } from "@/features/proposal/utils/proposalErrors";
import { formatDay } from "@/features/proposal/utils/proposalDates";

interface ProposalIdeaCardProps {
    proposal: Proposal;
    onOpen: (id: string) => void;
    fixedWidth?: boolean;
}

const expiryLabel = (deadline: string): string => {
    if (new Date(deadline) < new Date()) return getTranslation("proposal.deadline_passed");

    const days = differenceInCalendarDays(new Date(deadline), new Date());
    return days <= 0
        ? getTranslation("proposal.idea_expires_today")
        : getTranslation("proposal.idea_expires_days", { count: days });
};

/**
 * A compact proposal for the home page: the idea, when, how many are in, and the one action that
 * matters ("that suits me") without opening the details.
 */
export default function ProposalIdeaCard({
    proposal,
    onOpen,
    fixedWidth = true,
}: ProposalIdeaCardProps) {
    const setInterest = useSetProposalInterest(proposal.id);
    const submitAvailabilities = useSubmitProposalAvailabilities(proposal.id);
    // Saying "I'm in" goes straight to "when are you free?", without leaving the list.
    const [askAvailabilities, setAskAvailabilities] = useState(false);

    // A proposal stays open for a while after its deadline (the organizer still has to confirm a
    // date), but nobody else can answer anymore.
    const deadlinePassed = new Date(proposal.responseDeadline) < new Date();
    const iAmIn = !proposal.isOrganizer && proposal.myInterest === true;
    const iDeclined = !proposal.isOrganizer && proposal.myInterest === false;
    const mustAnswer = !proposal.isOrganizer && proposal.myInterest == null && !deadlinePassed;
    const needsAvailabilities = iAmIn && !proposal.myAvailabilitySubmittedAt && !deadlinePassed;
    const urgent =
        differenceInCalendarDays(new Date(proposal.responseDeadline), new Date()) <= 1;

    const handleWant = (event: React.MouseEvent) => {
        event.stopPropagation();
        setInterest.mutate(true, {
            onSuccess: () => setAskAvailabilities(true),
            onError: (error) => toast.error(getProposalErrorMessage(error)),
        });
    };

    const handleOpenAvailabilities = (event: React.MouseEvent) => {
        event.stopPropagation();
        setAskAvailabilities(true);
    };

    const handleSubmitAvailabilities = (days: ProposalAvailabilityDay[]) =>
        submitAvailabilities.mutate(days, {
            onSuccess: () => {
                setAskAvailabilities(false);
                toast.success(getTranslation("proposal.availability_saved"));
            },
            onError: (error) => toast.error(getProposalErrorMessage(error)),
        });

    return (
        <>
        <div
            role="button"
            tabIndex={0}
            onClick={() => onOpen(proposal.id)}
            onKeyDown={(e) => e.key === "Enter" && onOpen(proposal.id)}
            className={`relative flex cursor-pointer flex-col overflow-hidden rounded-xl border border-solid bg-card p-4 shadow-xs transition-shadow hover:shadow-md ${fixedWidth ? "w-[260px] shrink-0 snap-start" : "w-full"
                } ${iAmIn ? "border-orange-300 bg-orange-50 dark:bg-orange-950/20" : ""
                } ${iDeclined ? "opacity-60" : ""}`}
        >
            {/* dotted corner */}
            <div
                aria-hidden="true"
                className="pointer-events-none absolute top-0 right-0 h-15 w-15 opacity-45 dark:opacity-25"
                style={{
                    backgroundImage:
                        "radial-gradient(circle, currentColor 1.25px, transparent 1.25px)",
                    backgroundSize: "10px 10px",
                    color: iAmIn ? "#ea580c" : "#f59e0b",
                    WebkitMaskImage:
                        "radial-gradient(ellipse at 100% 0%, #000 0%, rgba(0,0,0,0.55) 45%, transparent 75%)",
                    maskImage:
                        "radial-gradient(ellipse at 100% 0%, #000 0%, rgba(0,0,0,0.55) 45%, transparent 75%)",
                }}
            />

            {/* Contenu placé au-dessus du calque décoratif */}
            <div className="relative z-10 flex flex-1 flex-col gap-3">
                <h3 className="line-clamp-2 font-semibold leading-snug [overflow-wrap:anywhere]">
                    {proposal.title}
                </h3>

                <div className="space-y-1 text-sm text-muted-foreground">
                    <div className="flex items-center gap-2">
                        <CalendarRange className="h-4 w-4 shrink-0" />
                        <span className="truncate">
                            {getTranslation("proposal.window", {
                                start: formatDay(proposal.windowStart),
                                end: formatDay(proposal.windowEnd),
                            })}
                        </span>
                    </div>
                    <div className="flex items-center gap-2">
                        <Users className="h-4 w-4 shrink-0" />
                        <span>
                            {getTranslation(
                                proposal.interestedCount === 1
                                    ? "proposal.interested_one"
                                    : "proposal.interested_other",
                                { count: proposal.interestedCount },
                            )}
                        </span>
                    </div>
                </div>

                <div className="mt-auto flex items-center justify-between gap-2">
                    <span
                        className={`rounded-full px-2 py-0.5 text-xs ${urgent
                            ? "bg-orange-100 text-orange-700 dark:bg-orange-950/40 dark:text-orange-300"
                            : "bg-muted text-muted-foreground"
                            }`}
                    >
                        {expiryLabel(proposal.responseDeadline)}
                    </span>

                    {mustAnswer && (
                        <Button
                            size="sm"
                            className="cursor-pointer bg-orange-600 text-white hover:bg-orange-700"
                            disabled={setInterest.isPending}
                            onClick={handleWant}
                        >
                            {getTranslation("proposal.idea_want")}
                        </Button>
                    )}

                    {iAmIn && needsAvailabilities && (
                        <Button
                            size="sm"
                            className="cursor-pointer bg-orange-600 text-white hover:bg-orange-700"
                            onClick={handleOpenAvailabilities}
                        >
                            {getTranslation("proposal.idea_give_availability")}
                        </Button>
                    )}

                    {iAmIn && !needsAvailabilities && (
                        <span className="flex items-center gap-1 text-sm font-medium text-orange-700">
                            <Check className="h-4 w-4" />
                            {getTranslation("proposal.idea_interested")}
                        </span>
                    )}

                    {iDeclined && (
                        <span className="text-sm text-muted-foreground">
                            {getTranslation("proposal.idea_declined")}
                        </span>
                    )}

                    {proposal.isOrganizer && (
                        <span className="text-sm font-medium text-muted-foreground">
                            {getTranslation("proposal.idea_mine")}
                        </span>
                    )}
                </div>
            </div>
        </div>

        {/* Outside the clickable card: clicks inside the modal must not open the details page. */}
        <Modal
            open={askAvailabilities && !deadlinePassed}
            onClose={() => setAskAvailabilities(false)}
            // Wide enough for two months side by side; scrolls when they stack on a small screen.
            className="max-h-[90dvh] overflow-y-auto sm:max-w-xl"
        >
            <ModalHeader>
                <ModalTitle className="[overflow-wrap:anywhere]">{proposal.title}</ModalTitle>
                <ModalDescription>{getTranslation("proposal.availability_title")}</ModalDescription>
            </ModalHeader>
            <div className="mt-4">
                <AvailabilityPicker
                    key={proposal.myAvailabilitySubmittedAt ?? "none"}
                    proposal={proposal}
                    isSaving={submitAvailabilities.isPending}
                    onSubmit={handleSubmitAvailabilities}
                />
            </div>
        </Modal>
        </>
    );
}
