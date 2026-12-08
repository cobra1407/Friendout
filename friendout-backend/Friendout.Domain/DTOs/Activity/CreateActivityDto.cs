using System.ComponentModel.DataAnnotations;
using Friendout.Domain.Constants;
using Friendout.Domain.DTOs.SubActivity;
using Friendout.Domain.Models;

namespace Friendout.Domain.DTOs.Activity
{
    /// <summary>
    /// DTO utilisé pour créer une nouvelle activité.
    /// Indépendant de la couche web.
    /// </summary>
    public class CreateActivityDto : IActivityInput
    {
        [Required, MaxLength(ValidationLimits.MaxNameLength)]
        public string Title { get; set; } = null!;

        [Required]
        public string Description { get; set; } = null!;

        [Required]
        public DateTime StartAt { get; set; }

        [Required]
        public DateTime EndAt { get; set; }

        [Required, MaxLength(ValidationLimits.MaxNameLength)]
        public string Time { get; set; } = null!;
        
        [MaxLength(ValidationLimits.MaxLocalisationLength)]
        public string? Address { get; set; }

        [MaxLength(ValidationLimits.MaxLocalisationLength)]
        public string? MapLink { get; set; }

        [MaxLength(ValidationLimits.MaxLocalisationLength)]
        public string? VirtualUrl { get; set; }

        [MaxLength(ValidationLimits.MaxChannelNameLength)]
        public string? ChannelName { get; set; }
        
        public double? EstimatedPrice { get; set; }

        /// <summary>Optional cap on participants. Null = unlimited.</summary>
        public int? MaxParticipants { get; set; }

        public List<string> RequiredEquipmentNames { get; set; } = new();

        public List<CreateSubActivityDto> SubActivities { get; set; } = new();
        
        public FileUpload? ActivityImage { get; set; }
    }
}
