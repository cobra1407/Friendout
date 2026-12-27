import summerLogo from "@/assets/images/friendout-summer.svg";
import winterLogo from "@/assets/images/friendout-winter.svg";
import autumnLogo from "@/assets/images/friendout-autumn.svg";
import springLogo from "@/assets/images/friendout-spring.svg";
import { getCurrentSeason } from "@/lib/utils/season.utils";

interface SeasonLogo {
    src: string;
    /** Top of the round emblem in the SVG: summer and autumn are drawn lower than the others. */
    emblemTop: number;
}

const SEASON_LOGOS: Record<ReturnType<typeof getCurrentSeason>, SeasonLogo> = {
    spring: { src: springLogo, emblemTop: 59 },
    summer: { src: summerLogo, emblemTop: 84 },
    autumn: { src: autumnLogo, emblemTop: 84 },
    winter: { src: winterLogo, emblemTop: 59 },
};

/** Side of the square around the emblem, in SVG units. It leaves the "FriendOut" text out. */
const EMBLEM_SIZE = 542;
const FAVICON_SIZE = 64;

/** The logo of the current season, shared by the header and the browser tab. */
export const getSeasonLogo = (): string => SEASON_LOGOS[getCurrentSeason()].src;

/**
 * Sets the browser tab icon (declared in index.html) to the emblem of the current season.
 * The whole logo is unreadable at tab size, so only its round part is drawn.
 */
export const applySeasonFavicon = (): void => {
    const link = document.querySelector<HTMLLinkElement>('link[rel="icon"]');
    if (!link) return;

    const { src, emblemTop } = SEASON_LOGOS[getCurrentSeason()];
    const image = new Image();

    image.onload = () => {
        const canvas = document.createElement("canvas");
        canvas.width = FAVICON_SIZE;
        canvas.height = FAVICON_SIZE;
        const context = canvas.getContext("2d");
        if (!context) return;

        // Draw the whole logo, shifted and scaled so that only the emblem lands on the canvas.
        const scale = FAVICON_SIZE / EMBLEM_SIZE;
        context.drawImage(image, 0, -emblemTop * scale, image.naturalWidth * scale, image.naturalHeight * scale);

        link.type = "image/png";
        link.href = canvas.toDataURL("image/png");
    };

    image.src = src;
};
