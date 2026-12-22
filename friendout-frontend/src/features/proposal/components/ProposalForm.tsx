import { useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router";
import { addDays, differenceInCalendarDays, endOfDay, format, startOfDay } from "date-fns";
import { enUS, fr } from "date-fns/locale";
import type { DateRange } from "react-day-picker";
import { CalendarIcon, Upload, X } from "lucide-react";
import { toast } from "sonner";

import EnhancedLocationInput from "@/components/EnhancedLocationInput";
import { Button } from "@/components/ui/button";
import { Calendar } from "@/components/ui/calendar";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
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

type FieldName = "title" | "description" | "window" | "deadline" | "link";
type Errors = Partial<Record<FieldName, string>>;

export default function ProposalForm() {
    const navigate = useNavigate();
    const createProposal = useCreateProposal();
    // Resolved on every render so it follows the language saved in the preferences.
    const dateLocale = getLang() === "fr" ? fr : enUS;

    const [title, setTitle] = useState("");
    const [description, setDescription] = useState("");
    const [range, setRange] = useState<DateRange | undefined>();
    const [deadline, setDeadline] = useState<Date | undefined>();
    const [linkUrl, setLinkUrl] = useState("");
    const [localisation, setLocalisation] = useState<Localisation | null>(null);
    const [images, setImages] = useState<File[]>([]);
    const [errors, setErrors] = useState<Errors>({});

    const today = startOfDay(new Date());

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

    const removeImage = (index: number) => setImages((current) => current.filter((_, i) => i !== index));

    const validate = (): Errors => {
        const found: Errors = {};

        if (title.trim().length === 0) found.title = getTranslation("proposal.error_title_invalid");
        if (description.trim().length === 0) found.description = getTranslation("proposal.error_description_required");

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

    const inputError = (field: FieldName) => (errors[field] ? "border-destructive focus-visible:ring-destructive" : "");

    return (
        <div className="max-w-4xl mx-auto w-full">
            <Card>
                <CardHeader>
                    <CardTitle>{getTranslation("proposal.form_card_title")}</CardTitle>
                    <CardDescription>{getTranslation("proposal.form_card_description")}</CardDescription>
                </CardHeader>
                <CardContent>
                    <form onSubmit={handleSubmit} className="space-y-6">
                        <div className="space-y-1">
                            <Label htmlFor="proposal-title">{getTranslation("proposal.form_title_label")}</Label>
                            <Input
                                id="proposal-title"
                                value={title}
                                onChange={(e) => { setTitle(e.target.value); clearError("title"); }}
                                placeholder={getTranslation("proposal.form_title_placeholder")}
                                aria-invalid={!!errors.title}
                                className={inputError("title")}
                            />
                            <FieldError message={errors.title} />
                        </div>

                        <div className="space-y-1">
                            <Label htmlFor="proposal-description">{getTranslation("proposal.form_description_label")}</Label>
                            <Textarea
                                id="proposal-description"
                                value={description}
                                onChange={(e) => { setDescription(e.target.value); clearError("description"); }}
                                rows={4}
                                placeholder={getTranslation("proposal.form_description_placeholder")}
                                aria-invalid={!!errors.description}
                                className={inputError("description")}
                            />
                            <FieldError message={errors.description} />
                        </div>

                        <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                            <div className="space-y-1">
                                <Label>{getTranslation("proposal.form_window_label")}</Label>
                                <Popover>
                                    <PopoverTrigger asChild>
                                        <Button
                                            type="button"
                                            variant="outline"
                                            className={`w-full justify-start text-left font-normal ${inputError("window")}`}
                                        >
                                            <CalendarIcon className="mr-2 h-4 w-4 shrink-0" />
                                            {range?.from ? (
                                                range.to
                                                    ? `${formatDay(range.from)} \u2192 ${formatDay(range.to)}`
                                                    : formatDay(range.from)
                                            ) : (
                                                <span className="text-muted-foreground">
                                                    {getTranslation("proposal.form_window_placeholder")}
                                                </span>
                                            )}
                                        </Button>
                                    </PopoverTrigger>
                                    <PopoverContent className="w-auto p-0" align="start">
                                        <Calendar
                                            mode="range"
                                            selected={range}
                                            onSelect={(value) => { setRange(value); clearError("window"); }}
                                            locale={dateLocale}
                                            disabled={(d) => d < today}
                                        />
                                    </PopoverContent>
                                </Popover>
                                <p className="text-xs text-muted-foreground">
                                    {getTranslation("proposal.form_window_hint", { days: PROPOSAL_LIMITS.maxWindowDays })}
                                </p>
                                <FieldError message={errors.window} />
                            </div>

                            <div className="space-y-1">
                                <Label>{getTranslation("proposal.form_deadline_label")}</Label>
                                <div className="flex gap-2">
                                    <Popover>
                                        <PopoverTrigger asChild>
                                            <Button
                                                type="button"
                                                variant="outline"
                                                className={`flex-1 justify-start text-left font-normal ${inputError("deadline")}`}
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
                                className={inputError("link")}
                            />
                            <FieldError message={errors.link} />
                        </div>

                        <div className="space-y-2">
                            <Label>{getTranslation("proposal.form_images_label", { max: PROPOSAL_LIMITS.maxImages })}</Label>
                            <div className="grid grid-cols-2 sm:grid-cols-3 gap-3">
                                {previews.map((url, index) => (
                                    <div key={url} className="relative">
                                        <img src={url} alt="" className="w-full h-28 object-cover rounded-lg" />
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
                                            onClick={() => removeImage(index)}
                                            aria-label={getTranslation("proposal.form_image_remove")}
                                        >
                                            <X className="w-3 h-3" />
                                        </Button>
                                    </div>
                                ))}

                                {images.length < PROPOSAL_LIMITS.maxImages && (
                                    <label className="flex h-28 cursor-pointer flex-col items-center justify-center gap-1 rounded-lg border-2 border-dashed border-muted-foreground/30 text-sm text-muted-foreground hover:bg-muted/50">
                                        <Upload className="w-6 h-6" />
                                        {getTranslation("proposal.form_images_add")}
                                        <input type="file" accept="image/*" multiple className="hidden" onChange={addImages} />
                                    </label>
                                )}
                            </div>
                        </div>

                        <div className="flex justify-end gap-4 pt-6">
                            <Button type="button" variant="outline" onClick={() => navigate("/proposals")}>
                                {getTranslation("proposal.form_cancel")}
                            </Button>
                            <Button type="submit" disabled={createProposal.isPending}>
                                {createProposal.isPending
                                    ? getTranslation("proposal.form_submitting")
                                    : getTranslation("proposal.form_submit")}
                            </Button>
                        </div>
                    </form>
                </CardContent>
            </Card>
        </div>
    );
}
