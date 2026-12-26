import { useNavigate } from "react-router";
import { Plus, Lightbulb } from "lucide-react";
import { Header } from "@/components/header";
import { Button } from "@/components/ui/button";
import { ActivityLayout } from "@/features/activity/layout/activityLayout";
import { authApi } from "@/features/auth/api/auth.api";
import { getTranslation } from "@/i18n";
import ProposalCard from "@/features/proposal/components/ProposalCard";
import { ActivityProposalTabs } from "@/features/proposal/components/ActivityProposalTabs";
import { useProposals } from "@/features/proposal/hooks/useProposals";

export const ProposalsPage = () => {
    const navigate = useNavigate();
    const { data: proposals = [], isLoading, isError } = useProposals();

    const handleLogout = async () => {
        try {
            await authApi.logout();
            navigate("/login");
        } catch (error) {
            console.error(error);
        }
    };

    return (
        <ActivityLayout
            header={<Header onCreateActivity={() => navigate("/activities/createActivity")} onLogout={handleLogout} />}
        >
            <div className="flex flex-wrap items-center justify-between gap-3">
                <ActivityProposalTabs active="proposals" />
                <Button className="mb-6 flex items-center gap-2 cursor-pointer" onClick={() => navigate("/proposals/create")}>
                    <Plus className="w-4 h-4" />
                    {getTranslation("proposal.create_button")}
                </Button>
            </div>

            {isError && (
                <p className="text-sm text-destructive mb-4">{getTranslation("proposal.load_error")}</p>
            )}

            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6 min-w-full">
                {proposals.map((proposal) => (
                    <ProposalCard
                        key={proposal.id}
                        proposal={proposal}
                        onViewDetails={(id) => navigate(`/proposals/${id}`)}
                    />
                ))}

                {isLoading &&
                    Array.from({ length: 3 }).map((_, i) => (
                        <div key={i} className="w-full h-[300px] rounded-lg bg-muted animate-pulse" />
                    ))}

                {!isLoading && !isError && proposals.length === 0 && (
                    <div className="col-span-full text-center py-12">
                        <Lightbulb className="w-16 h-16 mx-auto mb-4 text-muted-foreground" />
                        <h3 className="text-lg font-medium text-foreground mb-2">
                            {getTranslation("proposal.empty_title")}
                        </h3>
                        <p className="text-muted-foreground max-w-md mx-auto">
                            {getTranslation("proposal.empty_text")}
                        </p>
                    </div>
                )}
            </div>
        </ActivityLayout>
    );
};
