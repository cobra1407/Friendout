import api from "@/lib/api/api"
import type { CreatedMcpToken, CreateMcpTokenPayload, McpToken } from "@/features/preferences/types/mcpToken.type"

export async function getMcpTokens(): Promise<McpToken[]> {
    const response = await api.get<McpToken[]>("/mcp-tokens")
    return response.data
}

export async function createMcpToken(payload: CreateMcpTokenPayload): Promise<CreatedMcpToken> {
    const response = await api.post<CreatedMcpToken>("/mcp-tokens", {
        ...payload,
        scopes: payload.scopes.join(", "),
    })
    return response.data
}

export async function revokeMcpToken(id: string): Promise<void> {
    await api.delete(`/mcp-tokens/${id}`)
}
