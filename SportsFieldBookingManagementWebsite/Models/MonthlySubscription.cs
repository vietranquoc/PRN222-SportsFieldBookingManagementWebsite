using System.ComponentModel.DataAnnotations;

namespace SportsFieldBookingManagementWebsite.Models
{
    public class MonthlySubscription
    {
        [Key]
        public int SubscriptionId { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        public int FieldId { get; set; }
        public Field Field { get; set; }

        [Required]
        public DateOnly StartDate { get; set; }

        [Required]
        public DateOnly EndDate { get; set; }

        [Required, MaxLength(100)]
        public string FixedTimeSlot { get; set; }

        [Required]
        public decimal DiscountRate { get; set; }

        // Navigation properties
        public ICollection<Booking> Bookings { get; set; }
    }
}
