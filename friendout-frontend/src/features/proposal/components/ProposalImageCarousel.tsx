import { useEffect, useState } from "react";
import { Coffee, Lightbulb, PartyPopper, Sparkles } from "lucide-react";
import { Carousel, CarouselContent, CarouselItem, CarouselNext, CarouselPrevious, type CarouselApi } from "@/components/ui/carousel";
import type { Image } from "@/features/activity/types/image.type";
import { resolveMediaUrl } from "@/lib/media";

interface ProposalImageCarouselProps {
    images: Image[];
    fallbackAlt: string;
}

/**
 * The photos of a proposal: one picture alone, or a carousel with a "2 / 4" counter. Without any
 * photo, a soft orange banner (the colour of ideas) keeps the top of the card from looking empty.
 */
export function ProposalImageCarousel({ images, fallbackAlt }: ProposalImageCarouselProps) {
    const [api, setApi] = useState<CarouselApi>();
    const [current, setCurrent] = useState(0);

    useEffect(() => {
        if (!api) return;
        const update = () => setCurrent(api.selectedScrollSnap());
        update();
        api.on("select", update);
        return () => {
            api.off("select", update);
        };
    }, [api]);

    if (images.length === 0) {
        return (
            <div
                aria-hidden
                className="relative h-28 overflow-hidden bg-gradient-to-r from-orange-50 via-orange-100/60 to-amber-100/90 sm:h-36 dark:from-transparent dark:via-orange-950/10 dark:to-orange-950/20"
            >
                <PartyPopper
                    className="absolute bottom-3 right-14 h-7 w-7 rotate-6 text-orange-300/60 sm:right-44 sm:bottom-4 sm:h-8 sm:w-8"
                    strokeWidth={1.25}
                />
                <Coffee
                    className="absolute bottom-3 right-4 h-7 w-7 text-orange-300/60 sm:right-7 sm:bottom-4 sm:h-9 sm:w-9"
                    strokeWidth={1.25}
                />
                <Sparkles
                    className="absolute right-20 top-4 h-4 w-4 text-amber-500/70 sm:right-40 sm:top-5"
                    strokeWidth={1.5}
                />

                {/* bulb*/}
                <div className="pointer-events-none absolute right-3 top-2 sm:right-20 sm:top-1/2 sm:-translate-y-1/2 dark:opacity-60">
                    <div className="relative flex h-14 w-14 items-center justify-center sm:h-20 sm:w-20">
                        <svg
                            viewBox="0 0 80 80"
                            fill="none"
                            className="absolute inset-0 h-full w-full text-orange-500/80 dark:text-amber-300/85 rotate-10"
                        >
                            <path
                                d="M40 5v6M18 14l4 4M62 14l-4 4M8 36h6M66 36h6"
                                stroke="currentColor"
                                strokeWidth="2.2"
                                strokeLinecap="round"
                            />
                        </svg>
                        <Lightbulb
                            className="relative h-9 w-9 text-orange-500 sm:h-13 sm:w-13 dark:text-amber-500 rotate-10"
                            strokeWidth={1.6}
                        />
                    </div>
                </div>

                <style>{`
                    @keyframes friendout-float {
                        0%, 100% { transform: translateY(0px); }
                        50% { transform: translateY(-7px); }
                    }
                `}</style>
            </div>
        );
    }

    const imageClass = "h-56 w-full object-cover sm:h-72";

    if (images.length === 1) {
        return (
            <img
                src={resolveMediaUrl(images[0].url)}
                alt={images[0].altText ?? fallbackAlt}
                className={imageClass}
            />
        );
    }

    return (
        <div className="relative">
            <Carousel setApi={setApi} opts={{ loop: true }}>
                <CarouselContent className="ml-0">
                    {images.map((image) => (
                        <CarouselItem key={image.id} className="pl-0">
                            <img
                                src={resolveMediaUrl(image.url)}
                                alt={image.altText ?? fallbackAlt}
                                className={imageClass}
                                loading="lazy"
                            />
                        </CarouselItem>
                    ))}
                </CarouselContent>
                {/* The arrows sit on the picture, not outside the card. */}
                <CarouselPrevious type="button" className="left-3 bg-background/80 backdrop-blur" />
                <CarouselNext type="button" className="right-3 bg-background/80 backdrop-blur" />
            </Carousel>

            <span className="absolute bottom-3 right-3 rounded-full bg-black/60 px-2.5 py-0.5 text-xs text-white">
                {current + 1} / {images.length}
            </span>
        </div>
    );
}
