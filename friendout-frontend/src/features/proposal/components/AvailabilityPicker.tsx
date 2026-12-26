import { useMemo, useState } from "react";
import { differenceInCalendarMonths, getDay, startOfDay } from "date-fns";
import { enUS, fr } from "date-fns/locale";
import { CalendarDays, CircleCheck, Moon, Sun } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import { getLang, getTranslation } from "@/i18n";
import {
    DayPart,
    type DayPartFlags,
    type Proposal,
    type ProposalAvailabilityDay,
} from "@/features/proposal/types/proposal.type";
import {
    eachDay,
    formatDayWithWeekday,
    fromDateOnly,
    isRestricted,
    toDateOnly,
} from "@/features/proposal/utils/proposalDates";

interface AvailabilityPickerProps {
    proposal: Proposal;
    isSaving: boolean;
    onSubmit: (days: ProposalAvailabilityDay[]) => void;
}

const PARTS = [
    { flag: DayPart.Morning, label: "proposal.part_morning" },
    { flag: DayPart.Afternoon, label: "proposal.part_afternoon" },
    { flag: DayPart.Evening, label: "proposal.part_evening" },
] as const;

const isWeekend = (date: Date) => [0, 6].includes(getDay(date));

/**
 * Two steps. First, quick choices (weekends, weekday evenings) that answer in one tap, or "I
 * pick my days". Then a calendar limited to the window, where tapping a day means "whole day"
 * and each chosen day can be narrowed to some parts of it. Someone who already answered goes
 * straight to the calendar, with their answer in it.
 */
export function AvailabilityPicker({ proposal, isSaving, onSubmit }: AvailabilityPickerProps) {
    const dateLocale = getLang() === "fr" ? fr : enUS;

    // Days already behind us cannot be chosen, nor can days outside the window or ruled out
    // by the organizer.
    const days = useMemo(() => {
        const today = toDateOnly(startOfDay(new Date()));
        return eachDay(proposal.windowStart, proposal.windowEnd).filter(
            (day) => day >= today && !proposal.excludedDays.includes(day),
        );
    }, [proposal.windowStart, proposal.windowEnd, proposal.excludedDays]);

    const weekendDays = days.filter((day) => isWeekend(fromDateOnly(day)));
    const weekdayDays = days.filter((day) => !isWeekend(fromDateOnly(day)));

    const [showCalendar, setShowCalendar] = useState(!!proposal.myAvailabilitySubmittedAt);
    const [refine, setRefine] = useState(false);
    const [selection, setSelection] = useState<Record<string, DayPartFlags>>(() =>
        Object.fromEntries(proposal.myAvailabilities.map((day) => [day.date, day.dayParts])),
    );

    const answerWith = (chosen: string[], parts: DayPartFlags) =>
        onSubmit(chosen.map((day) => ({ date: day, dayParts: parts })));

    if (!showCalendar) {
        return (
            <div className="space-y-2">
                {weekendDays.length > 0 && (
                    <QuickChoice
                        icon={<Sun className="h-5 w-5" />}
                        title={getTranslation("proposal.option_weekends")}
                        hint={getTranslation("proposal.option_weekends_hint")}
                        disabled={isSaving}
                        onClick={() => answerWith(weekendDays, DayPart.WholeDay)}
                    />
                )}
                {weekdayDays.length > 0 && (
                    <QuickChoice
                        icon={<Moon className="h-5 w-5" />}
                        title={getTranslation("proposal.option_evenings")}
                        hint={getTranslation("proposal.option_evenings_hint")}
                        disabled={isSaving}
                        onClick={() => answerWith(weekdayDays, DayPart.Evening)}
                    />
                )}
                <QuickChoice
                    icon={<CalendarDays className="h-5 w-5" />}
                    title={getTranslation("proposal.option_pick")}
                    hint={getTranslation("proposal.option_pick_hint")}
                    disabled={isSaving}
                    onClick={() => setShowCalendar(true)}
                />
            </div>
        );
    }

    const firstDay = days[0];
    const lastDay = days[days.length - 1];
    const firstDate = firstDay ? fromDateOnly(firstDay) : undefined;
    const lastDate = lastDay ? fromDateOnly(lastDay) : undefined;

    const selectedDays = days.filter((day) => selection[day]);
    const restrictedDates = selectedDays.filter((day) => isRestricted(selection[day])).map(fromDateOnly);
    // A restricted day is always shown, so it never hides behind a closed toggle.
    const showParts = refine || restrictedDates.length > 0;

    const setDay = (date: string, flags: DayPartFlags) =>
        setSelection((current) => ({ ...current, [date]: flags }));

    // The calendar gives back the full list of selected dates: new ones start as whole days,
    // the ones kept keep their parts.
    const handleCalendarSelect = (dates: Date[] | undefined) => {
        const kept = new Set((dates ?? []).map(toDateOnly));
        setSelection((current) => {
            const next: Record<string, DayPartFlags> = {};
            for (const date of kept) next[date] = current[date] ?? DayPart.WholeDay;
            return next;
        });
    };

    const togglePart = (date: string, part: DayPartFlags) => {
        const current = selection[date];
        // From "whole day", picking a part means "only this part".
        if (current === DayPart.WholeDay) return setDay(date, part);

        const next = current ^ part;
        // A day cannot end up with no part: it is unselected in the calendar for that.
        if (next !== 0) setDay(date, next);
    };

    const submit = () =>
        onSubmit(selectedDays.map((day) => ({ date: day, dayParts: selection[day] })));

    return (
        <div className="space-y-4">
            {firstDate && lastDate && (
                <div className="flex justify-center rounded-lg border">
                    <Calendar
                        mode="multiple"
                        selected={selectedDays.map(fromDateOnly)}
                        onSelect={handleCalendarSelect}
                        locale={dateLocale}
                        // Everything outside the days that can be chosen is greyed out.
                        disabled={(date) => {
                            const day = toDateOnly(date);
                            return day < firstDay || day > lastDay || proposal.excludedDays.includes(day);
                        }}
                        defaultMonth={firstDate}
                        startMonth={firstDate}
                        endMonth={lastDate}
                        // Two months at once when the days span several, so the next one is not missed.
                        numberOfMonths={differenceInCalendarMonths(lastDate, firstDate) > 0 ? 2 : 1}
                        showOutsideDays={false}
                        modifiers={{ restricted: restrictedDates }}
                        modifiersClassNames={{
                            restricted: "[&>button]:ring-2 [&>button]:ring-inset [&>button]:ring-amber-500",
                        }}
                    />
                </div>
            )}

            {selectedDays.length > 0 && !showParts && (
                <button
                    type="button"
                    onClick={() => setRefine(true)}
                    className="cursor-pointer text-sm text-muted-foreground underline-offset-4 hover:underline"
                >
                    {getTranslation("proposal.availability_refine_toggle")}
                </button>
            )}

            {selectedDays.length > 0 && showParts && (
                <div className="space-y-2">
                    <p className="text-sm text-muted-foreground">{getTranslation("proposal.availability_refine")}</p>
                    <div className="grid grid-cols-1 md:grid-cols-2 gap-2">
                        {selectedDays.map((day) => {
                            const flags = selection[day];
                            return (
                                <div key={day} className="rounded-lg border p-2">
                                    <div className="flex items-center gap-2 text-sm">
                                        <span className="font-medium capitalize">{formatDayWithWeekday(day)}</span>
                                        {!isRestricted(flags) && (
                                            <span className="ml-auto text-xs text-muted-foreground">
                                                {getTranslation("proposal.part_whole_day")}
                                            </span>
                                        )}
                                    </div>
                                    <div className="mt-2 flex flex-wrap gap-1">
                                        {PARTS.map((part) => (
                                            <Button
                                                key={part.flag}
                                                type="button"
                                                size="sm"
                                                // All three highlighted would mean "whole day": nothing is restricted yet.
                                                variant={isRestricted(flags) && flags & part.flag ? "default" : "outline"}
                                                className="h-7 px-2 text-xs"
                                                onClick={() => togglePart(day, part.flag)}
                                            >
                                                {getTranslation(part.label)}
                                            </Button>
                                        ))}
                                        {isRestricted(flags) && (
                                            <Button
                                                type="button"
                                                size="sm"
                                                variant="ghost"
                                                className="h-7 px-2 text-xs"
                                                onClick={() => setDay(day, DayPart.WholeDay)}
                                            >
                                                {getTranslation("proposal.part_whole_day")}
                                            </Button>
                                        )}
                                    </div>
                                </div>
                            );
                        })}
                    </div>
                </div>
            )}

            <div className="flex flex-wrap items-center justify-between gap-3 border-t pt-4">
                <p className="flex items-center gap-2 text-sm text-muted-foreground">
                    {selectedDays.length > 0 && <CircleCheck className="h-4 w-4 text-primary" />}
                    {selectedDays.length === 0
                        ? getTranslation("proposal.availability_none_hint")
                        : getTranslation("proposal.availability_selected", { count: selectedDays.length })}
                </p>
                <Button type="button" disabled={isSaving} onClick={submit} className="cursor-pointer">
                    {isSaving ? getTranslation("proposal.availability_saving") : getTranslation("proposal.availability_save")}
                </Button>
            </div>
        </div>
    );
}

interface QuickChoiceProps {
    icon: React.ReactNode;
    title: string;
    hint: string;
    disabled: boolean;
    onClick: () => void;
}

/** A big, friendly choice: one tap answers. */
function QuickChoice({ icon, title, hint, disabled, onClick }: QuickChoiceProps) {
    return (
        <Button
            type="button"
            variant="outline"
            disabled={disabled}
            onClick={onClick}
            className="h-auto w-full cursor-pointer justify-start gap-3 px-4 py-3 text-left"
        >
            <span className="text-muted-foreground">{icon}</span>
            <span className="flex flex-col">
                <span className="text-base font-medium">{title}</span>
                <span className="text-xs font-normal text-muted-foreground">{hint}</span>
            </span>
        </Button>
    );
}
