using System.ComponentModel.DataAnnotations;

namespace SportsFieldBookingManagementWebsite.Models
{
    public class FieldAccessory
    {
        [Key]
        public int FieldAccessoryId { get; set; }

        [Required]
        public int FieldId { get; set; }

        [Required]
        public int AccessoryId { get; set; }

        [Required]
        public int Quantity { get; set; } // Số lượng tại sân cụ thể

        public bool IsActive { get; set; } = true;

        // Navigation properties
        public Field Field { get; set; }
        public Accessory Accessory { get; set; }
    }
}
