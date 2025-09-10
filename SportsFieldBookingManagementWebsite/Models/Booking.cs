using System.ComponentModel.DataAnnotations;

namespace SportsFieldBookingManagementWebsite.Models
{
    public class Booking
    {
        [Key]
        public int BookingId { get; set; }

        public int FieldId { get; set; }
        public Field Field { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }

        [Required, MaxLength(20)]
        public string Status { get; set; }

        [Required]
        public decimal TotalPrice { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int? SubscriptionId { get; set; }
        public MonthlySubscription Subscription { get; set; }

        public int? PromotionId { get; set; }
        public Promotion Promotion { get; set; }

        // Navigation properties
        public ICollection<Payment> Payments { get; set; }
        public ICollection<BookingDetail> BookingDetails { get; set; }
        public ICollection<Review> Reviews { get; set; }
    }
}
