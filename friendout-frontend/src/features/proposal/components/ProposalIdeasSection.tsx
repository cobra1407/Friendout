import { useEffect, useRef, useState } from "react";
import { ChevronLeft, ChevronRight, Lightbulb } from "lucide-react";
import { Button } from "@/components/ui/button";
import { getTranslation } from "@/i18n";
import type { Proposal } from "@/features/proposal/types/proposal.type";
import ProposalIdeaCard from "@/features/proposal/components/ProposalIdeaCard";

interface ProposalIdeasSectionProps {
    proposals: Proposal[];
    isLoading: boolean;
    /** Show every idea as a grid instead of a single scrolling row (when only ideas are shown). */
    expanded?: boolean;
    onOpen: (id: string) => void;
    onCreate: () => void;
}

/** One card (260px) plus the gap between two cards. */
const SCROLL_STEP = 276;

/**
 * The "ideas to validate" area of the home page: a row of compact proposals, or, when there is
 * none, an invitation to launch one.
 */
export const ProposalIdeasSection = ({ proposals, isLoading, expanded = false, onOpen, onCreate }: ProposalIdeasSectionProps) => {
    const rowRef = useRef<HTMLDivElement>(null);
    const [canScroll, setCanScroll] = useState({ previous: false, next: false });
    const showRow = !isLoading && !expanded && proposals.length > 0;

    const updateArrows = () => {
        const row = rowRef.current;
        if (!row) return;
        // 1px of tolerance: scroll positions can be fractional when the page is zoomed.
        setCanScroll({
            previous: row.scrollLeft > 1,
            next: row.scrollLeft + row.clientWidth < row.scrollWidth - 1,
        });
    };

    // The observer fires once on observe, then on every resize of the row.
    useEffect(() => {
        const row = rowRef.current;
        if (!row) return;
        const observer = new ResizeObserver(updateArrows);
        observer.observe(row);
        return () => observer.disconnect();
    }, [showRow, proposals.length]);

    const scrollRow = (direction: 1 | -1) =>
        rowRef.current?.scrollBy({ left: direction * SCROLL_STEP, behavior: "smooth" });

    return (
        <section className="space-y-4">
            <div className="flex items-center justify-between gap-3">
                <div className="flex items-center gap-2">
                    <h2 className="text-xl font-semibold">{getTranslation("proposal.home_ideas_title")}</h2>
                    {proposals.length > 0 && (
                        <span className="rounded-full bg-muted px-2 py-0.5 text-sm text-muted-foreground">{proposals.length}</span>
                    )}
                    <span className="hidden rounded-full bg-orange-100 px-2 py-0.5 text-xs font-medium text-orange-700 sm:inline dark:bg-orange-950/40 dark:text-orange-300/90">
                        {getTranslation("proposal.home_ideas_badge")}
                    </span>
                </div>

                {/* The scrollbar is hidden, so mouse users need these. On touch screens, swiping is enough. */}
                {showRow && (canScroll.previous || canScroll.next) && (
                    <div className="hidden gap-2 sm:flex">
                        <Button
                            type="button"
                            variant="outline"
                            size="icon"
                            className="h-8 w-8 cursor-pointer rounded-full"
                            disabled={!canScroll.previous}
                            onClick={() => scrollRow(-1)}
                            aria-label={getTranslation("proposal.ideas_previous")}
                        >
                            <ChevronLeft className="h-4 w-4" />
                        </Button>
                        <Button
                            type="button"
                            variant="outline"
                            size="icon"
                            className="h-8 w-8 cursor-pointer rounded-full"
                            disabled={!canScroll.next}
                            onClick={() => scrollRow(1)}
                            aria-label={getTranslation("proposal.ideas_next")}
                        >
                            <ChevronRight className="h-4 w-4" />
                        </Button>
                    </div>
                )}
            </div>

            {isLoading && (
                <div className="flex gap-4 overflow-hidden">
                    {Array.from({ length: 3 }).map((_, i) => (
                        <div key={i} className="h-[150px] w-[260px] shrink-0 animate-pulse rounded-xl bg-muted" />
                    ))}
                </div>
            )}

            {!isLoading && proposals.length === 0 && (
                <button
                    type="button"
                    onClick={onCreate}
                    className="flex w-full cursor-pointer items-center gap-4 rounded-xl border-2 border-dashed border-orange-200 bg-card p-5 text-left transition-colors hover:bg-orange-50/60 dark:border-orange-900/60 dark:hover:bg-orange-950/20"
                >
                    <Lightbulb className="h-8 w-8 shrink-0 text-orange-500 dark:text-orange-400/70" />
                    <div>
                        <p className="font-semibold">{getTranslation("proposal.home_empty_title")}</p>
                        <p className="text-sm text-muted-foreground">{getTranslation("proposal.home_empty_text")}</p>
                    </div>
                </button>
            )}

            {!isLoading && proposals.length > 0 && (
                expanded ? (
                    <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
                        {proposals.map((proposal) => (
                            <ProposalIdeaCard key={proposal.id} proposal={proposal} onOpen={onOpen} fixedWidth={false} />
                        ))}
                    </div>
                ) : (
                    <div
                        ref={rowRef}
                        onScroll={updateArrows}
                        className="-mx-4 flex snap-x scroll-px-4 gap-4 overflow-x-auto px-4 pb-2 [scrollbar-width:none] [&::-webkit-scrollbar]:hidden"
                    >
                        {proposals.map((proposal) => (
                            <ProposalIdeaCard key={proposal.id} proposal={proposal} onOpen={onOpen} />
                        ))}
                    </div>
                )
            )}
        </section>
    );
};
