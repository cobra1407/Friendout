using Friendout.Infrastructure.Enums;

namespace Friendout.Infrastructure.Utils;

/// <summary>
/// Maps a <see cref="FileCategory"/> to the storage folder where its files are kept.
/// </summary>
public static class FileCategoryMapper
{

    /// <summary>
    /// Gets the folder, relative to the upload root, for a file category.
    /// </summary>
    /// <param name="category">The file category.</param>
    /// <returns>The relative folder path; <c>misc</c> for unknown categories.</returns>
    public static string ResolveFolder(FileCategory category)
    {
        return category switch
        {
            FileCategory.UserAvatar => "users/avatars",
            FileCategory.ActivityImage => "activities/images",
            FileCategory.ActivityAttachment => "activities/attachments",
            FileCategory.Document => "documents",
            _ => "misc"
        };
    }

}