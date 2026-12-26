import { useEffect, useState, type ReactNode } from "react";
import { useNavigate } from "react-router";
import { Eye, PartyPopper, Compass, Heart, Sparkles, Search, ThumbsUp, Gift } from "lucide-react";
import { UserMenu } from "./UserMenu";
import { getTranslation } from "@/i18n";
import { getCurrentSeason } from "@/lib/utils/season.utils";
import summerLogo from "@/assets/images/friendout-summer.svg";
import winterLogo from "@/assets/images/friendout-winter.svg";
import autumnLogo from "@/assets/images/friendout-autumn.svg";
import springLogo from "@/assets/images/friendout-spring.svg";
import { OrganizeButton } from "@/features/proposal/components/OrganizeButton";
import { useAuth } from "@/features/auth/hooks/useAuth";
import { NotificationBell } from "@/features/notifications/components/NotificationBell";

const TAGLINE_ICONS = [Eye, PartyPopper, Compass, Heart, Sparkles, Search, ThumbsUp, Gift];

interface HeaderProps {
    onCreateActivity?: () => void;
    onLogout?: () => void;
    isPublicPage?: boolean;
    /** Shown between the logo and the actions on medium and large screens (the page's search). */
    searchSlot?: ReactNode;
}

export const Header = ({ onCreateActivity, onLogout, isPublicPage = false, searchSlot }: HeaderProps) => {
    const { user } = useAuth();
    const navigate = useNavigate();

    // The header gets thinner once the page is scrolled. Two thresholds (shrink low, grow back
    // near the top) so the height change itself, which moves the content, cannot make it flicker.
    const [compact, setCompact] = useState(false);
    useEffect(() => {
        const onScroll = () => {
            const y = window.scrollY;
            setCompact((current) => (current ? y > 8 : y > 48));
        };
        onScroll();
        window.addEventListener("scroll", onScroll, { passive: true });
        return () => window.removeEventListener("scroll", onScroll);
    }, []);

    const [taglineIndex] = useState(() => Math.floor(Math.random() * TAGLINE_ICONS.length));
    const tagline = getTranslation(`public_activity_page.header_tagline_${taglineIndex + 1}`);
    const TaglineIcon = TAGLINE_ICONS[taglineIndex];

    const logoFriendout: Record<string, string> = {
        spring: springLogo,
        summer: summerLogo,
        autumn: autumnLogo,
        winter: winterLogo,
    };
    const logoPath = logoFriendout[getCurrentSeason()];

    const handleLogoClick = () => {
        if (isPublicPage && !user) {
            navigate('/');
        } else {
            navigate('/activities');
        }
    };

    return (
        <header
            className={`bg-background/95 backdrop-blur-lg shadow-sm border-b sticky top-0 z-50 transition-[height] duration-200 ${
                compact ? "h-[64px]" : "h-[90px]"
            }`}
        >
            <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-full">
                <div className="flex items-center justify-between h-full gap-4">

                    {/* Logo & subtitle */}
                    <div className="flex items-center gap-3 flex-shrink-0">
                        <div
                            className={`flex items-center justify-center flex-shrink-0 transition-all duration-200 ${
                                compact
                                    ? "w-[44px] sm:w-[64px] h-[52px] sm:h-[64px]"
                                    : "w-[60px] sm:w-[100px] h-[80px] sm:h-[100px]"
                            }`}
                        >
                            <img
                                src={logoPath}
                                alt={getTranslation('header.logo_alt')}
                                className="w-full h-full object-contain sm:p-1 cursor-pointer hover:opacity-80 transition-opacity"
                                onClick={handleLogoClick}
                                loading="eager"
                                width={100}
                                height={100}
                            />
                        </div>

                        <div className="hidden sm:block">
                            <p
                                key={isPublicPage ? tagline : undefined}
                                className="text-sm text-muted-foreground h-5 flex items-center gap-1.5 truncate max-w-[150px] sm:max-w-none animate-in fade-in slide-in-from-bottom-1 duration-500"
                            >
                                {isPublicPage ? (
                                    <>
                                        <TaglineIcon className="w-3.5 h-3.5 shrink-0 text-primary" />
                                        {tagline}
                                    </>
                                ) : (
                                    user ? getTranslation('header.welcome_user', { name: user.name ?? '' }) : getTranslation('header.welcome')
                                )}
                            </p>
                        </div>
                    </div>

                    {searchSlot && !isPublicPage && (
                        <div className="hidden md:block flex-1 max-w-md">{searchSlot}</div>
                    )}

                    {/* Actions */}
                    {!isPublicPage && (
                        <div className="flex items-center gap-2">
                            {onCreateActivity && <OrganizeButton onCreateActivity={onCreateActivity} />}
                            <NotificationBell />
                            {onLogout && <UserMenu onLogout={onLogout} />}
                        </div>
                    )}
                </div>
            </div>
        </header>
    );
};
