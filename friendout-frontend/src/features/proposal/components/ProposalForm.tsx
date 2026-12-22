import { useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router";
import { addDays, addMonths, differenceInCalendarDays, endOfDay, endOfMonth, format, startOfDay, startOfMonth } from "date-fns";
import { enUS, fr } from "date-fns/locale";
import type { DateRange } from "react-day-picker";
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
import { useCreateProposal } from "@/features/proposal/hooks/useProposals";
import { getProposalErrorMessage } from "@/features/proposal/utils/proposalErrors";
import { PROPOSAL_LIMITS } from "@/features/proposal/utils/proposalLimits";
import { toDateOnly } from "@/features/proposal/utils/proposalDates";
import { getLang, getTranslation } from "@/i18n";

type PeriodChoice = "next7" | "next14" | "month" | "nextMonth" | "custom";
type FieldName = "title" | "window" | "deadline" | "link";
type Errors = Partial<Record<FieldName, string>>;

const PERIOD_LABELS: Record<PeriodChoice, string> = {
    next7: "proposal.period_next7",
    next14: "proposal.period_next14",
    month: "proposal.period_month",
    nextMonth: "proposal.period_next_month",
    custom: "proposal.period_custom",
};

/** The window of days a quick choice stands for ("custom" is chosen by hand). */
const windowOf = (choice: PeriodChoice, today: Date): DateRange | undefined => {
    switch (choice) {
        case "next7": return { from: today, to: addDays(today, 6) };
        case "next14": return { from: today, to: addDays(today, 13) };
        case "month": return { from: today, to: endOfMonth(today) };
        case "nextMonth": {
            const first = startOfMonth(addMonths(today, 1));
            return { from: first, to: endOfMonth(first) };
        }
        default: return undefined;
    }
};

export default function ProposalForm() {
    const navigate = useNavigate();
    const createProposal = useCreateProposal();
    // Resolved on every render so it follows the language saved in the preferences.
    const dateLocale = getLang() === "fr" ? fr : enUS;
    const today = startOfDay(new Date());

    // "This month" makes no sense in the last days of the month.
    const monthIsUsable = differenceInCalendarDays(endOfMonth(today), today) + 1 >= 7;
    const choices: PeriodChoice[] = [
        "next7", "next14", ...(monthIsUsable ? (["month"] as const) : []), "nextMonth", "custom",
    ];

    const [title, setTitle] = useState("");
    const [period, setPeriod] = useState<PeriodChoice>(monthIsUsable ? "month" : "next14");
    const [customRange, setCustomRange] = useState<DateRange | undefined>();
    const [showDetails, setShowDetails] = useState(false);
    const [description, setDescription] = useState("");
    const [deadline, setDeadline] = useState<Date | undefined>();
    const [linkUrl, setLinkUrl] = useState("");
    const [localisation, setLocalisation] = useState<Localisation | null>(null);
    const [images, setImages] = useState<File[]>([]);
    const [errors, setErrors] = useState<Errors>({});

    const range = period === "custom" ? customRange : windowOf(period, today);

    // Object URLs for the previews, released when the list changes or the form closes.
    const previews = useMemo(() => images.map((file) => URL.createObjectURL(file)), [images]);
    useEffect(() => () => previews.forEach((url) => URL.revokeObjectURL(url)), [previews]);

    const clearError = (field: FieldName) => setErrors((current) => ({ ...current, [field]: undefined }));
    const formatDay = (date: Date) => format(date, "PPP", { locale: dateLocale });

    const addImages = (event: React.ChangeEvent<HTMLInputElement>) => {
        const picked = Array.from(event.target.files ?? []);
        event.target.value = "";
        if (picked.length === 0) return;

        if (images.length + picked.length > PROPOSAL_LIMITS.maxImages) {
            toast.error(getTranslation("proposal.error_too_many_images"));
        }
        setImages((current) => [...current, ...picked].slice(0, PROPOSAL_LIMITS.maxImages));
    };

    const validate = (): Errors => {
        const found: Errors = {};

        if (title.trim().length === 0) found.title = getTranslation("proposal.error_title_invalid");

        if (!range?.from || !range?.to) {
            found.window = getTranslation("proposal.error_window_invalid");
        } else if (differenceInCalendarDays(range.to, range.from) + 1 > PROPOSAL_LIMITS.maxWindowDays) {
            found.window = getTranslation("proposal.error_window_too_long");
        }

        if (deadline && differenceInCalendarDays(deadline, today) > PROPOSAL_LIMITS.maxDeadlineDays) {
            found.deadline = getTranslation("proposal.error_deadline_too_far");
        }
        if (deadline && range?.to && deadline > endOfDay(range.to)) {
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
        if (Object.keys(found).length > 0 || !range?.from || !range?.to) return;

        try {
            const proposal = await createProposal.mutateAsync({
                title,
                description,
                windowStart: toDateOnly(range.from),
                windowEnd: toDateOnly(range.to),
                // The chosen day counts until its end.
                responseDeadline: deadline ? endOfDay(deadline) : undefined,
                linkUrl,
                localisation,
                images,
            });
            navigate(`/proposals/${proposal.id}`);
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
                                {choices.map((choice) => (
                                    <Button
                                        key={choice}
                                        type="button"
                                        size="sm"
                                        variant={period === choice ? "default" : "outline"}
                                        className="rounded-full cursor-pointer"
                                        onClick={() => { setPeriod(choice); clearError("window"); }}
                                    >
                                        {getTranslation(PERIOD_LABELS[choice])}
                                    </Button>
                                ))}
                            </div>

                            {period === "custom" && (
                                <div className="flex justify-center rounded-lg border">
                                    <Calendar
                                        mode="range"
                                        selected={customRange}
                                        onSelect={(value) => { setCustomRange(value); clearError("window"); }}
                                        locale={dateLocale}
                                        disabled={(d) => d < today}
                                    />
                                </div>
                            )}

                            {range?.from && range.to && (
                                <p className="text-xs text-muted-foreground">
                                    {getTranslation("proposal.window", { start: formatDay(range.from), end: formatDay(range.to) })}
                                </p>
                            )}
                            <FieldError message={errors.window} />
                        </div>

                        <Button type="submit" className="w-full h-11 text-base cursor-pointer" disabled={createProposal.isPending}>
                            {createProposal.isPending
                                ? getTranslation("proposal.form_submitting")
                                : getTranslation("proposal.form_submit")}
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
                                            {previews.map((url, index) => (
                                                <div key={url} className="relative">
                                                    <img src={url} alt="" className="w-full h-24 object-cover rounded-lg" />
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
                                                        onClick={() => setImages((current) => current.filter((_, i) => i !== index))}
                                                        aria-label={getTranslation("proposal.form_image_remove")}
                                                    >
                                                        <X className="w-3 h-3" />
                                                    </Button>
                                                </div>
                                            ))}

                                            {images.length < PROPOSAL_LIMITS.maxImages && (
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
                                            {deadline && (
                                                <Button type="button" variant="ghost" size="icon" onClick={() => setDeadline(undefined)}>
                                                    <X className="w-4 h-4" />
                                                </Button>
                                            )}
                                        </div>
                                        <p className="text-xs text-muted-foreground">
                                            {getTranslation("proposal.form_deadline_hint", { days: PROPOSAL_LIMITS.defaultDeadlineDays })}
                                        </p>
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
