using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SportsFieldBookingManagementWebsite.Models
{
    public class CommunityComment
    {
        [Key]
        public int CommentId { get; set; }

        public int PostId { get; set; }
        [ValidateNever]
        public CommunityPost? Post { get; set; }

        public int UserId { get; set; }
        [ValidateNever]
        public User? User { get; set; }

        [Required]
        public string Comment { get; set; }

        public DateTime CommentDate { get; set; } = DateTime.UtcNow;

        [MaxLength(20)]
        public string Status { get; set; } = "Active";
    }
}
