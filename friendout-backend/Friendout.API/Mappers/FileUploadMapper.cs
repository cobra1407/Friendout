using Friendout.Domain.Models;
using Microsoft.AspNetCore.Http;

namespace friendout_backend.Mappers;

/// <summary>
/// Mapper that converts ASP.NET Core specific types into domain models.
/// It keeps the web dependencies out of the Domain layer.
/// </summary>
public static class FileUploadMapper
{
    /// <summary>
    /// Converts an IFormFile into a FileUpload (domain model).
    /// </summary>
    /// <param name="formFile">The file uploaded through ASP.NET Core</param>
    /// <returns>A FileUpload, or null when formFile is null or empty</returns>
    public static FileUpload? ToFileUpload(IFormFile? formFile)
    {
        if (formFile == null || formFile.Length == 0)
            return null;

        return new FileUpload
        {
            FileName = formFile.FileName,
            ContentType = formFile.ContentType,
            Length = formFile.Length,
            Stream = formFile.OpenReadStream()
        };
    }
}


