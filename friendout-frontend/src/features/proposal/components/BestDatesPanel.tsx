import { useState } from "react";
import { CalendarCheck, PartyPopper, Trophy } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { getTranslation } from "@/i18n";
import { ConfirmDateModal } from "@/features/proposal/components/ConfirmDateModal";
import { useProposalBestDates } from "@/features/proposal/hooks/useProposals";
import type { Proposal, ProposalDateSuggestion } from "@/features/proposal/types/proposal.type";
import { dayPartsLabel, formatDay } from "@/features/proposal/utils/proposalDates";

/** How many people must have given their availabilities before any date can be computed. */
const PEOPLE_NEEDED = 2;

interface BestDatesPanelProps {
    proposal: Proposal;
    /** Only the organizer of an open proposal can ask for the best dates. */
    enabled: boolean;
    /** Interested people who gave their availabilities. */
    answeredCount: number;
    interestedCount: number;
}

/** The best dates for the organizer: the answer first, who is behind it on demand. */
export function BestDatesPanel({ proposal, enabled, answeredCount, interestedCount }: BestDatesPanelProps) {
    const { data: suggestions, isLoading, isError } = useProposalBestDates(proposal.id, enabled);
    const [chosen, setChosen] = useState<ProposalDateSuggestion | null>(null);

    if (!enabled) return null;

    const missing = Math.max(0, PEOPLE_NEEDED - answeredCount);
    const stillWaiting = answeredCount < interestedCount;

    return (
        <Card>
            <CardHeader>
                <CardTitle className="flex items-center gap-2">
                    <Trophy className="h-5 w-5 text-yellow-600" />
                    {getTranslation("proposal.best_dates_title")}
                    {stillWaiting && (
                        <Badge variant="outline" className="border-amber-300 bg-amber-50 text-amber-700 dark:border-amber-900/60 dark:bg-amber-950/30 dark:text-amber-300">
                            {getTranslation("proposal.best_dates_in_progress")}
                        </Badge>
                    )}
                </CardTitle>
                <CardDescription>{getTranslation("proposal.best_dates_description")}</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
                {isLoading && <div className="h-20 rounded-lg bg-muted animate-pulse" />}

                {isError && <p className="text-sm text-destructive">{getTranslation("proposal.error_generic")}</p>}

                {suggestions && suggestions.length === 0 && (
                    missing > 0 ? (
                        <div className="rounded-lg border bg-muted/30 p-4">
                            <p className="flex items-center gap-2 text-sm font-semibold">
                                <PartyPopper className="h-4 w-4 shrink-0 text-orange-500 dark:text-orange-400/80" />
                                {getTranslation(
                                    missing === 1 ? "proposal.best_dates_unlock_one" : "proposal.best_dates_unlock_other",
                                    { count: missing },
                                )}
                            </p>
                            <p className="mt-1 text-xs text-muted-foreground">
                                {getTranslation("proposal.best_dates_unlock_hint")}
                            </p>
                            <div className="mt-3 flex items-center justify-center gap-1.5" aria-hidden>
                                {Array.from({ length: PEOPLE_NEEDED }).map((_, i) => (
                                    <span
                                        key={i}
                                        className={`h-2.5 w-2.5 rounded-full ${i < answeredCount ? "bg-orange-500" : "border border-orange-300"}`}
                                    />
                                ))}
                            </div>
                        </div>
                    ) : (
                        <p className="text-sm text-muted-foreground">{getTranslation("proposal.best_dates_empty")}</p>
                    )
                )}

                {suggestions?.map((suggestion, index) => (
                    <div key={suggestion.date} className="rounded-lg border p-3">
                        <div className="flex flex-wrap items-center gap-2">
                            <Badge variant={index === 0 ? "default" : "secondary"}>#{index + 1}</Badge>
                            <span className="font-medium capitalize">{formatDay(suggestion.date)}</span>
                            <span className="text-sm text-muted-foreground">{dayPartsLabel(suggestion.dayParts)}</span>
                            <span className="ml-auto flex items-center gap-1 text-sm font-medium text-green-700 dark:text-green-400">
                                <CalendarCheck className="h-4 w-4" />
                                {getTranslation("proposal.best_dates_available", {
                                    available: suggestion.availableCount,
                                    total: suggestion.interestedCount,
                                })}
                            </span>
                        </div>

                        <details className="mt-2 text-sm">
                            <summary className="cursor-pointer text-muted-foreground">
                                {getTranslation("proposal.best_dates_who")}
                            </summary>
                            <div className="mt-2 space-y-1">
                                {suggestion.availableUsernames.length > 0 && (
                                    <p>
                                        <span className="font-medium text-green-700 dark:text-green-400">
                                            {getTranslation("proposal.who_available")}
                                        </span>{" "}
                                        {suggestion.availableUsernames.join(", ")}
                                    </p>
                                )}
                                {suggestion.unavailableUsernames.length > 0 && (
                                    <p>
                                        <span className="font-medium text-red-700 dark:text-red-400">
                                            {getTranslation("proposal.who_unavailable")}
                                        </span>{" "}
                                        {suggestion.unavailableUsernames.join(", ")}
                                    </p>
                                )}
                                {suggestion.pendingUsernames.length > 0 && (
                                    <p>
                                        <span className="font-medium text-muted-foreground">
                                            {getTranslation("proposal.who_pending")}
                                        </span>{" "}
                                        {suggestion.pendingUsernames.join(", ")}
                                    </p>
                                )}
                            </div>
                        </details>

                        <Button
                            type="button"
                            size="sm"
                            variant={index === 0 ? "default" : "outline"}
                            className="mt-3 w-full cursor-pointer"
                            onClick={() => setChosen(suggestion)}
                        >
                            {getTranslation("proposal.best_dates_choose")}
                        </Button>
                    </div>
                ))}
            </CardContent>

            {chosen && (
                <ConfirmDateModal proposal={proposal} suggestion={chosen} onClose={() => setChosen(null)} />
            )}
        </Card>
    );
}
