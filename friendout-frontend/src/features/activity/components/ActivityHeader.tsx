import { Button } from '@/components/ui/button';
import { PageBreadcrumb } from '@/components/PageBreadcrumb';
import { ArrowLeft, Share2, Edit, Trash2, Calendar, MoreHorizontal } from 'lucide-react';
import { toast } from 'sonner';
import { getTranslation } from '@/i18n';
import { downloadIcs, getGoogleCalendarUrl, getOutlookCalendarUrl } from '@/lib/utils/calendar.utils';
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover';
import { getOrCreateShareLink } from '@/features/activity/api/activityShare.api';
import {
    DropdownMenu,
    DropdownMenuContent,
    DropdownMenuItem,
    DropdownMenuSeparator,
    DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';

type ActivityHeaderModel = {
    id: string;
    title: string;
    description: string;
    startAt: string;
    endAt?: string | null;
    location?: string | null;
    createdBy?: string;
};

interface ActivityHeaderProps {
    activity: ActivityHeaderModel;
    currentUserId?: string;
    onBack: () => void;
    onEdit?: (activity: ActivityHeaderModel) => void;
    onDelete?: (activityId: string) => void;
}

export default function ActivityHeader({ activity, currentUserId, onBack, onEdit, onDelete }: ActivityHeaderProps) {
    const handleShare = () => {
        const copyToClipboard = (text: string) => {
            // navigator.clipboard requires HTTPS or localhost.
            // On plain HTTP (Docker without TLS), use the legacy execCommand fallback.
            if (navigator.clipboard) {
                navigator.clipboard.writeText(text)
                    .then(() => toast.success(getTranslation('activity.link_copied')))
                    .catch(() => execCommandCopy(text));
            } else {
                execCommandCopy(text);
            }
        };

        const execCommandCopy = (text: string) => {
            const textarea = document.createElement('textarea');
            textarea.value = text;
            textarea.style.position = 'fixed';
            textarea.style.opacity = '0';
            document.body.appendChild(textarea);
            textarea.focus();
            textarea.select();
            document.execCommand('copy');
            document.body.removeChild(textarea);
            toast.success(getTranslation('activity.link_copied'));
        };

        const doShare = (publicUrl: string) => {
            if (navigator.share) {
                navigator.share({
                    title: activity.title,
                    text: activity.title,
                    url: publicUrl,
                }).catch((err) => {
                    if (err?.name !== 'AbortError') {
                        copyToClipboard(publicUrl);
                    }
                });
            } else {
                copyToClipboard(publicUrl);
            }
        };

        // The public link is what gets shared (anyone can view it without an account,
        // Komoot-style) — generated on first use, then reused every time after.
        getOrCreateShareLink(activity.id)
            .then(({ shareToken }) => {
                const publicUrl = `${window.location.origin}/share/${shareToken}`;
                setTimeout(() => doShare(publicUrl), 0);
            })
            .catch(() => {
                toast.error(getTranslation('activity.share_link_error'));
            });
    };

    const calendarEvent = {
        id: activity.id,
        title: activity.title,
        description: activity.description,
        startAt: activity.startAt,
        endAt: activity.endAt ?? null,
        location: activity.location ?? null,
    }

    const handleExportIcs = () => {
        try {
            downloadIcs(calendarEvent)
            toast.success(getTranslation('common.calendar_exported'))
        } catch {
            toast.error(getTranslation('common.export_error'))
        }
    }

    const handleExportGoogle = () => window.open(getGoogleCalendarUrl(calendarEvent), '_blank')
    const handleExportOutlook = () => window.open(getOutlookCalendarUrl(calendarEvent), '_blank')

    return (
        <header className="bg-background shadow-sm border-b">
            <div className="max-w-6xl mx-auto px-4 sm:px-6 lg:px-8">
                {/* The back button and the actions keep their size; the breadcrumb takes what is left and truncates a long title instead of pushing the rest. */}
                <div className="flex items-center justify-between h-16 gap-2 lg:grid lg:grid-cols-[auto_minmax(0,1fr)_auto] lg:gap-4">
                    {/* Title + Back button */}
                    <div className="flex items-center gap-2 min-w-0">
                        <Button
                            variant="ghost"
                            onClick={onBack}
                            className="flex items-center gap-2 px-2 sm:px-3"
                        >
                            <ArrowLeft className="w-4 h-4" />
                            <span className="hidden sm:inline">{getTranslation('common.back')}</span>
                        </Button>
                        <h1 className="text-xl font-semibold truncate sm:hidden" title={activity.title}>
                            {activity.title}
                        </h1>
                    </div>

                    <PageBreadcrumb
                        className="hidden sm:flex flex-1 justify-center min-w-0 overflow-hidden px-4"
                        items={[
                            { label: getTranslation('proposal.breadcrumb_home'), to: '/activities' },
                            { label: getTranslation('proposal.chip_activities'), to: '/activities?scope=activities' },
                            { label: activity.title },
                        ]}
                    />

                    {/* Actions */}
                    <div className="flex items-center gap-2 shrink-0 lg:justify-self-end">

                        {/* ── Mobile : everything in a single ⋯ dropdown ── */}
                        <div className="flex sm:hidden">
                            <DropdownMenu>
                                <DropdownMenuTrigger asChild>
                                    <Button variant="outline" size="icon">
                                        <MoreHorizontal className="w-4 h-4" />
                                    </Button>
                                </DropdownMenuTrigger>
                                <DropdownMenuContent align="end">
                                    <DropdownMenuItem onClick={handleShare}>
                                        <Share2 className="w-4 h-4 mr-2" />
                                        {getTranslation('common.share')}
                                    </DropdownMenuItem>
                                    <DropdownMenuSeparator />
                                    <DropdownMenuItem onClick={handleExportGoogle}>
                                        <Calendar className="w-4 h-4 mr-2" />
                                        Google Calendar
                                    </DropdownMenuItem>
                                    <DropdownMenuItem onClick={handleExportOutlook}>
                                        <Calendar className="w-4 h-4 mr-2" />
                                        Outlook
                                    </DropdownMenuItem>
                                    <DropdownMenuItem onClick={handleExportIcs}>
                                        <Calendar className="w-4 h-4 mr-2" />
                                        {getTranslation('common.export_ics')}
                                    </DropdownMenuItem>
                                    {currentUserId === activity.createdBy && (
                                        <>
                                            <DropdownMenuSeparator />
                                            <DropdownMenuItem onClick={() => onEdit?.(activity)}>
                                                <Edit className="w-4 h-4 mr-2" />
                                                {getTranslation('common.edit')}
                                            </DropdownMenuItem>
                                            <DropdownMenuItem
                                                className="text-destructive focus:text-destructive"
                                                onClick={() => {
                                                    if (confirm(getTranslation('activity.confirm_delete'))) {
                                                        onDelete?.(activity.id);
                                                    }
                                                }}
                                            >
                                                <Trash2 className="w-4 h-4 mr-2" />
                                                {getTranslation('common.delete')}
                                            </DropdownMenuItem>
                                        </>
                                    )}
                                </DropdownMenuContent>
                            </DropdownMenu>
                        </div>

                        {/* ── Desktop : buttons displayed normally ── */}
                        <div className="hidden sm:flex items-center gap-2">
                            <Button
                                variant="outline"
                                onClick={handleShare}
                                className="flex items-center gap-2"
                            >
                                <Share2 className="w-4 h-4" />
                                {getTranslation('common.share')}
                            </Button>

                            <Popover>
                                <PopoverTrigger asChild>
                                    <Button variant="outline" className="flex items-center gap-2">
                                        <Calendar className="w-4 h-4" />
                                        {getTranslation('common.export_calendar')}
                                    </Button>
                                </PopoverTrigger>
                                <PopoverContent align="end" sideOffset={8} className="w-64 p-3">
                                    <p className="text-xs font-semibold text-muted-foreground uppercase tracking-wide mb-3">
                                        {getTranslation('common.export_calendar')}
                                    </p>
                                    <div className="flex flex-col gap-2">
                                        <button
                                            onClick={handleExportGoogle}
                                            className="flex items-center gap-3 w-full rounded-lg p-2.5 hover:bg-muted transition-colors text-left cursor-pointer"
                                        >
                                            <div className="w-8 h-8 rounded-md bg-background border flex items-center justify-center shrink-0">
                                                <img src="https://www.google.com/favicon.ico" alt="Google" className="w-4 h-4" />
                                            </div>
                                            <div>
                                                <p className="text-sm font-medium">Google Calendar</p>
                                                <p className="text-xs text-muted-foreground">{getTranslation('activity.opens_in_browser')}</p>
                                            </div>
                                        </button>

                                        <button
                                            onClick={handleExportOutlook}
                                            className="flex items-center gap-3 w-full rounded-lg p-2.5 hover:bg-muted transition-colors text-left cursor-pointer"
                                        >
                                            <div className="w-8 h-8 rounded-md bg-[#0078D4] flex items-center justify-center shrink-0">
                                                <img src="https://outlook.com/favicon.ico" alt="Outlook" className="w-4 h-4" />
                                            </div>
                                            <div>
                                                <p className="text-sm font-medium">Outlook</p>
                                                <p className="text-xs text-muted-foreground">{getTranslation('activity.opens_in_browser')}</p>
                                            </div>
                                        </button>

                                        <div className="border-t my-1" />

                                        <button
                                            onClick={handleExportIcs}
                                            className="flex items-center gap-3 w-full rounded-lg p-2.5 hover:bg-muted transition-colors text-left cursor-pointer"
                                        >
                                            <div className="w-8 h-8 rounded-md bg-muted border flex items-center justify-center shrink-0">
                                                <Calendar className="w-4 h-4 text-muted-foreground" />
                                            </div>
                                            <div>
                                                <p className="text-sm font-medium">{getTranslation('common.export_ics')}</p>
                                                <p className="text-xs text-muted-foreground">Apple Calendar, Thunderbird...</p>
                                            </div>
                                        </button>
                                    </div>
                                </PopoverContent>
                            </Popover>

                            {currentUserId === activity.createdBy && (
                                <>
                                    <Button
                                        variant="outline"
                                        onClick={() => onEdit?.(activity)}
                                        className="flex items-center gap-2"
                                    >
                                        <Edit className="w-4 h-4" />
                                        {getTranslation('common.edit')}
                                    </Button>

                                    <Button
                                        variant="destructive"
                                        onClick={() => {
                                            if (confirm(getTranslation('activity.confirm_delete'))) {
                                                onDelete?.(activity.id);
                                            }
                                        }}
                                        className="flex items-center gap-2"
                                    >
                                        <Trash2 className="w-4 h-4" />
                                        {getTranslation('common.delete')}
                                    </Button>
                                </>
                            )}
                        </div>
                    </div>
                </div>
            </div>
        </header>
    );
}
