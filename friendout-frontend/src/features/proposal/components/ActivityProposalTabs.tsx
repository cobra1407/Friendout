import { useNavigate } from "react-router";
import { Button } from "@/components/ui/button";
import { getTranslation } from "@/i18n";

interface ActivityProposalTabsProps {
    active: "activities" | "proposals";
}

/** Switch between the two lists of the home area: activities and proposals. */
export const ActivityProposalTabs = ({ active }: ActivityProposalTabsProps) => {
    const navigate = useNavigate();

    return (
        <div className="mb-6 inline-flex rounded-lg bg-muted p-1" role="tablist">
            <Button
                role="tab"
                aria-selected={active === "activities"}
                variant={active === "activities" ? "default" : "ghost"}
                size="sm"
                className="cursor-pointer"
                onClick={() => active !== "activities" && navigate("/activities")}
            >
                {getTranslation("proposal.tab_activities")}
            </Button>
            <Button
                role="tab"
                aria-selected={active === "proposals"}
                variant={active === "proposals" ? "default" : "ghost"}
                size="sm"
                className="cursor-pointer"
                onClick={() => active !== "proposals" && navigate("/proposals")}
            >
                {getTranslation("proposal.tab_proposals")}
            </Button>
        </div>
    );
};
