using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models;

/// <summary>
/// The state of an <see cref="AccessRequest"/>.
/// </summary>
public enum AccessRequestStatus
{
    /// <summary>Waiting for an admin's decision.</summary>
    Pending,

    /// <summary>Approved by an admin.</summary>
    Approved,

    /// <summary>Denied by an admin.</summary>
    Denied
}

/// <summary>
/// A request from a user who wants access to Friendout but is not yet authorized.
/// The admin can approve or deny it from the admin panel.
/// </summary>
[Table("access_requests")]
public class AccessRequest
{
    /// <summary>The request identifier.</summary>
    [Key]
    [Column("id")]
    public int Id { get; set; }

    /// <summary>The email address of the requester.</summary>
    [Required]
    [Column("email")]
    [MaxLength(191)]
    public string Email { get; set; } = null!;

    /// <summary>Optional message from the requester explaining why they want access.</summary>
    [Column("message")]
    [MaxLength(500)]
    public string? Message { get; set; }

    /// <summary>The current state of the request.</summary>
    [Column("status")]
    public AccessRequestStatus Status { get; set; } = AccessRequestStatus.Pending;

    /// <summary>When the request was submitted (UTC).</summary>
    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>When an admin resolved the request (UTC); <c>null</c> while pending.</summary>
    [Column("resolved_at")]
    public DateTime? ResolvedAt { get; set; }
}
