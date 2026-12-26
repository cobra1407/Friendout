export const MCP_SCOPES = [
    "ReadActivities",
    "CreateActivities",
    "UpdateActivities",
    "JoinActivities",
    "ReadEquipmentLists",
    "WriteEquipmentLists",
    "ReadProposals",
    "CreateProposals",
    "AnswerProposals",
] as const

export type McpScope = (typeof MCP_SCOPES)[number]

export interface McpToken {
    id: string
    name: string
    /** Comma separated scopes as sent by the API, or "All" when every scope is granted. */
    scopes: string
    createdAt: string
    expiresAt: string
    lastUsedAt: string | null
}

export interface CreateMcpTokenPayload {
    name: string
    scopes: McpScope[]
    lifetimeDays: number
}

export interface CreatedMcpToken {
    /** Only returned at creation. */
    rawToken: string
    token: McpToken
}
