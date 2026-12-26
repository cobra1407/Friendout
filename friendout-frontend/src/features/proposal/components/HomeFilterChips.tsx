import { SlidersHorizontal, X } from "lucide-react";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { getTranslation } from "@/i18n";
import type { TimeFilter } from "@/features/activity/types/activityFilter.type";

export type HomeScope = "all" | "activities" | "proposals";

interface HomeFilterChipsProps {
    scope: HomeScope;
    onScopeChange: (scope: HomeScope) => void;
    onlyMine: boolean;
    onOnlyMineChange: (value: boolean) => void;
    timeFilter: TimeFilter;
    onTimeFilterChange: (value: TimeFilter) => void;
    /** True when something narrows the list (a chip or the search): shows the reset button. */
    hasActiveFilters: boolean;
    onReset: () => void;
}

const TIME_FILTERS: Array<{ value: Exclude<TimeFilter, "all">; label: string }> = [
    { value: "upcoming", label: "activity.filter_upcoming" },
    { value: "past", label: "activity.filter_past" },
];

const SCOPES: Array<{ value: HomeScope; label: string }> = [
    { value: "all", label: "proposal.chip_all" },
    { value: "activities", label: "proposal.chip_activities" },
    { value: "proposals", label: "proposal.chip_proposals" },
];

const chipClass = (active: boolean) =>
    `shrink-0 cursor-pointer rounded-full border px-3 py-1 text-sm transition-colors ${
        active
            ? "border-primary bg-primary text-primary-foreground"
            : "bg-background text-foreground hover:bg-muted"
    }`;

/**
 * The quick filters of the home page. On a wide screen they all sit in one row. On a phone only
 * "what to show" stays in the row; the other filters move behind a "filters" button that shows
 * how many are active.
 */
export const HomeFilterChips = ({
    scope,
    onScopeChange,
    onlyMine,
    onOnlyMineChange,
    timeFilter,
    onTimeFilterChange,
    hasActiveFilters,
    onReset,
}: HomeFilterChipsProps) => {
    const secondaryCount = (onlyMine ? 1 : 0) + (timeFilter !== "all" ? 1 : 0);

    // Tapping the active time chip again goes back to every date.
    const timeChips = TIME_FILTERS.map(({ value, label }) => (
        <button
            key={value}
            type="button"
            aria-pressed={timeFilter === value}
            className={chipClass(timeFilter === value)}
            onClick={() => onTimeFilterChange(timeFilter === value ? "all" : value)}
        >
            {getTranslation(label)}
        </button>
    ));

    const mineChip = (
        <button
            type="button"
            aria-pressed={onlyMine}
            className={chipClass(onlyMine)}
            onClick={() => onOnlyMineChange(!onlyMine)}
        >
            {getTranslation("proposal.chip_mine")}
        </button>
    );

    const resetButton = hasActiveFilters && (
        <button
            type="button"
            onClick={onReset}
            className="flex shrink-0 cursor-pointer items-center gap-1 rounded-full px-3 py-1 text-sm text-muted-foreground hover:text-foreground"
        >
            <X className="h-3.5 w-3.5" />
            {getTranslation("proposal.chip_reset")}
        </button>
    );

    return (
        <div className="flex items-center gap-2" role="toolbar">
            <div className="flex min-w-0 flex-1 gap-2 overflow-x-auto pb-1">
                {SCOPES.map(({ value, label }) => (
                    <button
                        key={value}
                        type="button"
                        aria-pressed={scope === value}
                        className={chipClass(scope === value)}
                        onClick={() => onScopeChange(value)}
                    >
                        {getTranslation(label)}
                    </button>
                ))}

                {/* Wide screens: everything in the same row. */}
                <div className="hidden items-center gap-2 md:flex">
                    {mineChip}
                    <span className="mx-1 h-5 w-px shrink-0 bg-border" aria-hidden />
                    {timeChips}
                    {resetButton}
                </div>
            </div>

            {/* Phones: the other filters behind one button. */}
            <Popover>
                <PopoverTrigger asChild>
                    <button
                        type="button"
                        aria-label={getTranslation("proposal.chip_filters")}
                        className={`relative flex h-8 w-8 shrink-0 cursor-pointer items-center justify-center rounded-full border md:hidden ${
                            secondaryCount > 0 ? "border-primary bg-primary text-primary-foreground" : "bg-background"
                        }`}
                    >
                        <SlidersHorizontal className="h-4 w-4" />
                        {secondaryCount > 0 && (
                            <span className="absolute -right-1 -top-1 flex h-4 min-w-4 items-center justify-center rounded-full bg-orange-500 px-1 text-[10px] font-semibold text-white">
                                {secondaryCount}
                            </span>
                        )}
                    </button>
                </PopoverTrigger>
                <PopoverContent align="end" className="w-64 space-y-3 p-3">
                    <div className="flex flex-wrap gap-2">
                        {mineChip}
                        {timeChips}
                    </div>
                    {resetButton}
                </PopoverContent>
            </Popover>
        </div>
    );
};
