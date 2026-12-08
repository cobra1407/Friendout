using System.ComponentModel.DataAnnotations;

namespace friendout_backend.RequestModels.Comment;

/// <summary>
/// Payload used to edit an existing comment.
/// </summary>
public class UpdateCommentRequest
{
    /// <summary>
    /// New text of the comment, replacing the previous one. Must not be empty.
    /// </summary>
    [Required]
    [MinLength(1)]
    public string Content { get; set; } = null!;
}

