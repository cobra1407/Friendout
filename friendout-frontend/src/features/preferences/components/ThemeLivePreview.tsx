import { nextSaturday, set } from "date-fns";
import ActivityCard from "@/features/activity/components/ActivityCard";
import type { Activity } from "@/features/activity/types/activity.type";
import { LocalisationType } from "@/features/localisation/types/localisation.type";
import { getTranslation } from "@/i18n";

interface ThemeLivePreviewProps {
    className?: string;
}

/**
 * Sample outing shown in the preview. It is always set on the coming Saturday so the card
 * never renders as "past".
 */
const buildPreviewActivity = (): Activity => {
    const startAt = set(nextSaturday(new Date()), { hours: 19, minutes: 0, seconds: 0, milliseconds: 0 }).toISOString();

    return {
        id: "theme-preview",
        title: getTranslation("preferences.theme.preview_activity_title"),
        description: "",
        startAt,
        endAt: startAt,
        localisation: {
            type: LocalisationType.Address,
            address: getTranslation("preferences.theme.preview_location"),
        },
        estimatedPrice: 0,
        createdAt: startAt,
        updatedAt: startAt,
        hasEquipment: true,
        nbParticipants: 4,
        nbConfirmedParticipants: 4,
        maxParticipants: 8,
    };
};

/** Renders the real home page card, so the preview always follows its design. */
const ThemeLivePreview = ({ className }: ThemeLivePreviewProps) => {
    return (
        <div className={`flex flex-col items-center gap-2 ${className || ''}`}>
            <p className="text-xs font-medium text-muted-foreground mb-2">
                {getTranslation("preferences.theme.preview_label")}
            </p>
            {/* inert: the card is only an illustration, it can't be clicked or focused. */}
            <div className="w-full max-w-[340px]" inert>
                <ActivityCard activity={buildPreviewActivity()} onViewDetails={() => {}} />
            </div>
        </div>
    );
};

export default ThemeLivePreview;
