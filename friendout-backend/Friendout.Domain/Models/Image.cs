using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Friendout.Domain.Models
{
    /// <summary>
    /// An uploaded image (e.g. the cover of an activity) and its metadata.
    /// </summary>
    [Table("images")]
    public class Image
    {
        /// <summary>The image identifier.</summary>
        [Key]
        [Column("id", TypeName = "varchar(191)")]
        public string Id { get; set; } = Guid.NewGuid().ToString();

        /// <summary>The URL where the image can be loaded.</summary>
        [Required]
        [Column("url", TypeName = "text")]
        public string Url { get; set; } = null!;

        /// <summary>The file name.</summary>
        [Required]
        [Column("name", TypeName = "varchar(191)")]
        public string Name { get; set; } = null!;

        /// <summary>An optional description.</summary>
        [Column("description", TypeName = "text")]
        public string? Description { get; set; }

        /// <summary>The MIME type (e.g. <c>image/png</c>).</summary>
        [Column("mime_type", TypeName = "varchar(191)")]
        public string? MimeType { get; set; }

        /// <summary>The file size in bytes.</summary>
        [Column("size")]
        public long? Size { get; set; }

        /// <summary>The width in pixels.</summary>
        [Column("width")]
        public int? Width { get; set; }

        /// <summary>The height in pixels.</summary>
        [Column("height")]
        public int? Height { get; set; }

        /// <summary>An alternative text describing the image.</summary>
        [Column("alt_text", TypeName = "text")]
        public string? AltText { get; set; }

        /// <summary>The identifier of the user who uploaded the image.</summary>
        [Required]
        [Column("created_by", TypeName = "varchar(191)")]
        public string CreatedBy { get; set; } = null!;
    }
}
