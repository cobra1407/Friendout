import { useState } from "react";
import { useNavigate } from "react-router";
import { ChevronDown } from "lucide-react";
import { toast } from "sonner";
import EnhancedLocationInput from "@/components/EnhancedLocationInput";
import { TimeInput } from "@/components/TimeInput";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Modal, ModalDescription, ModalHeader, ModalTitle } from "@/components/ui/modal";
import { Textarea } from "@/components/ui/textarea";
import { toSubActivityFields } from "@/features/activity/api/activity.api";
import EquipmentManager from "@/features/equipment/component/EquipmentManager";
import { EquipmentListSelector } from "@/features/equipmentList/components/EquipmentListSelector";
import { LocalisationType, type Localisation } from "@/features/localisation/types/localisation.type";
import { toLocalisationFields } from "@/features/proposal/api/proposal.api";
import { useConvertProposal } from "@/features/proposal/hooks/useProposals";
import { DayPart, type DayPartFlags, type Proposal, type ProposalDateSuggestion } from "@/features/proposal/types/proposal.type";
import { formatDayWithWeekday } from "@/features/proposal/utils/proposalDates";
import { getProposalErrorMessage } from "@/features/proposal/utils/proposalErrors";
import SubActivityManager from "@/features/subActivity/component/SubActivityManager";
import type { SubActivity } from "@/features/subActivity/types/subActivity.type";
import { getTranslation } from "@/i18n";

/** Same minimum as the activity form. */
const MIN_DESCRIPTION_LENGTH = 10;

/** A sensible start time for the part of the day people are free; the organizer can change it. */
const defaultTime = (parts: DayPartFlags): string => {
    if (parts === DayPart.Morning) return "10:00";
    if (parts === DayPart.Evening) return "19:00";
    return "14:00";
};

interface ConfirmDateModalProps {
    proposal: Proposal;
    suggestion: ProposalDateSuggestion;
    onClose: () => void;
}

/**
 * Last step of a proposal: the organizer sets the start time, completes what an activity needs and
 * the proposal does not have, and the activity is created.
 */
export function ConfirmDateModal({ proposal, suggestion, onClose }: ConfirmDateModalProps) {
    const navigate = useNavigate();
    const convert = useConvertProposal(proposal.id);
    const needsDescription = !proposal.description.trim();
    const needsLocalisation = !proposal.localisation;

    const [time, setTime] = useState(() => defaultTime(suggestion.dayParts));
    const [description, setDescription] = useState("");
    const [localisation, setLocalisation] = useState<Localisation | null>(null);
    const [price, setPrice] = useState("");
    const [maxParticipants, setMaxParticipants] = useState("");
    const [showAdvanced, setShowAdvanced] = useState(false);
    const [equipment, setEquipment] = useState<string[]>([]);
    const [subActivities, setSubActivities] = useState<SubActivity[]>([]);

    // Without a "Z", the string is read as local time: what the organizer typed.
    const startAt = time ? new Date(`${suggestion.date}T${time}:00`) : null;
    const isPast = startAt !== null && startAt < new Date();
    const placeFields = toLocalisationFields(localisation);

    const descriptionMissing = needsDescription && description.trim().length < MIN_DESCRIPTION_LENGTH;
    const localisationMissing = needsLocalisation && Object.keys(placeFields).length === 0;
    // An activity only keeps the link of an online place, so it cannot be left empty here.
    const virtualLinkMissing =
        localisation?.type === LocalisationType.Virtual && !!localisation.platform && !placeFields.virtualUrl;
    const capTooLow = maxParticipants !== "" && Number(maxParticipants) < suggestion.availableCount;
    // The API ignores a step without name or times: better to say it than to lose it.
    const subActivityIncomplete = subActivities.some(
        (sub) => !sub.name.trim() || !sub.startTime || !sub.endTime || sub.endTime <= sub.startTime,
    );
    const canSubmit =
        !!startAt && !isPast && !descriptionMissing && !localisationMissing && !capTooLow && !subActivityIncomplete;

    const handleSubmit = async (event: React.FormEvent) => {
        event.preventDefault();
        if (!startAt || !canSubmit) return;

        // mutateAsync, not mutate callbacks: the real-time "ProposalChanged" event can unmount this
        // modal before the response arrives, and React Query then skips the callbacks given to mutate.
        try {
            const activity = await convert.mutateAsync({
                date: suggestion.date,
                startAt,
                description: needsDescription ? description.trim() : undefined,
                ...(needsLocalisation ? placeFields : {}),
                estimatedPrice: price === "" ? undefined : Number(price),
                maxParticipants: maxParticipants === "" ? undefined : Number(maxParticipants),
                requiredEquipmentNames: equipment,
                subActivities: subActivities.map((sub) => ({ ...toSubActivityFields(sub), id: null })),
            });
            toast.success(getTranslation("proposal.convert_success"));
            navigate(`/activities/${activity.id}`);
        } catch (error) {
            toast.error(getProposalErrorMessage(error));
        }
    };

    return (
        <Modal open onClose={onClose} className="flex max-h-[90vh] flex-col sm:max-w-2xl">
            <ModalHeader>
                <ModalTitle className="capitalize">{formatDayWithWeekday(suggestion.date)}</ModalTitle>
                <ModalDescription>{getTranslation("proposal.convert_description")}</ModalDescription>
            </ModalHeader>
            {/* Only the fields scroll: the title and the buttons stay in place. */}
            <form onSubmit={handleSubmit} className="flex min-h-0 flex-1 flex-col gap-4">
                <div className="-mx-6 min-h-0 flex-1 space-y-4 overflow-y-auto px-6 py-1">
                <div className="space-y-2">
                    <Label htmlFor="convert-time">{getTranslation("proposal.convert_time")}</Label>
                    <TimeInput
                        id="convert-time"
                        value={time}
                        onChange={setTime}
                        ariaLabel={getTranslation("proposal.convert_time")}
                    />
                    {isPast && <p className="text-sm text-destructive">{getTranslation("proposal.convert_past")}</p>}
                </div>

                {needsDescription && (
                    <div className="space-y-2">
                        <Label htmlFor="convert-text">{getTranslation("activity_form.description_label")}</Label>
                        <Textarea
                            id="convert-text"
                            rows={3}
                            required
                            minLength={MIN_DESCRIPTION_LENGTH}
                            value={description}
                            onChange={(e) => setDescription(e.target.value)}
                            placeholder={getTranslation("activity_form.description_placeholder")}
                        />
                        <p className="text-xs text-muted-foreground">
                            {getTranslation("activity_form.toast.description_too_short")}
                        </p>
                    </div>
                )}

                {needsLocalisation && (
                    <div className="space-y-2">
                        <EnhancedLocationInput value={localisation} onChange={setLocalisation} required />
                        {virtualLinkMissing && (
                            <p className="text-sm text-destructive">{getTranslation("proposal.convert_virtual_link")}</p>
                        )}
                    </div>
                )}

                <div className="grid gap-4 sm:grid-cols-2">
                    <div className="space-y-2">
                        <Label htmlFor="convert-price">{getTranslation("activity_form.price_label")}</Label>
                        <Input
                            id="convert-price"
                            type="number"
                            min={0}
                            step="0.01"
                            value={price}
                            onChange={(e) => setPrice(e.target.value)}
                            placeholder={getTranslation("activity_form.price_placeholder")}
                        />
                    </div>
                    <div className="space-y-2">
                        <Label htmlFor="convert-max">{getTranslation("proposal.convert_max_participants")}</Label>
                        <Input
                            id="convert-max"
                            type="number"
                            min={suggestion.availableCount}
                            max={10000}
                            step={1}
                            value={maxParticipants}
                            onChange={(e) => setMaxParticipants(e.target.value)}
                            placeholder={getTranslation("activity_form.max_participants_placeholder")}
                        />
                        {capTooLow && (
                            <p className="text-sm text-destructive">{getTranslation("proposal.error_max_participants_too_low")}</p>
                        )}
                    </div>
                </div>

                <Button
                    type="button"
                    variant="ghost"
                    className="w-full cursor-pointer justify-between"
                    aria-expanded={showAdvanced}
                    onClick={() => setShowAdvanced((shown) => !shown)}
                >
                    {getTranslation("proposal.convert_advanced")}
                    <ChevronDown className={`h-4 w-4 transition-transform ${showAdvanced ? "rotate-180" : ""}`} />
                </Button>

                {showAdvanced && (
                    <div className="space-y-6">
                        <EquipmentManager
                            equipment={equipment}
                            onChange={setEquipment}
                            showChecklist={false}
                            headerAction={<EquipmentListSelector currentItems={equipment} onApply={setEquipment} />}
                        />
                        <SubActivityManager subActivities={subActivities} onChange={setSubActivities} />
                    </div>
                )}
                </div>

                {subActivityIncomplete && (
                    <p className="text-sm text-destructive">{getTranslation("proposal.convert_sub_activity_incomplete")}</p>
                )}

                <div className="flex justify-end gap-2 border-t pt-4">
                    <Button type="button" variant="outline" className="cursor-pointer" onClick={onClose} disabled={convert.isPending}>
                        {getTranslation("proposal.form_cancel")}
                    </Button>
                    <Button type="submit" className="cursor-pointer" disabled={convert.isPending || !canSubmit}>
                        {getTranslation("proposal.convert_confirm")}
                    </Button>
                </div>
            </form>
        </Modal>
    );
}
