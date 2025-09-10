using System.ComponentModel.DataAnnotations;

namespace SportsFieldBookingManagementWebsite.Models
{
    public class BookingDetail
    {
        [Key]
        public int DetailId { get; set; }

        public int BookingId { get; set; }
        public Booking Booking { get; set; }

        public int AccessoryId { get; set; }
        public Accessory Accessory { get; set; }

        [Required]
        public int Quantity { get; set; }

        [Required]
        public decimal SubTotal { get; set; }
    }
}
