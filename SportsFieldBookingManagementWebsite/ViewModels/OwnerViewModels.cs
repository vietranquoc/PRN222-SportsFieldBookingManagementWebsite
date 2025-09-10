using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using SportsFieldBookingManagementWebsite.Models;

namespace SportsFieldBookingManagementWebsite.ViewModels
{
    // Dashboard ViewModel
    public class OwnerDashboardViewModel
    {
        public int TotalFields { get; set; }
        public int TodayBookings { get; set; }
        public int MonthlyBookings { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public List<Booking> RecentBookings { get; set; } = new();
        public List<Accessory> LowStockAccessories { get; set; } = new();
        public List<Review> LowRatingReviews { get; set; } = new();
        public List<Booking> UpcomingExpiredBookings { get; set; } = new();
        public List<Booking> ExpiredBookings { get; set; } = new();
    }

    // Field Management ViewModels
    public class FieldManagementViewModel
    {
        public int FieldId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string SurfaceType { get; set; } = string.Empty;
        public string FieldType { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public bool IsActive { get; set; }
        public double AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public int TodayBookings { get; set; }
        public string? Description { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
    }

    // Schedule Management ViewModels
    public class ScheduleViewModel
    {
        public int FieldId { get; set; }
        public string FieldName { get; set; } = string.Empty;
        public List<TimeSlotScheduleViewModel> TimeSlots { get; set; } = new();
    }

    public class TimeSlotScheduleViewModel
    {
        public int TimeSlotId { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public decimal Price { get; set; }
        public List<DateTime> AvailableDates { get; set; } = new();
        public bool IsActive { get; set; } = true;
    }

    public class FieldCreateViewModel
    {
        [Required(ErrorMessage = "Tên sân là bắt buộc")]
        [StringLength(200, ErrorMessage = "Tên sân không được vượt quá {1} ký tự")]
        [Display(Name = "Tên sân")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mô tả là bắt buộc")]
        [StringLength(1000, ErrorMessage = "Mô tả không được vượt quá {1} ký tự")]
        [Display(Name = "Mô tả")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Địa chỉ là bắt buộc")]
        [StringLength(200, ErrorMessage = "Địa chỉ không được vượt quá {1} ký tự")]
        [Display(Name = "Địa chỉ")]
        public string Location { get; set; } = string.Empty;

        [Required(ErrorMessage = "Loại mặt sân là bắt buộc")]
        [Display(Name = "Loại mặt sân")]
        public string SurfaceType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Loại sân là bắt buộc")]
        [Display(Name = "Loại sân")]
        public string FieldType { get; set; } = string.Empty;

        [Display(Name = "URL ảnh sân")]
        [StringLength(500, ErrorMessage = "URL ảnh không được vượt quá {1} ký tự")]
        public string ImageUrl { get; set; } = string.Empty;

        // Time slots với giá tiền
        public List<TimeSlotPricingViewModel> TimeSlots { get; set; } = new();
    }

    public class TimeSlotPricingViewModel
    {
        [Required(ErrorMessage = "Tên khung giờ là bắt buộc")]
        [Display(Name = "Khung giờ")]
        public string TimeSlotName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Giờ bắt đầu là bắt buộc")]
        [Display(Name = "Giờ bắt đầu")]
        public TimeSpan StartTime { get; set; }

        [Required(ErrorMessage = "Giờ kết thúc là bắt buộc")]
        [Display(Name = "Giờ kết thúc")]
        public TimeSpan EndTime { get; set; }

        [Required(ErrorMessage = "Giá khung giờ là bắt buộc")]
        [Range(0.01, double.MaxValue, ErrorMessage = "Giá phải lớn hơn 0")]
        [Display(Name = "Giá khung giờ (VNĐ)")]
        public decimal PricePerHour { get; set; }

        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;
    }

    public class FieldEditViewModel
    {
        public int FieldId { get; set; }

        [Required(ErrorMessage = "Tên sân là bắt buộc")]
        [StringLength(200, ErrorMessage = "Tên sân không được vượt quá {1} ký tự")]
        [Display(Name = "Tên sân")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mô tả là bắt buộc")]
        [StringLength(1000, ErrorMessage = "Mô tả không được vượt quá {1} ký tự")]
        [Display(Name = "Mô tả")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Địa chỉ là bắt buộc")]
        [StringLength(200, ErrorMessage = "Địa chỉ không được vượt quá {1} ký tự")]
        [Display(Name = "Địa chỉ")]
        public string Location { get; set; } = string.Empty;

        [Required(ErrorMessage = "Loại mặt sân là bắt buộc")]
        [Display(Name = "Loại mặt sân")]
        public string SurfaceType { get; set; } = string.Empty;

        [Required(ErrorMessage = "Loại sân là bắt buộc")]
        [Display(Name = "Loại sân")]
        public string FieldType { get; set; } = string.Empty;

        [Display(Name = "URL ảnh sân")]
        [StringLength(500, ErrorMessage = "URL ảnh không được vượt quá {1} ký tự")]
        public string ImageUrl { get; set; } = string.Empty;

        [Required(ErrorMessage = "Trạng thái là bắt buộc")]
        [Display(Name = "Trạng thái")]
        public bool IsActive { get; set; }

        // Time slots với giá tiền
        public List<TimeSlotPricingViewModel> TimeSlots { get; set; } = new();
    }

    // Accessory Management ViewModels
    public class AccessoryCreateViewModel
    {
        [Required(ErrorMessage = "Tên phụ kiện là bắt buộc")]
        [StringLength(100, ErrorMessage = "Tên phụ kiện không được vượt quá {1} ký tự")]
        [Display(Name = "Tên phụ kiện")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Mô tả")]
        [StringLength(1000, ErrorMessage = "Mô tả không được vượt quá {1} ký tự")]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "URL hình ảnh")]
        [StringLength(500, ErrorMessage = "URL hình ảnh không được vượt quá {1} ký tự")]
        public string ImageUrl { get; set; } = string.Empty;

        [Required(ErrorMessage = "Giá thuê trên trận là bắt buộc")]
        [Range(0, double.MaxValue, ErrorMessage = "Giá thuê không được âm")]
        [Display(Name = "Giá thuê trên trận (VNĐ)")]
        public decimal RentalPrice { get; set; } = 0;

        [Required(ErrorMessage = "Tổng số lượng là bắt buộc")]
        [Range(1, int.MaxValue, ErrorMessage = "Tổng số lượng phải lớn hơn 0")]
        [Display(Name = "Tổng số lượng")]
        public int TotalQuantity { get; set; }

        [Required(ErrorMessage = "Phải chọn ít nhất một sân")]
        [Display(Name = "Danh sách sân")]
        public List<int> FieldIds { get; set; } = new();
    }

    public class AccessoryEditViewModel
    {
        public int AccessoryId { get; set; }

        [Required(ErrorMessage = "Tên phụ kiện là bắt buộc")]
        [StringLength(100, ErrorMessage = "Tên phụ kiện không được vượt quá {1} ký tự")]
        [Display(Name = "Tên phụ kiện")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tổng số lượng là bắt buộc")]
        [Range(1, int.MaxValue, ErrorMessage = "Tổng số lượng phải lớn hơn 0")]
        [Display(Name = "Tổng số lượng")]
        public int TotalQuantity { get; set; }

        [Display(Name = "Giá thuê (VNĐ)")]
        [Range(0, double.MaxValue, ErrorMessage = "Giá thuê không được âm")]
        public decimal RentalPrice { get; set; } = 0;
    }

    // Promotion Management ViewModels
    public class PromotionCreateViewModel
    {
        [Required(ErrorMessage = "Tên ưu đãi là bắt buộc")]
        [StringLength(200, ErrorMessage = "Tên ưu đãi không được vượt quá {1} ký tự")]
        [Display(Name = "Tên ưu đãi")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mô tả là bắt buộc")]
        [StringLength(1000, ErrorMessage = "Mô tả không được vượt quá {1} ký tự")]
        [Display(Name = "Mô tả")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phần trăm giảm giá là bắt buộc")]
        [Range(1, 100, ErrorMessage = "Phần trăm giảm giá phải từ 1 đến 100")]
        [Display(Name = "Phần trăm giảm giá (%)")]
        public decimal DiscountPercentage { get; set; }

        [Required(ErrorMessage = "Ngày bắt đầu là bắt buộc")]
        [Display(Name = "Ngày bắt đầu")]
        public DateTime StartDate { get; set; }

        [Required(ErrorMessage = "Ngày kết thúc là bắt buộc")]
        [Display(Name = "Ngày kết thúc")]
        public DateTime EndDate { get; set; }

        [Required(ErrorMessage = "Số lần sử dụng tối đa là bắt buộc")]
        [Range(1, 100, ErrorMessage = "Số lần sử dụng tối đa phải từ 1 đến 100")]
        [Display(Name = "Số lần sử dụng tối đa")]
        public int MaxUsage { get; set; }

        [Required(ErrorMessage = "Mã ưu đãi là bắt buộc")]
        [StringLength(50, ErrorMessage = "Mã ưu đãi không được vượt quá {1} ký tự")]
        [Display(Name = "Mã ưu đãi")]
        public string Code { get; set; } = string.Empty;

        [Display(Name = "Kích hoạt")]
        public bool IsActive { get; set; } = true;
    }

    // Review Management ViewModel
    public class ReviewManagementViewModel
    {
        public int ReviewId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string FieldName { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;
        public DateTime ReviewDate { get; set; }
        public string? OwnerResponse { get; set; }
        public DateTime? ResponseDate { get; set; }
    }

    // Community Management ViewModel
    public class CommunityManagementViewModel
    {
        public int PostId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public DateTime PostDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public int CommentCount { get; set; }
    }

    public class CommunityCommentViewModel
    {
        public int CommentId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;
        public DateTime CommentDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    // Configuration model for booking settings
    public class BookingSettings
    {
        public int AutoConfirmTimeoutMinutes { get; set; } = 30;
        public int AutoCancelPendingPaymentMinutes { get; set; } = 15;
    }
}
