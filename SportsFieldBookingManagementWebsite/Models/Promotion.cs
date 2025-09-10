using System.ComponentModel.DataAnnotations;

namespace SportsFieldBookingManagementWebsite.Models
{
    public class Promotion
    {
        [Key]
        public int PromotionId { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; }

        [MaxLength(500)]
        public string Description { get; set; }

        [Required]
        public decimal DiscountPercentage { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Required]
        public bool IsActive { get; set; } = true;

        [Required]
        public int MaxUsage { get; set; }

        public int CurrentUsage { get; set; } = 0;

        [MaxLength(50)]
        public string Code { get; set; }

        public int OwnerId { get; set; }
        public User Owner { get; set; }

        // Navigation properties
        public ICollection<Booking> Bookings { get; set; }
    }
}
