import { differenceInCalendarDays, format, isSameDay, isSameMonth } from "date-fns";
import { enUS, fr } from "date-fns/locale";
import { Clock, Lightbulb, MapPin } from "lucide-react";

import defaultActivityImage from "@/assets/images/default-activity-card.webp";
import { Card } from "@/components/ui/card";
import { toDateOnly } from "@/features/proposal/utils/proposalDates";
import { getLang, getTranslation } from "@/i18n";

interface ProposalPreviewProps {
    title: string;
    description: string;
    /** Object URLs of the chosen pictures, the first one being the cover. */
    images: string[];
    /** The chosen days, in order. */
    days: Date[];
    place?: string | null;
    deadline: Date;
}

interface Month {
    first: Date;
    periods: { start: Date; end: Date }[];
}

/** The days by month, days in a row being said as one period. */
const byMonth = (days: Date[]): Month[] => {
    const months: Month[] = [];
    for (const day of days) {
        let month = months[months.length - 1];
        if (!month || !isSameMonth(month.first, day)) {
            month = { first: day, periods: [] };
            months.push(month);
        }
        const period = month.periods[month.periods.length - 1];
        if (period && differenceInCalendarDays(day, period.end) === 1) period.end = day;
        else month.periods.push({ start: day, end: day });
    }
    return months;
};

/**
 * The card as others will discover the proposal. Unlike the list card, which only has room for
 * "from ... to ...", it spells out every possible day, so the organizer can check them.
 */
export function ProposalPreview({ title, description, images, days, place, deadline }: ProposalPreviewProps) {
    const locale = getLang() === "fr" ? fr : enUS;
    const shortDay = (date: Date) => format(date, "EEE d", { locale });

    return (
        <Card className="mx-auto w-full max-w-[500px] gap-0 overflow-hidden py-0">
            <div className="relative h-36">
                <img src={images[0] ?? defaultActivityImage} alt="" className="absolute inset-0 h-full w-full object-cover" />
                <span className="absolute left-3 top-3 flex items-center gap-1.5 rounded-full border border-orange-200 bg-orange-50 px-3 py-1 text-xs font-medium text-orange-700 dark:border-orange-900/60 dark:bg-orange-950 dark:text-orange-300">
                    <Lightbulb className="h-3.5 w-3.5" />
                    {getTranslation("proposal.chip_proposal")}
                </span>
                {images.length > 1 && (
                    <span className="absolute bottom-2 right-2 rounded bg-background/80 px-1.5 py-0.5 text-xs">
                        +{images.length - 1}
                    </span>
                )}
            </div>

            <div className="space-y-4 p-4 text-sm">
                <div className="space-y-1">
                    <h3 className="text-lg font-semibold leading-snug [overflow-wrap:anywhere]">{title}</h3>
                    {description.trim() && (
                        <p className="line-clamp-2 text-muted-foreground [overflow-wrap:anywhere]">{description}</p>
                    )}
                </div>

                <div className="space-y-3">
                    <p className="font-medium">
                        {getTranslation(
                            days.length === 1 ? "proposal.step_days_count_one" : "proposal.step_days_count_other",
                            { count: days.length },
                        )}
                    </p>
                    {byMonth(days).map(({ first, periods }) => (
                        <div key={toDateOnly(first)} className="flex items-start gap-3">
                            {/* A calendar leaf: the month is found at a glance. */}
                            <div className="w-14 shrink-0 overflow-hidden rounded-lg border text-center">
                                <p className="bg-orange-600 py-0.5 text-xs font-semibold uppercase text-white">
                                    {format(first, "LLL", { locale })}
                                </p>
                                <p className="py-1 text-xs text-muted-foreground">{format(first, "yyyy")}</p>
                            </div>
                            <ul className="flex min-w-0 flex-1 flex-wrap gap-1.5">
                                {periods.map(({ start, end }) => (
                                    <li key={toDateOnly(start)} className="rounded-md bg-muted px-2.5 py-1 font-medium">
                                        {isSameDay(start, end)
                                            ? shortDay(start)
                                            : getTranslation("proposal.recap_period", { start: shortDay(start), end: shortDay(end) })}
                                    </li>
                                ))}
                            </ul>
                        </div>
                    ))}
                </div>

                <div className="space-y-2 border-t pt-3">
                    {place && (
                        <p className="flex items-center gap-2">
                            <MapPin className="h-4 w-4 shrink-0 text-red-700" />
                            <span className="min-w-0 truncate">{place}</span>
                        </p>
                    )}
                    <p className="flex items-center gap-2">
                        <Clock className="h-4 w-4 shrink-0 text-green-600" />
                        {getTranslation("proposal.deadline", { date: format(deadline, "PPP", { locale }) })}
                    </p>
                </div>
            </div>
        </Card>
    );
}
