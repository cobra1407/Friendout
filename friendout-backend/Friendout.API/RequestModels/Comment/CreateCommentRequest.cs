using System.ComponentModel.DataAnnotations;

namespace friendout_backend.RequestModels.Comment;

/// <summary>
/// Payload used to post a new comment on an activity.
/// </summary>
public class CreateCommentRequest
{
    /// <summary>
    /// Text of the comment. Must not be empty.
    /// </summary>
    [Required]
    [MinLength(1)]
    public string Content { get; set; } = null!;
}

