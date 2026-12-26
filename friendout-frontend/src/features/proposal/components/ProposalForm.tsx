import { useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router";
import {
    addDays,
    addMonths,
    differenceInCalendarDays,
    eachDayOfInterval,
    endOfDay,
    endOfMonth,
    format,
    isSameDay,
    startOfDay,
    startOfMonth,
} from "date-fns";
import { enUS, fr } from "date-fns/locale";
import { CalendarIcon, Plus, Upload, X } from "lucide-react";
import { toast } from "sonner";

import EnhancedLocationInput from "@/components/EnhancedLocationInput";
import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import { Card, CardContent } from "@/components/ui/card";
import { FieldError } from "@/components/ui/FieldError";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { Textarea } from "@/components/ui/textarea";
import type { Localisation } from "@/features/localisation/types/localisation.type";
import { useCreateProposal, useUpdateProposal } from "@/features/proposal/hooks/useProposals";
import type { Proposal } from "@/features/proposal/types/proposal.type";
import { getProposalErrorMessage } from "@/features/proposal/utils/proposalErrors";
import { PROPOSAL_LIMITS } from "@/features/proposal/utils/proposalLimits";
import { eachDay, fromDateOnly, toDateOnly } from "@/features/proposal/utils/proposalDates";
import { getLang, getTranslation } from "@/i18n";
import { resolveMediaUrl } from "@/lib/media";

type QuickPeriod = "next7" | "next14" | "month" | "nextMonth";
type FieldName = "title" | "days" | "deadline" | "link";
type Errors = Partial<Record<FieldName, string>>;

const PERIOD_LABELS: Record<QuickPeriod, string> = {
    next7: "proposal.period_next7",
    next14: "proposal.period_next14",
    month: "proposal.period_month",
    nextMonth: "proposal.period_next_month",
};

/** Every day a quick choice stands for. The user then adds or removes days one by one. */
const daysOf = (choice: QuickPeriod, today: Date): Date[] => {
    switch (choice) {
        case "next7": return eachDayOfInterval({ start: today, end: addDays(today, 6) });
        case "next14": return eachDayOfInterval({ start: today, end: addDays(today, 13) });
        case "month": return eachDayOfInterval({ start: today, end: endOfMonth(today) });
        case "nextMonth": {
            const first = startOfMonth(addMonths(today, 1));
            return eachDayOfInterval({ start: first, end: endOfMonth(first) });
        }
    }
};

/** The days a saved proposal stands for: its window without the excluded days. */
const savedDaysOf = (proposal: Proposal): Date[] =>
    eachDay(proposal.windowStart, proposal.windowEnd)
        .filter((day) => !proposal.excludedDays.includes(day))
        .map(fromDateOnly);

interface ProposalFormProps {
    /** Given to edit this proposal; without it the form creates one. */
    proposal?: Proposal;
}

export default function ProposalForm({ proposal: edited }: ProposalFormProps) {
    const navigate = useNavigate();
    const createProposal = useCreateProposal();
    const updateProposal = useUpdateProposal(edited?.id ?? "");
    const isSaving = createProposal.isPending || updateProposal.isPending;
    // Resolved on every render so it follows the language saved in the preferences.
    const dateLocale = getLang() === "fr" ? fr : enUS;
    const today = startOfDay(new Date());

    // "This month" makes no sense in the last days of the month.
    const monthIsUsable = differenceInCalendarDays(endOfMonth(today), today) + 1 >= 7;
    const quickPeriods: QuickPeriod[] = ["next7", "next14", ...(monthIsUsable ? (["month"] as const) : []), "nextMonth"];

    const [title, setTitle] = useState(edited?.title ?? "");
    const [selectedDays, setSelectedDays] = useState<Date[]>(() =>
        edited ? savedDaysOf(edited) : daysOf(monthIsUsable ? "month" : "next14", today));
    // An edited proposal opens on its first day still to come.
    const [month, setMonth] = useState<Date>(() => (edited ? savedDaysOf(edited).find((d) => d >= today) : undefined) ?? today);
    // First day of a period being chosen: the next tap on a day completes the period.
    const [anchor, setAnchor] = useState<Date | null>(null);
    const [showDetails, setShowDetails] = useState(!!edited);
    const [description, setDescription] = useState(edited?.description ?? "");
    const savedDeadline = edited ? new Date(edited.responseDeadline) : undefined;
    // Only a deadline picked here is sent: without one the API keeps the saved one.
    const [pickedDeadline, setDeadline] = useState<Date | undefined>();
    const deadline = pickedDeadline ?? savedDeadline;
    const [linkUrl, setLinkUrl] = useState(edited?.linkUrl ?? "");
    const [localisation, setLocalisation] = useState<Localisation | null>(edited?.localisation ?? null);
    const [images, setImages] = useState<File[]>([]);
    const [removedImageIds, setRemovedImageIds] = useState<string[]>([]);
    const keptImages = (edited?.images ?? []).filter((image) => !removedImageIds.includes(image.id));
    const imageCount = keptImages.length + images.length;
    const [errors, setErrors] = useState<Errors>({});

    // The window runs from the first to the last chosen day; the days in between that were not
    // chosen are the excluded ones. This is what the API stores.
    const sortedDays = useMemo(() => [...selectedDays].sort((a, b) => a.getTime() - b.getTime()), [selectedDays]);
    const from = sortedDays[0];
    const to = sortedDays[sortedDays.length - 1];
    const excludedDays = useMemo(
        () => from && to
            ? eachDayOfInterval({ start: from, end: to }).filter((day) => !sortedDays.some((d) => isSameDay(d, day)))
            : [],
        [from, to, sortedDays],
    );

    // Object URLs for the previews, released when the list changes or the form closes.
    const previews = useMemo(() => images.map((file) => URL.createObjectURL(file)), [images]);
    useEffect(() => () => previews.forEach((url) => URL.revokeObjectURL(url)), [previews]);

    // Removing a day also removes the availabilities people gave on it: worth saying before saving.
    const hasRemovedDays = !!edited && savedDaysOf(edited).some((day) => !sortedDays.some((d) => isSameDay(d, day)));

    const clearError = (field: FieldName) => setErrors((current) => ({ ...current, [field]: undefined }));
    const formatDay = (date: Date) => format(date, "PPP", { locale: dateLocale });

    const pickQuickPeriod = (choice: QuickPeriod) => {
        const days = daysOf(choice, today);
        setSelectedDays(days);
        setAnchor(null);
        setMonth(days[0]);
        clearError("days");
    };

    // One calendar for both gestures:
    // - tap a day that is not selected, then another day: the whole period between them is selected;
    // - tap a selected day: it is removed ("all week except Tuesday").
    const handleDayClick = (day: Date) => {
        clearError("days");

        if (anchor) {
            setAnchor(null);
            // Tapping the first day again cancels the period and keeps that single day.
            if (isSameDay(anchor, day)) return;

            const [start, end] = anchor < day ? [anchor, day] : [day, anchor];
            const period = eachDayOfInterval({ start, end }).filter((d) => d >= today);
            setSelectedDays((current) => [...current, ...period.filter((d) => !current.some((c) => isSameDay(c, d)))]);
            return;
        }

        if (selectedDays.some((d) => isSameDay(d, day))) {
            setSelectedDays((current) => current.filter((d) => !isSameDay(d, day)));
            return;
        }

        setSelectedDays((current) => [...current, day]);
        setAnchor(day);
    };

    const addImages = (event: React.ChangeEvent<HTMLInputElement>) => {
        const picked = Array.from(event.target.files ?? []);
        event.target.value = "";
        if (picked.length === 0) return;

        if (imageCount + picked.length > PROPOSAL_LIMITS.maxImages) {
            toast.error(getTranslation("proposal.error_too_many_images"));
        }
        setImages((current) => [...current, ...picked].slice(0, PROPOSAL_LIMITS.maxImages - keptImages.length));
    };

    const validate = (): Errors => {
        const found: Errors = {};

        if (title.trim().length === 0) found.title = getTranslation("proposal.error_title_invalid");

        if (!from || !to) {
            found.days = getTranslation("proposal.error_window_invalid");
        } else if (differenceInCalendarDays(to, from) + 1 > PROPOSAL_LIMITS.maxWindowDays) {
            found.days = getTranslation("proposal.error_window_too_long");
        }

        if (pickedDeadline && differenceInCalendarDays(pickedDeadline, today) > PROPOSAL_LIMITS.maxDeadlineDays) {
            found.deadline = getTranslation("proposal.error_deadline_too_far");
        }
        if (pickedDeadline && to && pickedDeadline > endOfDay(to)) {
            found.deadline = getTranslation("proposal.error_deadline_after_window");
        }

        if (linkUrl.trim() && !/^https?:\/\//i.test(linkUrl.trim())) {
            found.link = getTranslation("proposal.error_link_protocol");
        }

        return found;
    };

    const handleSubmit = async (event: React.FormEvent) => {
        event.preventDefault();

        const found = validate();
        setErrors(found);
        // An error in a hidden field would otherwise block the submit without a visible reason.
        if (found.deadline || found.link) setShowDetails(true);
        if (Object.keys(found).length > 0 || !from || !to) return;

        const payload = {
            title,
            description,
            windowStart: toDateOnly(from),
            windowEnd: toDateOnly(to),
            excludedDays: excludedDays.map(toDateOnly),
            // The chosen day counts until its end.
            responseDeadline: pickedDeadline ? endOfDay(pickedDeadline) : undefined,
            linkUrl,
            localisation,
            images,
        };

        try {
            if (edited) {
                await updateProposal.mutateAsync({ ...payload, removedImageIds });
                toast.success(getTranslation("proposal.updated"));
                navigate(`/proposals/${edited.id}`, { replace: true });
            } else {
                const created = await createProposal.mutateAsync(payload);
                navigate(`/proposals/${created.id}`);
            }
        } catch (error) {
            toast.error(getProposalErrorMessage(error));
        }
    };

    const errorStyle = (field: FieldName) => (errors[field] ? "border-destructive focus-visible:ring-destructive" : "");

    return (
        <div className="max-w-xl mx-auto w-full">
            <Card>
                <CardContent className="pt-6">
                    <form onSubmit={handleSubmit} className="space-y-6">
                        <div className="space-y-2">
                            <h2 className="text-xl font-semibold">{getTranslation("proposal.form_question")}</h2>
                            <Input
                                autoFocus
                                value={title}
                                onChange={(e) => { setTitle(e.target.value); clearError("title"); }}
                                placeholder={getTranslation("proposal.form_title_placeholder")}
                                aria-label={getTranslation("proposal.form_title_label")}
                                aria-invalid={!!errors.title}
                                className={`h-11 text-base ${errorStyle("title")}`}
                            />
                            <FieldError message={errors.title} />
                        </div>

                        <div className="space-y-2">
                            <Label className="text-muted-foreground">{getTranslation("proposal.form_when")}</Label>
                            <div className="flex flex-wrap gap-2">
                                {quickPeriods.map((choice) => (
                                    <Button
                                        key={choice}
                                        type="button"
                                        size="sm"
                                        variant="outline"
                                        className="rounded-full cursor-pointer"
                                        onClick={() => pickQuickPeriod(choice)}
                                    >
                                        {getTranslation(PERIOD_LABELS[choice])}
                                    </Button>
                                ))}
                                <Button
                                    type="button"
                                    size="sm"
                                    variant="ghost"
                                    className="rounded-full cursor-pointer"
                                    onClick={() => { setSelectedDays([]); setAnchor(null); clearError("days"); }}
                                >
                                    {getTranslation("proposal.form_clear_days")}
                                </Button>
                            </div>

                            <div className={`flex justify-center rounded-lg border ${errors.days ? "border-destructive" : ""}`}>
                                <Calendar
                                    mode="multiple"
                                    selected={selectedDays}
                                    // The taps are handled by onDayClick (periods and removals). onSelect must still be
                                    // defined: without it DayPicker keeps its own internal selection and ignores `selected`.
                                    onSelect={() => {}}
                                    onDayClick={handleDayClick}
                                    modifiers={{ anchor: anchor ? [anchor] : [] }}
                                    modifiersClassNames={{ anchor: "[&>button]:ring-2 [&>button]:ring-inset [&>button]:ring-primary" }}
                                    month={month}
                                    onMonthChange={setMonth}
                                    locale={dateLocale}
                                    disabled={(d) => d < today}
                                    startMonth={startOfMonth(from && from < today ? from : today)}
                                    showOutsideDays={false}
                                />
                            </div>

                            <p className="text-xs text-muted-foreground">
                                {anchor
                                    ? getTranslation("proposal.form_days_anchor")
                                    : from && to
                                    ? getTranslation("proposal.form_days_summary", {
                                        count: sortedDays.length,
                                        start: formatDay(from),
                                        end: formatDay(to),
                                    })
                                    : getTranslation("proposal.form_days_hint")}
                            </p>
                            {hasRemovedDays && (
                                <p className="text-xs text-orange-700 dark:text-orange-400">
                                    {getTranslation("proposal.form_days_removed")}
                                </p>
                            )}
                            <FieldError message={errors.days} />
                        </div>

                        <Button type="submit" className="w-full h-11 text-base cursor-pointer" disabled={isSaving}>
                            {edited
                                ? getTranslation(isSaving ? "proposal.form_saving" : "proposal.form_save")
                                : getTranslation(isSaving ? "proposal.form_submitting" : "proposal.form_submit")}
                        </Button>

                        <div>
                            <button
                                type="button"
                                onClick={() => setShowDetails((open) => !open)}
                                className="flex cursor-pointer items-center gap-1 text-sm text-muted-foreground hover:text-foreground"
                            >
                                <Plus className={`h-4 w-4 transition-transform ${showDetails ? "rotate-45" : ""}`} />
                                {showDetails ? getTranslation("proposal.form_less") : getTranslation("proposal.form_more")}
                            </button>

                            {showDetails && (
                                <div className="mt-4 space-y-5">
                                    <div className="space-y-1">
                                        <Label htmlFor="proposal-description">{getTranslation("proposal.form_description_label")}</Label>
                                        <Textarea
                                            id="proposal-description"
                                            value={description}
                                            onChange={(e) => setDescription(e.target.value)}
                                            rows={3}
                                            placeholder={getTranslation("proposal.form_description_placeholder")}
                                        />
                                    </div>

                                    <EnhancedLocationInput value={localisation} onChange={setLocalisation} />

                                    <div className="space-y-1">
                                        <Label htmlFor="proposal-link">{getTranslation("proposal.form_link_label")}</Label>
                                        <Input
                                            id="proposal-link"
                                            type="url"
                                            value={linkUrl}
                                            onChange={(e) => { setLinkUrl(e.target.value); clearError("link"); }}
                                            placeholder="https://"
                                            aria-invalid={!!errors.link}
                                            className={errorStyle("link")}
                                        />
                                        <FieldError message={errors.link} />
                                    </div>

                                    <div className="space-y-2">
                                        <Label>{getTranslation("proposal.form_images_label", { max: PROPOSAL_LIMITS.maxImages })}</Label>
                                        <div className="grid grid-cols-3 gap-2">
                                            {keptImages.map((image, index) => (
                                                <div key={image.id} className="relative">
                                                    <img src={resolveMediaUrl(image.url)} alt="" className="w-full h-24 object-cover rounded-lg" />
                                                    {index === 0 && (
                                                        <span className="absolute bottom-1 left-1 rounded bg-background/80 px-1.5 py-0.5 text-xs">
                                                            {getTranslation("proposal.form_image_cover")}
                                                        </span>
                                                    )}
                                                    <Button
                                                        type="button"
                                                        variant="destructive"
                                                        size="sm"
                                                        className="absolute top-1 right-1 h-6 w-6 p-0"
                                                        onClick={() => setRemovedImageIds((current) => [...current, image.id])}
                                                        aria-label={getTranslation("proposal.form_image_remove")}
                                                    >
                                                        <X className="w-3 h-3" />
                                                    </Button>
                                                </div>
                                            ))}

                                            {previews.map((url, index) => (
                                                <div key={url} className="relative">
                                                    <img src={url} alt="" className="w-full h-24 object-cover rounded-lg" />
                                                    {keptImages.length === 0 && index === 0 && (
                                                        <span className="absolute bottom-1 left-1 rounded bg-background/80 px-1.5 py-0.5 text-xs">
                                                            {getTranslation("proposal.form_image_cover")}
                                                        </span>
                                                    )}
                                                    <Button
                                                        type="button"
                                                        variant="destructive"
                                                        size="sm"
                                                        className="absolute top-1 right-1 h-6 w-6 p-0"
                                                        onClick={() => setImages((current) => current.filter((_, i) => i !== index))}
                                                        aria-label={getTranslation("proposal.form_image_remove")}
                                                    >
                                                        <X className="w-3 h-3" />
                                                    </Button>
                                                </div>
                                            ))}

                                            {imageCount < PROPOSAL_LIMITS.maxImages && (
                                                <label className="flex h-24 cursor-pointer flex-col items-center justify-center gap-1 rounded-lg border-2 border-dashed border-muted-foreground/30 text-xs text-muted-foreground hover:bg-muted/50">
                                                    <Upload className="w-5 h-5" />
                                                    {getTranslation("proposal.form_images_add")}
                                                    <input type="file" accept="image/*" multiple className="hidden" onChange={addImages} />
                                                </label>
                                            )}
                                        </div>
                                    </div>

                                    <div className="space-y-1">
                                        <Label>{getTranslation("proposal.form_deadline_label")}</Label>
                                        <div className="flex gap-2">
                                            <Popover>
                                                <PopoverTrigger asChild>
                                                    <Button
                                                        type="button"
                                                        variant="outline"
                                                        className={`flex-1 justify-start text-left font-normal ${errorStyle("deadline")}`}
                                                    >
                                                        <CalendarIcon className="mr-2 h-4 w-4 shrink-0" />
                                                        {deadline ? formatDay(deadline) : (
                                                            <span className="text-muted-foreground">
                                                                {getTranslation("proposal.form_deadline_placeholder")}
                                                            </span>
                                                        )}
                                                    </Button>
                                                </PopoverTrigger>
                                                <PopoverContent className="w-auto p-0" align="start">
                                                    <Calendar
                                                        mode="single"
                                                        selected={deadline}
                                                        onSelect={(value) => { setDeadline(value); clearError("deadline"); }}
                                                        locale={dateLocale}
                                                        disabled={(d) => d < today || d > addDays(today, PROPOSAL_LIMITS.maxDeadlineDays)}
                                                    />
                                                </PopoverContent>
                                            </Popover>
                                            {/* When editing, this goes back to the saved deadline. */}
                                            {pickedDeadline && (
                                                <Button type="button" variant="ghost" size="icon" onClick={() => setDeadline(undefined)}>
                                                    <X className="w-4 h-4" />
                                                </Button>
                                            )}
                                        </div>
                                        {!edited && (
                                            <p className="text-xs text-muted-foreground">
                                                {getTranslation("proposal.form_deadline_hint", { days: PROPOSAL_LIMITS.defaultDeadlineDays })}
                                            </p>
                                        )}
                                        <FieldError message={errors.deadline} />
                                    </div>
                                </div>
                            )}
                        </div>
                    </form>
                </CardContent>
            </Card>
        </div>
    );
}
