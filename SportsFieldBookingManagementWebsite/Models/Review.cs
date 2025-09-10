using System.ComponentModel.DataAnnotations;

namespace SportsFieldBookingManagementWebsite.Models
{
    public class Review
    {
        [Key]
        public int ReviewId { get; set; }

        public int BookingId { get; set; }
        public Booking Booking { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        public int FieldId { get; set; }
        public Field Field { get; set; }

        [Required, Range(1, 5)]
        public int Rating { get; set; }

        public string Comment { get; set; }

        public DateTime ReviewDate { get; set; } = DateTime.UtcNow;

        // Owner response properties
        public string? OwnerResponse { get; set; }
        public DateTime? ResponseDate { get; set; }
    }
}
