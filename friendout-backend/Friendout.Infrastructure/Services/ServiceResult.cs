namespace Friendout.Infrastructure.Services;

/// <summary>
/// Represents the result of a service operation.
/// </summary>
/// <typeparam name="T">The type of the data returned by the operation.</typeparam>
public class ServiceResult<T>
{
    /// <summary>
    /// Gets or sets the data resulting from the operation.
    /// </summary>
    public T Data { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the operation succeeded.
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// Gets or sets the error message when the operation failed.
    /// </summary>
    public string ErrorMessage { get; set; }
    
    /// <summary>
    /// Creates a <see cref="ServiceResult{T}"/> indicating that the operation succeeded.
    /// </summary>
    /// <param name="data">The data resulting from the operation.</param>
    /// <returns>A new <see cref="ServiceResult{T}"/> indicating success.</returns>
    public static ServiceResult<T> Success(T data)
    {
        return new ServiceResult<T> { Data = data, IsSuccess = true };
    }

    /// <summary>
    /// Creates a <see cref="ServiceResult{T}"/> indicating that the operation failed, with the given error message.
    /// </summary>
    /// <param name="errorMessage">The error message giving the reason for the failure.</param>
    /// <returns>A new <see cref="ServiceResult{T}"/> indicating failure.</returns>
    public static ServiceResult<T> Failure(string errorMessage)
    {
        return new ServiceResult<T> { IsSuccess = false, ErrorMessage = errorMessage };
    }
}