import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { getTranslation } from "@/i18n"
import { createMcpToken, getMcpTokens, revokeMcpToken } from "@/features/preferences/api/mcpToken.api"

const MCP_TOKENS_KEY = ["mcp-tokens"]

export function useMcpTokens() {
    const qc = useQueryClient()

    const { data: tokens, isLoading, isError } = useQuery({
        queryKey: MCP_TOKENS_KEY,
        queryFn: getMcpTokens,
    })

    const refresh = () => qc.invalidateQueries({ queryKey: MCP_TOKENS_KEY })

    const { mutateAsync: createToken, isPending: isCreating } = useMutation({
        mutationFn: createMcpToken,
        // The result holds the raw token: don't keep it in the mutation cache.
        gcTime: 0,
        onSuccess: refresh,
    })

    const { mutate: revokeToken, isPending: isRevoking } = useMutation({
        mutationFn: revokeMcpToken,
        onSuccess: refresh,
        onError: () => toast.error(getTranslation("preferences.mcp_tokens.error_revoke")),
    })

    return { tokens, isLoading, isError, createToken, isCreating, revokeToken, isRevoking }
}
