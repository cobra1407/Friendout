import { CalendarCheck, Trophy } from "lucide-react";
import { Badge } from "@/components/ui/badge";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { getTranslation } from "@/i18n";
import { useProposalBestDates } from "@/features/proposal/hooks/useProposals";
import { dayPartsLabel, formatDay } from "@/features/proposal/utils/proposalDates";

interface BestDatesPanelProps {
    proposalId: string;
    /** Only the organizer of an open proposal can ask for the best dates. */
    enabled: boolean;
}

/** The best dates for the organizer: the answer first, who is behind it on demand. */
export function BestDatesPanel({ proposalId, enabled }: BestDatesPanelProps) {
    const { data: suggestions, isLoading, isError } = useProposalBestDates(proposalId, enabled);

    if (!enabled) return null;

    return (
        <Card>
            <CardHeader>
                <CardTitle className="flex items-center gap-2">
                    <Trophy className="h-5 w-5 text-yellow-600" />
                    {getTranslation("proposal.best_dates_title")}
                </CardTitle>
                <CardDescription>{getTranslation("proposal.best_dates_description")}</CardDescription>
            </CardHeader>
            <CardContent className="space-y-3">
                {isLoading && <div className="h-20 rounded-lg bg-muted animate-pulse" />}

                {isError && <p className="text-sm text-destructive">{getTranslation("proposal.error_generic")}</p>}

                {suggestions && suggestions.length === 0 && (
                    <p className="text-sm text-muted-foreground">{getTranslation("proposal.best_dates_empty")}</p>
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
                    </div>
                ))}
            </CardContent>
        </Card>
    );
}
