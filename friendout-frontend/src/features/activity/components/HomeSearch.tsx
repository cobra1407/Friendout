import { useEffect, useState } from "react";
import { Search } from "lucide-react";
import { Input } from "@/components/ui/input";
import { getTranslation } from "@/i18n";

interface HomeSearchProps {
    search: string;
    onSearchChange: (value: string) => void;
    className?: string;
}

/**
 * The search field of the home page (activities and ideas). It waits for the user to stop typing
 * before it tells the page, and follows the page's value when that changes elsewhere. It can be
 * rendered twice (header on large screens, page on small ones) without the two copies disagreeing.
 */
export const HomeSearch = ({ search, onSearchChange, className }: HomeSearchProps) => {
    const [localSearch, setLocalSearch] = useState(search);

    // Adjusted while rendering rather than in an effect, so there is no extra render pass.
    const [prevSearch, setPrevSearch] = useState(search);
    if (search !== prevSearch) {
        setPrevSearch(search);
        setLocalSearch(search);
    }

    useEffect(() => {
        const timeout = setTimeout(() => {
            if (localSearch !== search) onSearchChange(localSearch);
        }, 500);
        return () => clearTimeout(timeout);
    }, [localSearch, onSearchChange, search]);

    return (
        <div className={`relative ${className ?? ""}`}>
            <Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
            <Input
                value={localSearch}
                onChange={(e) => setLocalSearch(e.target.value)}
                placeholder={getTranslation("activity.search_placeholder")}
                className="h-10 rounded-full pl-10"
            />
        </div>
    );
};
