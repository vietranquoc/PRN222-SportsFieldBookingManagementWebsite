using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SportsFieldBookingManagementWebsite.Models
{
    public class CommunityPost
    {
        [Key]
        public int PostId { get; set; }

        public int UserId { get; set; }
        [ValidateNever]
        public User? User { get; set; }

        [Required, MaxLength(200)]
        public string Title { get; set; }

        [Required]
        public string Description { get; set; }

        [MaxLength(100)]
        public string? Location { get; set; }

        public DateTime PostDate { get; set; } = DateTime.UtcNow;

        [MaxLength(20)]
        public string Status { get; set; } = "Active";

        [MaxLength(50)]
        public string Type { get; set; } = "General";

        public bool IsReported { get; set; } = false;

        // Navigation properties
        [ValidateNever]
        public ICollection<CommunityComment>? CommunityComments { get; set; }
    }
}
