import { format } from 'date-fns';
import { enUS, fr } from 'date-fns/locale';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ExternalLink, MapPin, MessageCircle, Users } from 'lucide-react';
import { type Activity } from '@/features/activity/types/activity.type';
import { LocalisationType } from '@/features/localisation/types/localisation.type';
import { generateGoogleMapsUrl, getLocalisationDisplayText } from '@/lib/maps';
import { openExternalUrl, toSafeHttpUrl } from '@/lib/safeUrl';
import { formatTime } from '@/lib/utils/date.utils';
import defaultActivityImage from '@/assets/images/default-activity-card.webp';
import { resolveMediaUrl } from '@/lib/media';
import { getLang, getTranslation } from '@/i18n';
import { SpotsIndicator } from '@/features/activity/components/SpotsIndicator';

interface ActivityCardProps {
    activity: Activity;
    onViewDetails: (id: string) => void;
}

/**
 * An outing on the home page: a big picture with its date on it, the title, the place and who is
 * coming. The whole card opens the details; everything else lives on the details page.
 */
export default function ActivityCard({ activity, onViewDetails }: ActivityCardProps) {
    const startDate = new Date(activity.startAt);
    const isPast = startDate < new Date();
    const dateLocale = getLang() === 'fr' ? fr : enUS;
    // "dim. 17 oct. · 15:00": upper-cased by CSS on the pill.
    const datePill = `${format(startDate, 'EEE d MMM', { locale: dateLocale })} · ${formatTime(activity.startAt)}`;

    const openInMaps = (e: React.MouseEvent) => {
        e.stopPropagation();
        openExternalUrl(mapsUrl);
    };

    const localisationData = activity.localisation ?? null;
    // Never trust the stored value: only http(s) links may reach href / window.open.
    const safeVirtualUrl = toSafeHttpUrl(localisationData?.virtualUrl);
    const localisationDisplayText = getLocalisationDisplayText(activity.localisation);
    const isVirtual = localisationData?.type === LocalisationType.Virtual;
    // A stored Maps link wins; a plain postal address gets a Google Maps search.
    const address = localisationData?.address?.trim();
    const mapsUrl = isVirtual
        ? undefined
        : toSafeHttpUrl(localisationData?.mapLink) ?? (address ? generateGoogleMapsUrl(address) : undefined);
    const subActivitiesCount = activity.subActivities?.length || 0;
    const maxParticipants = activity.maxParticipants ?? null;
    const confirmedParticipants = activity.nbConfirmedParticipants ?? 0;
    const isFull = maxParticipants !== null && confirmedParticipants >= maxParticipants;
    const participantsCount = activity.nbParticipants ?? 0;

    return (
        <div
            role="button"
            tabIndex={0}
            onClick={() => onViewDetails(activity.id)}
            onKeyDown={(e) => e.key === 'Enter' && onViewDetails(activity.id)}
            className={`group flex w-full cursor-pointer flex-col overflow-hidden rounded-xl border bg-card shadow-xs transition-shadow hover:shadow-lg ${isPast ? 'opacity-75' : ''}`}
        >
            {/* Picture, with the badges on top and the date overlapping its bottom edge. */}
            <div className="relative aspect-[2/1] w-full">
                <div className="absolute inset-0 overflow-hidden">
                    <img
                        src={resolveMediaUrl(activity.image?.url) ?? defaultActivityImage}
                        alt={activity.image?.altText ?? activity.title}
                        className="h-full w-full object-cover transition-transform duration-300 group-hover:scale-105"
                        loading="lazy"
                    />
                    {isPast && <div className="pointer-events-none absolute inset-0 bg-background/40" />}
                </div>

                <div className="absolute left-3 top-3 flex flex-wrap gap-1.5">
                    {isPast && <Badge variant="secondary">{getTranslation('activity.past')}</Badge>}
                    {isFull && !isPast && (
                        <Badge variant="outline" className="border border-red-300 bg-red-100 font-semibold text-red-700 dark:border-red-700 dark:bg-red-950/60 dark:text-red-300">
                            {getTranslation('activity.full')}
                        </Badge>
                    )}
                    {activity.hasEquipment && (
                        <Badge variant="outline" className="border-none bg-background/90 text-xs text-blue-700 backdrop-blur dark:text-blue-400">
                            {getTranslation('activity.equipment_required')}
                        </Badge>
                    )}
                    {subActivitiesCount > 0 && (
                        <Badge variant="outline" className="border-none bg-background/90 text-xs backdrop-blur">
                            {subActivitiesCount} {subActivitiesCount === 1 ? getTranslation('activity.sub_activity_one') : getTranslation('activity.sub_activities')}
                        </Badge>
                    )}
                </div>

                <span className="absolute -bottom-3 left-3 rounded-full bg-primary px-3 py-1 text-xs font-semibold uppercase tracking-wide text-primary-foreground shadow-sm">
                    {datePill}
                </span>
            </div>

            <div className="flex flex-1 flex-col gap-2 px-4 pb-4 pt-6">
                <h3 className="line-clamp-2 text-base font-semibold leading-snug [overflow-wrap:anywhere]" title={activity.title}>
                    {activity.title}
                </h3>

                <div className="flex min-w-0 items-center gap-2 text-sm text-muted-foreground">
                    {isVirtual ? (
                        <MessageCircle className="h-4 w-4 shrink-0" />
                    ) : (
                        <MapPin className="h-4 w-4 shrink-0" />
                    )}
                    <span className="min-w-0 flex-1 truncate" title={localisationDisplayText}>
                        {isVirtual && safeVirtualUrl ? (
                            <a
                                href={safeVirtualUrl}
                                target="_blank"
                                rel="noopener noreferrer"
                                onClick={(e) => e.stopPropagation()}
                                className="text-blue-700 hover:underline dark:text-blue-400"
                            >
                                {localisationDisplayText}
                            </a>
                        ) : (
                            localisationDisplayText
                        )}
                    </span>
                    {isVirtual && (
                        <Badge variant="outline" className="text-xs">
                            {getTranslation('activity.virtual_place')}
                        </Badge>
                    )}
                    {mapsUrl && (
                        <Button
                            variant="ghost"
                            size="sm"
                            onClick={openInMaps}
                            className="h-6 w-6 shrink-0 cursor-pointer p-1"
                            title={getTranslation('activity.open_google_maps')}
                        >
                            <ExternalLink className="h-3 w-3" />
                        </Button>
                    )}
                </div>

                <div className="mt-auto flex items-center justify-between gap-2 pt-1 text-sm">
                    <div className="flex min-w-0 items-center gap-2 text-muted-foreground">
                        {maxParticipants !== null ? (
                            <SpotsIndicator confirmed={confirmedParticipants} max={maxParticipants} fullAsCount />
                        ) : (
                            <>
                                <Users className="h-4 w-4 shrink-0" />
                                <span className="truncate">
                                    {`${participantsCount} ${participantsCount !== 1 ? getTranslation('activity.participants') : getTranslation('activity.participant')}`}
                                </span>
                            </>
                        )}
                    </div>

                    <span className={`shrink-0 font-medium ${activity.estimatedPrice > 0 ? 'text-yellow-600' : 'text-green-600'}`}>
                        {activity.estimatedPrice > 0 ? `${activity.estimatedPrice.toFixed(2)}€` : getTranslation('common.free')}
                    </span>
                </div>
            </div>
        </div>
    );
}
