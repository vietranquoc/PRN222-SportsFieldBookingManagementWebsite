using System.ComponentModel.DataAnnotations;

namespace SportsFieldBookingManagementWebsite.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required, MaxLength(50)]
        public string UserName { get; set; }

        [Required, MaxLength(100)]
        public string Email { get; set; }

        [Required, MaxLength(256)]
        public string PasswordHash { get; set; }

        [Required, MaxLength(100)]
        public string FullName { get; set; }

        [Required, MaxLength(20)]
        public string PhoneNumber { get; set; }

        [Required, MaxLength(20)]
        public string Role { get; set; }

        public DateTime CreatedAt { get; set; }

        public bool IsActive { get; set; }

        // Navigation properties
        public ICollection<Field> Fields { get; set; }
        public ICollection<Booking> Bookings { get; set; }
        public ICollection<MonthlySubscription> MonthlySubscriptions { get; set; }
        public ICollection<Promotion> Promotions { get; set; }
        public ICollection<Review> Reviews { get; set; }
        public ICollection<CommunityPost> CommunityPosts { get; set; }
        public ICollection<CommunityComment> CommunityComments { get; set; }
    }
}
