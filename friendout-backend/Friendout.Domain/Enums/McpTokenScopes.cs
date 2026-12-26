namespace Friendout.Domain.Enums;

/// <summary>
/// What an MCP access token is allowed to do. Flags: one token can combine several scopes.
/// Values are stored in the database, so never renumber them.
/// </summary>
[Flags]
public enum McpTokenScopes
{
    None = 0,
    ReadActivities = 1,
    CreateActivities = 2,
    JoinActivities = 4,
    UpdateActivities = 8,
    ReadEquipmentLists = 16,
    WriteEquipmentLists = 32,
    ReadProposals = 64,
    CreateProposals = 128,
    AnswerProposals = 256,
    All = ReadActivities | CreateActivities | JoinActivities | UpdateActivities | ReadEquipmentLists | WriteEquipmentLists
        | ReadProposals | CreateProposals | AnswerProposals
}
