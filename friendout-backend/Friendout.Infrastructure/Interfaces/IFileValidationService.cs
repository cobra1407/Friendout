using Friendout.Domain.Models;
using Friendout.Infrastructure.Enums;

namespace Friendout.Infrastructure.Interfaces;

/// <summary>
/// Service that validates uploaded files for security.
/// </summary>
public interface IFileValidationService
{
    /// <summary>
    /// Validates a file according to its category.
    /// </summary>
    /// <param name="file">The file to validate</param>
    /// <param name="category">The category of the file</param>
    /// <returns>The validation result, with an error message when the file is invalid</returns>
    ValidationResult ValidateFile(FileUpload file, FileCategory category);
}

/// <summary>
/// Result of a file validation.
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; init; }
    public string? ErrorMessage { get; init; }

    public static ValidationResult Success() => new() { IsValid = true };
    public static ValidationResult Failure(string errorMessage) => new() { IsValid = false, ErrorMessage = errorMessage };
}


