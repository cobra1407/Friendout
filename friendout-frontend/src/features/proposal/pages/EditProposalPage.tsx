import { Navigate, useNavigate, useParams } from "react-router";
import { ArrowLeft } from "lucide-react";
import { Button } from "@/components/ui/button";
import { ActivityLayout } from "@/features/activity/layout/activityLayout";
import ProposalForm from "@/features/proposal/components/ProposalForm";
import { useProposal } from "@/features/proposal/hooks/useProposals";
import { ProposalStatus } from "@/features/proposal/types/proposal.type";
import { getTranslation } from "@/i18n";

export const EditProposalPage = () => {
    const { id } = useParams<{ id: string }>();
    const navigate = useNavigate();
    const { data: proposal, isLoading } = useProposal(id);

    const header = (
        <header className="bg-background shadow-sm border-b">
            <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8">
                <div className="flex items-center h-16">
                    <Button
                        type="button"
                        variant="ghost"
                        onClick={() => navigate(`/proposals/${id}`)}
                        className="flex cursor-pointer items-center gap-2 mr-4"
                    >
                        <ArrowLeft className="w-4 h-4" />
                        {getTranslation("common.back")}
                    </Button>
                    <h1 className="text-2xl font-bold bg-gradient-to-r from-blue-600 to-indigo-600 bg-clip-text text-transparent">
                        {getTranslation("proposal.edit_title")}
                    </h1>
                </div>
            </div>
        </header>
    );

    if (isLoading) {
        return (
            <ActivityLayout header={header}>
                <div className="h-64 rounded-lg bg-muted animate-pulse" />
            </ActivityLayout>
        );
    }

    // Only the organizer of an open proposal can edit it: the details page says why otherwise.
    if (!proposal || !proposal.isOrganizer || proposal.status !== ProposalStatus.Open) {
        return <Navigate to={`/proposals/${id}`} replace />;
    }

    return (
        <ActivityLayout header={header}>
            <ProposalForm key={proposal.id} proposal={proposal} />
        </ActivityLayout>
    );
};
