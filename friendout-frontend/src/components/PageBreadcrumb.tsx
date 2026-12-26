import { Link } from "react-router";
import { ChevronRight } from "lucide-react";

export interface BreadcrumbItem {
    label: string;
    /** Where the item leads. The last item is the current page and has none. */
    to?: string;
}

interface PageBreadcrumbProps {
    items: BreadcrumbItem[];
    className?: string;
}

/** "Propositions / Bowling ce mois-ci": the parents are links, the last item is where you are. */
export const PageBreadcrumb = ({ items, className }: PageBreadcrumbProps) => (
    <nav aria-label="Breadcrumb" className={`min-w-0 items-center gap-1.5 text-sm ${className ?? ""}`}>
        {items.map((item, index) => {
            const isLast = index === items.length - 1;
            return (
                <span key={`${item.label}-${index}`} className={`flex items-center gap-1.5 ${isLast ? "min-w-0" : "shrink-0"}`}>
                    {item.to && !isLast ? (
                        <Link
                            to={item.to}
                            className="rounded-sm text-muted-foreground transition-colors hover:text-foreground hover:underline"
                        >
                            {item.label}
                        </Link>
                    ) : (
                        <span
                            aria-current={isLast ? "page" : undefined}
                            title={item.label}
                            className="truncate font-medium text-foreground"
                        >
                            {item.label}
                        </span>
                    )}
                    {!isLast && <ChevronRight className="h-3.5 w-3.5 shrink-0 text-muted-foreground" aria-hidden />}
                </span>
            );
        })}
    </nav>
);
