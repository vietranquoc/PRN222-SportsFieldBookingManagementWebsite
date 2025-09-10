using System.ComponentModel.DataAnnotations;

namespace SportsFieldBookingManagementWebsite.Models
{
    public class Accessory
    {
        [Key]
        public int AccessoryId { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; }

        [MaxLength(1000)]
        public string Description { get; set; }

        [Required]
        public int TotalQuantity { get; set; }

        public decimal RentalPrice { get; set; } = 0;

        [MaxLength(500)]
        public string ImageUrl { get; set; }

        public bool IsActive { get; set; } = true;

        // Navigation properties - Many-to-Many với Field
        public ICollection<FieldAccessory> FieldAccessories { get; set; } = new List<FieldAccessory>();
    }
}
