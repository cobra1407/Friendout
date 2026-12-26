using System.ComponentModel;

namespace Friendout.Mcp.Tools;

/// <summary>
/// One day on which the user is available, as the AI client sends it.
/// </summary>
public record McpProposalDayInput(
    [property: Description("The day, formatted yyyy-MM-dd (e.g. 2027-01-09). It must be inside the proposal's window.")]
    string Date,
    [property: Description("Omit when the user is free the whole day (the default). Otherwise the parts of the day " +
                           "they are free, comma separated: Morning, Afternoon, Evening (e.g. \"Evening\" or \"Morning,Afternoon\").")]
    string? DayParts = null);
