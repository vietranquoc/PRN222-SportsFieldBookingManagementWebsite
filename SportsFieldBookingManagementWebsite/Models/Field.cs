using System.ComponentModel.DataAnnotations;

namespace SportsFieldBookingManagementWebsite.Models
{
    public class Field
    {
        [Key]
        public int FieldId { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; }

        [Required, MaxLength(1000)]
        public string Description { get; set; }

        [Required, MaxLength(200)]
        public string Location { get; set; }



        [Required, MaxLength(50)]
        public string SurfaceType { get; set; } // Cỏ tự nhiên, Cỏ nhân tạo, Sân futsal

        [Required, MaxLength(20)]
        public string FieldType { get; set; } // Sân 5, Sân 7, Sân 11

        [Required, MaxLength(500)]
        public string ImageUrl { get; set; }

        [Required]
        public bool IsActive { get; set; }

        [Required]
        public int OwnerId { get; set; }
        public User Owner { get; set; }

        // Navigation properties
        public ICollection<Booking> Bookings { get; set; }
        public ICollection<Review> Reviews { get; set; }
        public ICollection<MonthlySubscription> MonthlySubscriptions { get; set; }
        public ICollection<FieldTimeSlot> FieldTimeSlots { get; set; }
        public ICollection<FieldAccessory> FieldAccessories { get; set; } = new List<FieldAccessory>();
    }

    // Model cho khung giờ và giá tiền của từng sân
    public class FieldTimeSlot
    {
        [Key]
        public int TimeSlotId { get; set; }

        [Required]
        public int FieldId { get; set; }
        public Field Field { get; set; }

        [Required, MaxLength(50)]
        public string TimeSlotName { get; set; } // Sáng 5h-7h, Chiều 1h-3h, Tối 5h-7h

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Required]
        public decimal Price { get; set; }

        [Required]
        public bool IsActive { get; set; }

        [MaxLength(200)]
        public string Description { get; set; }

        // Navigation properties
        public ICollection<FieldTimeSlotDate> AvailableDates { get; set; }
    }

    // Model cho ngày có sẵn của từng khung giờ
    public class FieldTimeSlotDate
    {
        [Key]
        public int DateId { get; set; }

        [Required]
        public int TimeSlotId { get; set; }
        public FieldTimeSlot TimeSlot { get; set; }

        [Required]
        public DateOnly AvailableDate { get; set; }

        [Required]
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
