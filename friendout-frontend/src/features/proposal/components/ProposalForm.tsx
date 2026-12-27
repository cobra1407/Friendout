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
import { CalendarDays, CalendarIcon, Plus, Upload, X } from "lucide-react";
import { toast } from "sonner";

import EnhancedLocationInput from "@/components/EnhancedLocationInput";
import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import { Card, CardContent } from "@/components/ui/card";
import { FieldError } from "@/components/ui/FieldError";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Modal, ModalHeader, ModalTitle } from "@/components/ui/modal";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { Textarea } from "@/components/ui/textarea";
import type { Localisation } from "@/features/localisation/types/localisation.type";
import { ProposalPreview } from "@/features/proposal/components/ProposalPreview";
import { useCreateProposal, useUpdateProposal } from "@/features/proposal/hooks/useProposals";
import type { Proposal } from "@/features/proposal/types/proposal.type";
import { getProposalErrorMessage } from "@/features/proposal/utils/proposalErrors";
import { PROPOSAL_LIMITS } from "@/features/proposal/utils/proposalLimits";
import { defaultResponseDeadline, eachDay, fromDateOnly, latestResponseDeadline, toDateOnly } from "@/features/proposal/utils/proposalDates";
import { getLang, getTranslation } from "@/i18n";
import { getLocalisationDisplayText } from "@/lib/maps";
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

// Creating goes one step at a time; editing shows everything at once, to change a single thing quickly.
const STEP_LABELS = ["proposal.step_idea", "proposal.step_dates", "proposal.step_details", "proposal.step_confirm"];
/** The fields checked before leaving each step. */
const STEP_FIELDS: FieldName[][] = [["title"], ["days"], ["link"], ["deadline"]];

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
    // Nothing is ticked for a new proposal: the days must be the organizer's own choice.
    const [selectedDays, setSelectedDays] = useState<Date[]>(() => (edited ? savedDaysOf(edited) : []));
    // An edited proposal opens on its first day still to come.
    const [month, setMonth] = useState<Date>(() => (edited ? savedDaysOf(edited).find((d) => d >= today) : undefined) ?? today);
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
    const [showYear, setShowYear] = useState(false);

    const wizard = !edited;
    const [step, setStep] = useState(0);
    const isLastStep = step === STEP_LABELS.length - 1;
    // Steps are hidden rather than removed, so what was typed in them stays as it was.
    const hiddenUnless = (target: number) => (wizard && step !== target ? "hidden" : "");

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
        setMonth(days[0]);
        clearError("days");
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
            found.days = getTranslation("proposal.error_no_day");
        } else if (differenceInCalendarDays(to, from) + 1 > PROPOSAL_LIMITS.maxWindowDays) {
            found.days = getTranslation("proposal.error_window_too_long");
        }

        if (pickedDeadline && differenceInCalendarDays(pickedDeadline, today) > PROPOSAL_LIMITS.maxDeadlineDays) {
            found.deadline = getTranslation("proposal.error_deadline_too_far");
        }
        if (pickedDeadline && from && pickedDeadline > latestResponseDeadline(new Date(), from)) {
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

        // "Next" only checks what is on screen.
        if (wizard && !isLastStep) {
            const onThisStep: Errors = Object.fromEntries(
                STEP_FIELDS[step].filter((field) => found[field]).map((field) => [field, found[field]]));
            setErrors(onThisStep);
            if (Object.keys(onThisStep).length === 0) setStep(step + 1);
            return;
        }

        setErrors(found);
        // An error in a hidden field would otherwise block the submit without a visible reason.
        if (wizard) {
            const firstInError = STEP_FIELDS.findIndex((fields) => fields.some((field) => found[field]));
            if (firstInError >= 0) setStep(firstInError);
        } else if (found.deadline || found.link) {
            setShowDetails(true);
        }
        if (Object.keys(found).length > 0 || !from || !to) return;

        const savedDeadlineNoLongerFits = edited !== undefined && savedDeadline !== undefined
            && (savedDeadline > endOfDay(to)
                || (toDateOnly(from) !== edited.windowStart && savedDeadline > latestResponseDeadline(new Date(), from)));

        const payload = {
            title,
            description,
            windowStart: toDateOnly(from),
            windowEnd: toDateOnly(to),
            excludedDays: excludedDays.map(toDateOnly),
            // The chosen day counts until its end. The default one is also sent when it applies, as
            // only the browser can compute it in the organizer's time zone.
            responseDeadline: pickedDeadline
                ? endOfDay(pickedDeadline)
                : !edited || savedDeadlineNoLongerFits ? defaultResponseDeadline(new Date(), from, to) : undefined,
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
                    <form onSubmit={handleSubmit} noValidate={wizard} className="space-y-6">
                        {wizard && (
                            <div className="space-y-2">
                                <p className="text-sm text-muted-foreground" aria-live="polite">
                                    {getTranslation("proposal.step_count", { current: step + 1, total: STEP_LABELS.length })}
                                    {" · "}
                                    <span className="font-medium text-foreground">{getTranslation(STEP_LABELS[step])}</span>
                                </p>
                                <div className="flex gap-1.5" aria-hidden="true">
                                    {STEP_LABELS.map((label, index) => (
                                        <span key={label} className={`h-1.5 flex-1 rounded-full ${index <= step ? "bg-primary" : "bg-muted"}`} />
                                    ))}
                                </div>
                            </div>
                        )}

                        <div className={`space-y-2 ${hiddenUnless(0)}`}>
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

                        <div className={`space-y-2 ${hiddenUnless(1)}`}>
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
                                    onClick={() => { setSelectedDays([]); clearError("days"); }}
                                >
                                    {getTranslation("proposal.form_clear_days")}
                                </Button>
                            </div>

                            <div className={`flex justify-center rounded-lg border ${errors.days ? "border-destructive" : ""}`}>
                                <Calendar
                                    mode="multiple"
                                    selected={selectedDays}
                                    // One tap ticks or unticks that day only; whole periods have their buttons above.
                                    onSelect={(days) => { setSelectedDays(days ?? []); clearError("days"); }}
                                    numberOfMonths={2}
                                    month={month}
                                    onMonthChange={setMonth}
                                    locale={dateLocale}
                                    disabled={(d) => d < today}
                                    startMonth={startOfMonth(from && from < today ? from : today)}
                                    showOutsideDays={false}
                                />
                            </div>

                            <Button
                                type="button"
                                variant="outline"
                                className="w-full cursor-pointer"
                                onClick={() => setShowYear(true)}
                            >
                                <CalendarDays className="mr-2 h-4 w-4" />
                                {getTranslation("proposal.year_view_button")}
                            </Button>

                            <p className="text-xs text-muted-foreground">
                                {from && to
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

                        {!wizard && (
                            <Button type="submit" className="w-full h-11 text-base cursor-pointer" disabled={isSaving}>
                                {getTranslation(isSaving ? "proposal.form_saving" : "proposal.form_save")}
                            </Button>
                        )}

                        {wizard && isLastStep && from && to && (
                            <ProposalPreview
                                title={title}
                                description={description}
                                images={previews}
                                days={sortedDays}
                                place={localisation ? getLocalisationDisplayText(localisation) : null}
                                // Without a picked deadline the default one applies.
                                deadline={pickedDeadline ?? defaultResponseDeadline(new Date(), from, to)}
                            />
                        )}

                        <div className={wizard && step < 2 ? "hidden" : ""}>
                            {!wizard && (
                                <button
                                    type="button"
                                    onClick={() => setShowDetails((open) => !open)}
                                    className="flex cursor-pointer items-center gap-1 text-sm text-muted-foreground hover:text-foreground"
                                >
                                    <Plus className={`h-4 w-4 transition-transform ${showDetails ? "rotate-45" : ""}`} />
                                    {showDetails ? getTranslation("proposal.form_less") : getTranslation("proposal.form_more")}
                                </button>
                            )}

                            {(wizard || showDetails) && (
                                <div className={`space-y-5 ${wizard ? "" : "mt-4"}`}>
                                    <div className={`space-y-1 ${hiddenUnless(2)}`}>
                                        <Label htmlFor="proposal-description">{getTranslation("proposal.form_description_label")}</Label>
                                        <Textarea
                                            id="proposal-description"
                                            value={description}
                                            onChange={(e) => setDescription(e.target.value)}
                                            rows={3}
                                            placeholder={getTranslation("proposal.form_description_placeholder")}
                                        />
                                    </div>

                                    <div className={hiddenUnless(2)}>
                                        <EnhancedLocationInput value={localisation} onChange={setLocalisation} />
                                    </div>

                                    <div className={`space-y-1 ${hiddenUnless(2)}`}>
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

                                    <div className={`space-y-2 ${hiddenUnless(2)}`}>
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

                                    <div className={`space-y-1 ${hiddenUnless(3)}`}>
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
                                                        disabled={(d) => d < today
                                                            || d > addDays(today, PROPOSAL_LIMITS.maxDeadlineDays)
                                                            || (!!from && d > latestResponseDeadline(new Date(), from))}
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
                                                {getTranslation("proposal.form_deadline_hint")}
                                            </p>
                                        )}
                                        <FieldError message={errors.deadline} />
                                    </div>
                                </div>
                            )}
                        </div>

                        {wizard && (
                            <div className="flex gap-2">
                                {step > 0 && (
                                    <Button
                                        type="button"
                                        variant="outline"
                                        className="h-11 cursor-pointer text-base"
                                        disabled={isSaving}
                                        onClick={() => setStep(step - 1)}
                                    >
                                        {getTranslation("proposal.step_previous")}
                                    </Button>
                                )}
                                <Button
                                    type="submit"
                                    className="h-11 flex-1 cursor-pointer text-base"
                                    disabled={isSaving}
                                    // A double click on "Next" must not publish from the last step.
                                    onClick={(event) => { if (event.detail > 1) event.preventDefault(); }}
                                >
                                    {!isLastStep
                                        ? getTranslation("proposal.step_next")
                                        : getTranslation(isSaving ? "proposal.form_submitting" : "proposal.form_submit")}
                                </Button>
                            </div>
                        )}
                    </form>
                </CardContent>
            </Card>

            {/* Outside the form: the close button of the modal would otherwise submit it. */}
            <Modal open={showYear} onClose={() => setShowYear(false)} className="flex max-h-[90dvh] flex-col sm:max-w-3xl">
                <ModalHeader>
                    <ModalTitle>{getTranslation("proposal.year_view_title")}</ModalTitle>
                </ModalHeader>

                <div className="min-h-0 flex-1 overflow-y-auto">
                    <Calendar
                        mode="multiple"
                        selected={selectedDays}
                        onSelect={(days) => { setSelectedDays(days ?? []); clearError("days"); }}
                        defaultMonth={from && from < today ? from : today}
                        numberOfMonths={12}
                        hideNavigation
                        locale={dateLocale}
                        disabled={(d) => d < today}
                        showOutsideDays={false}
                        className="mx-auto p-0"
                        classNames={{
                            months: "grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-3",
                            month: "flex w-56 flex-col gap-2",
                        }}
                    />
                </div>

                {/* A year on screen invites far apart days: say at once when they are too far apart. */}
                {from && to && differenceInCalendarDays(to, from) + 1 > PROPOSAL_LIMITS.maxWindowDays && (
                    <FieldError message={getTranslation("proposal.error_window_too_long")} />
                )}

                <Button type="button" className="w-full cursor-pointer" onClick={() => setShowYear(false)}>
                    {getTranslation("proposal.year_view_done")}
                </Button>
            </Modal>
        </div>
    );
}
