import { CalendarRange, Clock, Users, UserRound } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardFooter, CardHeader, CardTitle } from "@/components/ui/card";
import defaultActivityImage from "@/assets/images/default-activity-card.webp";
import { resolveMediaUrl } from "@/lib/media";
import { getTranslation } from "@/i18n";
import { ProposalStatus, type Proposal } from "@/features/proposal/types/proposal.type";
import { formatDay, formatDeadline } from "@/features/proposal/utils/proposalDates";

interface ProposalCardProps {
    proposal: Proposal;
    onViewDetails: (id: string) => void;
}

const STATUS_LABELS: Record<string, string> = {
    [ProposalStatus.Converted]: "proposal.status_converted",
    [ProposalStatus.Canceled]: "proposal.status_canceled",
    [ProposalStatus.Expired]: "proposal.status_expired",
};

export default function ProposalCard({ proposal, onViewDetails }: ProposalCardProps) {
    const isOpen = proposal.status === ProposalStatus.Open;
    const deadlinePassed = new Date(proposal.responseDeadline) < new Date();
    const needsMyAnswer =
        isOpen && !deadlinePassed && !proposal.isOrganizer && proposal.myInterest == null;
    const cover = proposal.images[0];

    return (
        <Card className={`flex flex-col max-w-[500px] hover:shadow-lg transition-shadow ${isOpen ? "" : "opacity-75"}`}>
            <CardHeader className="pb-3">
                <div className="flex flex-col gap-2">
                    <div className="flex flex-wrap gap-2">
                        {!isOpen && <Badge variant="secondary">{getTranslation(STATUS_LABELS[proposal.status])}</Badge>}
                        {proposal.isOrganizer && isOpen && (
                            <Badge variant="outline" className="text-xs">{getTranslation("proposal.badge_organizer")}</Badge>
                        )}
                        {needsMyAnswer && (
                            <Badge className="text-xs">{getTranslation("proposal.badge_to_answer")}</Badge>
                        )}
                        {!proposal.isOrganizer && proposal.myInterest === true && (
                            <Badge variant="outline" className="text-xs bg-green-500/15 text-green-700 dark:text-green-400 border-none">
                                {getTranslation("proposal.badge_interested")}
                            </Badge>
                        )}
                        {!proposal.isOrganizer && proposal.myInterest === false && (
                            <Badge variant="outline" className="text-xs">{getTranslation("proposal.badge_declined")}</Badge>
                        )}
                    </div>
                    <CardTitle className="text-lg font-semibold leading-snug line-clamp-2">
                        {proposal.title}
                    </CardTitle>
                </div>
            </CardHeader>

            <CardContent className="flex-grow space-y-3">
                <div
                    className="relative w-full h-32 rounded-md overflow-hidden cursor-pointer"
                    onClick={() => onViewDetails(proposal.id)}
                >
                    <img
                        src={resolveMediaUrl(cover?.url) ?? defaultActivityImage}
                        alt={cover?.altText ?? proposal.title}
                        className="absolute inset-0 w-full h-full object-cover"
                        loading="lazy"
                    />
                </div>

                <p className="text-sm text-muted-foreground line-clamp-2 min-h-[2.5rem]">
                    {proposal.description}
                </p>

                <div className="space-y-2 text-sm">
                    <div className="flex items-center gap-2">
                        <CalendarRange className="w-4 h-4 text-blue-600 shrink-0" />
                        <span>
                            {getTranslation("proposal.window", {
                                start: formatDay(proposal.windowStart),
                                end: formatDay(proposal.windowEnd),
                            })}
                        </span>
                    </div>

                    {isOpen && (
                        <div className="flex items-center gap-2">
                            <Clock className="w-4 h-4 text-green-600 shrink-0" />
                            <span>
                                {deadlinePassed
                                    ? getTranslation("proposal.deadline_passed")
                                    : getTranslation("proposal.deadline", { date: formatDeadline(proposal.responseDeadline) })}
                            </span>
                        </div>
                    )}

                    <div className="flex items-center gap-2">
                        <Users className="w-4 h-4 text-purple-600 shrink-0" />
                        <span>
                            {getTranslation(
                                proposal.interestedCount === 1 ? "proposal.interested_one" : "proposal.interested_other",
                                { count: proposal.interestedCount }
                            )}
                            {proposal.interestedCount > 0 && (
                                <span className="text-muted-foreground">
                                    {" · "}
                                    {getTranslation("proposal.answered", {
                                        answered: proposal.answeredCount,
                                        interested: proposal.interestedCount,
                                    })}
                                </span>
                            )}
                        </span>
                    </div>

                    <div className="flex items-center gap-2 text-xs text-muted-foreground">
                        <UserRound className="w-3 h-3" />
                        <span>
                            {getTranslation("proposal.created_by")} <span className="font-medium">{proposal.createdBy}</span>
                        </span>
                    </div>
                </div>
            </CardContent>

            <CardFooter>
                <Button
                    onClick={() => onViewDetails(proposal.id)}
                    className="w-full"
                    variant={needsMyAnswer ? "default" : "outline"}
                >
                    {getTranslation("proposal.view_details")}
                </Button>
            </CardFooter>
        </Card>
    );
}
