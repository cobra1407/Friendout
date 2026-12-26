import { useEffect } from "react";
import type { QueryClient } from "@tanstack/react-query";
import { getHubConnection } from "@/lib/signalr/hubConnection";

/**
 * Refreshes the proposals when the server says one changed. Only the id is pushed, since what a
 * proposal shows depends on who is looking: the queries on screen are fetched again.
 *
 * Takes the query client as an argument because it is mounted in App.tsx, above its provider.
 */
export function useRealtimeProposals(queryClient: QueryClient) {
    useEffect(() => {
        const connection = getHubConnection();

        // The "proposals" prefix covers the list, the details and the best dates.
        const handleProposalChanged = () => {
            queryClient.invalidateQueries({ queryKey: ["proposals"] });
        };

        connection.on("ProposalChanged", handleProposalChanged);

        return () => {
            connection.off("ProposalChanged", handleProposalChanged);
        };
    }, [queryClient]);
}
