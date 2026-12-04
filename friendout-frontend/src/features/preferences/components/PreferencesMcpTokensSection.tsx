import { useState } from "react"
import { KeyRound, Plus } from "lucide-react"
import { Button } from "@/components/ui/button"
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card"
import { Modal, ModalDescription, ModalHeader, ModalTitle } from "@/components/ui/modal"
import { getTranslation } from "@/i18n"
import { formatDate } from "@/lib/utils/date.utils"
import { McpTokenCreateModal } from "@/features/preferences/components/McpTokenCreateModal"
import { useMcpTokens } from "@/features/preferences/hooks/useMcpTokens"
import { MCP_SCOPES, type McpToken } from "@/features/preferences/types/mcpToken.type"

// Same limit as the backend, which remains the authority.
const MAX_ACTIVE_TOKENS = 5
const EXPIRY_WARNING_MS = 14 * 24 * 60 * 60 * 1000

const isExpired = (token: McpToken) => new Date(token.expiresAt).getTime() <= Date.now()

const expiresSoon = (token: McpToken) =>
    !isExpired(token) && new Date(token.expiresAt).getTime() - Date.now() <= EXPIRY_WARNING_MS

const scopeLabels = (scopes: string) => {
    const granted = scopes === "All" ? [...MCP_SCOPES] : scopes.split(",").map((s) => s.trim())
    return granted.map((s) => getTranslation(`preferences.mcp_tokens.scopes.${s}`)).join(" · ")
}

export const PreferencesMcpTokensSection = () => {
    const { tokens, isLoading, isError, createToken, isCreating, revokeToken, isRevoking } = useMcpTokens()
    const [isCreateOpen, setIsCreateOpen] = useState(false)
    const [tokenToRevoke, setTokenToRevoke] = useState<McpToken | undefined>()

    const activeCount = tokens?.filter((token) => !isExpired(token)).length ?? 0

    const confirmRevoke = () => {
        if (!tokenToRevoke) return
        revokeToken(tokenToRevoke.id, { onSettled: () => setTokenToRevoke(undefined) })
    }

    return (
        <Card className="border shadow-sm">
            <CardHeader className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
                <div className="flex items-center gap-2">
                    <div className="p-1.5 rounded-lg bg-muted">
                        <KeyRound className="w-4 h-4 text-muted-foreground" />
                    </div>
                    <div>
                        <CardTitle className="text-base">{getTranslation("preferences.mcp_tokens.title")}</CardTitle>
                        <CardDescription className="text-xs">
                            {getTranslation("preferences.mcp_tokens.description")}
                        </CardDescription>
                    </div>
                </div>
                <Button
                    variant="outline"
                    size="sm"
                    className="w-fit"
                    onClick={() => setIsCreateOpen(true)}
                    disabled={!tokens || activeCount >= MAX_ACTIVE_TOKENS}
                >
                    <Plus />
                    {getTranslation("preferences.mcp_tokens.new_button")}
                </Button>
            </CardHeader>

            <CardContent>
                {isLoading && <p className="text-sm text-muted-foreground">{getTranslation("preferences.mcp_tokens.loading")}</p>}
                {isError && <p className="text-sm text-destructive">{getTranslation("preferences.mcp_tokens.error_load")}</p>}
                {tokens?.length === 0 && (
                    <p className="text-sm text-muted-foreground">{getTranslation("preferences.mcp_tokens.empty")}</p>
                )}

                <ul className="divide-y">
                    {tokens?.map((token) => (
                        <li key={token.id} className="flex items-start justify-between gap-3 py-3">
                            <div className="min-w-0 space-y-0.5">
                                <p className="text-sm font-medium truncate">{token.name}</p>
                                <p className="text-xs text-muted-foreground">{scopeLabels(token.scopes)}</p>
                                <p className={`text-xs ${isExpired(token) || expiresSoon(token) ? "text-destructive" : "text-muted-foreground"}`}>
                                    {getTranslation(
                                        `preferences.mcp_tokens.${isExpired(token) ? "expired_on" : "expires_on"}`,
                                        { date: formatDate(token.expiresAt) },
                                    )}
                                </p>
                                <p className="text-xs text-muted-foreground">
                                    {token.lastUsedAt
                                        ? getTranslation("preferences.mcp_tokens.last_used", { date: formatDate(token.lastUsedAt) })
                                        : getTranslation("preferences.mcp_tokens.never_used")}
                                </p>
                            </div>
                            <Button
                                variant="ghost"
                                size="sm"
                                className="text-destructive hover:bg-destructive/10 hover:text-destructive"
                                onClick={() => setTokenToRevoke(token)}
                            >
                                {getTranslation("preferences.mcp_tokens.revoke")}
                            </Button>
                        </li>
                    ))}
                </ul>
            </CardContent>

            {isCreateOpen && (
                <McpTokenCreateModal
                    isCreating={isCreating}
                    onCreate={createToken}
                    onClose={() => setIsCreateOpen(false)}
                />
            )}

            <Modal open={!!tokenToRevoke} onClose={() => setTokenToRevoke(undefined)} className="max-w-sm">
                <ModalHeader>
                    <ModalTitle>
                        {getTranslation("preferences.mcp_tokens.revoke_title", { name: tokenToRevoke?.name ?? "" })}
                    </ModalTitle>
                    <ModalDescription>{getTranslation("preferences.mcp_tokens.revoke_description")}</ModalDescription>
                </ModalHeader>
                <div className="flex justify-end gap-2 mt-4">
                    <Button variant="outline" onClick={() => setTokenToRevoke(undefined)} disabled={isRevoking}>
                        {getTranslation("common.cancel")}
                    </Button>
                    <Button variant="destructive" onClick={confirmRevoke} disabled={isRevoking}>
                        {getTranslation("preferences.mcp_tokens.revoke")}
                    </Button>
                </div>
            </Modal>
        </Card>
    )
}
