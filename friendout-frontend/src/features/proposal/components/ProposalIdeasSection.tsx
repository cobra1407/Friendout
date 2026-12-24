import { Lightbulb } from "lucide-react";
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

/**
 * The "ideas to validate" area of the home page: a row of compact proposals, or, when there is
 * none, an invitation to launch one.
 */
export const ProposalIdeasSection = ({ proposals, isLoading, expanded = false, onOpen, onCreate }: ProposalIdeasSectionProps) => (
    <section className="space-y-4">
        <div className="flex items-center justify-between gap-3">
            <div className="flex items-center gap-2">
                <h2 className="text-xl font-semibold">{getTranslation("proposal.home_ideas_title")}</h2>
                {proposals.length > 0 && (
                    <span className="rounded-full bg-muted px-2 py-0.5 text-sm text-muted-foreground">{proposals.length}</span>
                )}
                <span className="hidden rounded-full bg-orange-100 px-2 py-0.5 text-xs font-medium text-orange-700 sm:inline">
                    {getTranslation("proposal.home_ideas_badge")}
                </span>
            </div>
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
                className="flex w-full cursor-pointer items-center gap-4 rounded-xl border-2 border-dashed border-orange-300 bg-orange-50/50 p-5 text-left transition-colors hover:bg-orange-50 dark:bg-orange-950/10"
            >
                <Lightbulb className="h-8 w-8 shrink-0 text-orange-600" />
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
                <div className="-mx-4 flex snap-x gap-4 overflow-x-auto px-4 pb-2">
                    {proposals.map((proposal) => (
                        <ProposalIdeaCard key={proposal.id} proposal={proposal} onOpen={onOpen} />
                    ))}
                </div>
            )
        )}
    </section>
);
