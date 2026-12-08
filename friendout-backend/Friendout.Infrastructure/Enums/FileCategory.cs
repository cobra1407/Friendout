namespace Friendout.Infrastructure.Enums;

/// <summary>
/// Represents the functional categories of files.
///
/// This enum defines the business context of a file
/// without exposing technical storage details (paths, folders, etc.).
///
/// Each category can map to specific rules:
/// - allowed file types
/// - maximum size
/// - security level
/// - storage location
/// </summary>
public enum FileCategory
{
    /// <summary>
    /// Image used as a user's avatar.
    ///
    /// Typical constraints:
    /// - Image formats only (JPEG, PNG, etc.)
    /// - Limited size
    /// - Public or semi-public access
    /// </summary>
    UserAvatar,

    /// <summary>
    /// Image attached to an activity (illustration, photo, banner, etc.).
    ///
    /// Typical constraints:
    /// - Image formats
    /// - Moderate size
    /// - Public access
    /// </summary>
    ActivityImage,

    /// <summary>
    /// File attached to an activity (document, image, archive, etc.).
    ///
    /// Typical constraints:
    /// - Several file types allowed
    /// - Access restricted to authorized users
    /// </summary>
    ActivityAttachment,

    /// <summary>
    /// Generic document (PDF, DOCX, etc.) stored by the application.
    ///
    /// Typical constraints:
    /// - Restricted access
    /// - Long-term retention
    /// </summary>
    Document
}
