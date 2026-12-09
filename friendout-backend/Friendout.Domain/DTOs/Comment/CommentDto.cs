namespace Friendout.Domain.DTOs.Comment;

/// <summary>
/// A comment posted under an activity.
/// </summary>
public class CommentDto
{
    /// <summary>The comment identifier.</summary>
    public required string CommentId { get; set; }

    /// <summary>The display name of the author.</summary>
    public required string SendBy { get; set; }

    /// <summary>The identifier of the author.</summary>
    public required string UserId { get; set; }

    /// <summary>The text of the comment.</summary>
    public required string Content { get; set; }

    /// <summary>When the comment was posted (UTC).</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>When the comment was last edited (UTC).</summary>
    public DateTime UpdatedAt { get; set; }
}
