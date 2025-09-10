using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SportsFieldBookingManagementWebsite.Data;
using SportsFieldBookingManagementWebsite.Models;
using SportsFieldBookingManagementWebsite.Services;
using SportsFieldBookingManagementWebsite.ViewModels;
using System.Security.Claims;

namespace SportsFieldBookingManagementWebsite.Controllers
{
    [Authorize(Roles = "Owner")]
    public class OwnerController : Controller
    {
        private readonly AppDbContext _context;
        private readonly BookingService _bookingService;
        private readonly IConfiguration _configuration;

        public OwnerController(AppDbContext context, BookingService bookingService, IConfiguration configuration)
        {
            _context = context;
            _bookingService = bookingService;
            _configuration = configuration;
        }

        /// <summary>
        /// Helper method to get the current owner's ID from claims
        /// </summary>
        private int? GetCurrentOwnerId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int ownerId))
            {
                return null;
            }
            return ownerId;
        }

        // GET: /Owner/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            // Auto-confirm: với các booking đã thanh toán online (Payment Success) hoặc chọn bank/vnpay,
            // nếu quá thời gian cấu hình vẫn PendingOwner thì tự động Confirmed
            await AutoConfirmPendingOwnerAsync();
            
            // Auto-cancel: hủy các booking PendingPayment hoặc PendingOwner quá cũ
            await AutoCancelOldPendingBookingsAsync();

            // Lấy OwnerId từ User.Identity với xử lý lỗi
            var ownerId = GetCurrentOwnerId();
            if (!ownerId.HasValue)
            {
                // Nếu không thể lấy được user ID, redirect về trang đăng nhập
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            var dashboardData = new OwnerDashboardViewModel
            {
                // Thống kê nhanh
                TotalFields = await _context.Fields.CountAsync(f => f.OwnerId == ownerId.Value),
                TodayBookings = await _context.Bookings
                    .Where(b => b.Field.OwnerId == ownerId.Value && 
                               b.StartTime.Date == DateTime.Today)
                    .CountAsync(),
                MonthlyBookings = await _context.Bookings
                    .Where(b => b.Field.OwnerId == ownerId.Value && 
                               b.StartTime.Month == DateTime.Now.Month)
                    .CountAsync(),
                MonthlyRevenue = await _context.Payments
                    .Where(p => p.Booking.Field.OwnerId == ownerId.Value && 
                               p.PaymentDate.Month == DateTime.Now.Month &&
                               (p.Status == "Success" || p.Status == "Paid"))
                    .SumAsync(p => (decimal?)p.Amount) ?? 0,

                // Booking mới cần xác nhận (chỉ PendingOwner - đã thanh toán hoặc chọn COD/Bank)
                RecentBookings = await _context.Bookings
                    .Include(b => b.Field)
                    .Include(b => b.User)
                    .Where(b => b.Field.OwnerId == ownerId.Value && b.Status == "PendingOwner")
                    .OrderByDescending(b => b.StartTime)
                    .Take(5)
                    .ToListAsync() ?? new List<Booking>(),

                // Cảnh báo - Phụ kiện sắp hết hàng (chỉ của owner hiện tại)
                LowStockAccessories = await _context.Accessories
                    .Include(a => a.FieldAccessories)
                        .ThenInclude(fa => fa.Field)
                    .Where(a => a.IsActive && a.FieldAccessories.Any(fa => fa.Field.OwnerId == ownerId.Value && fa.IsActive) && a.TotalQuantity < 5)
                    .ToListAsync() ?? new List<Accessory>(),

                LowRatingReviews = await _context.Reviews
                    .Include(r => r.Field)
                    .Where(r => r.Field.OwnerId == ownerId.Value && r.Rating < 3)
                    .OrderBy(r => r.Rating)
                    .Take(5)
                    .ToListAsync() ?? new List<Review>(),

                // Booking sắp hết thời gian
                UpcomingExpiredBookings = (await _bookingService.GetUpcomingExpiredBookingsAsync())
                    .Where(b => b.Field.OwnerId == ownerId.Value)
                    .OrderBy(b => b.EndTime)
                    .ToList() ?? new List<Booking>(),

                // Booking đã hết thời gian
                ExpiredBookings = (await _bookingService.GetExpiredBookingsAsync())
                    .Where(b => b.Field.OwnerId == ownerId.Value)
                    .OrderByDescending(b => b.EndTime)
                    .ToList() ?? new List<Booking>()
            };

            return View(dashboardData);
        }



        // GET: /Owner/Fields
        public async Task<IActionResult> Fields()
        {
            // Lấy OwnerId từ User.Identity với xử lý lỗi
            var ownerId = GetCurrentOwnerId();
            if (!ownerId.HasValue)
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            var fields = await _context.Fields
                .Include(f => f.Reviews)
                .Include(f => f.Bookings)
                .Where(f => f.OwnerId == ownerId.Value)
                .Select(f => new FieldManagementViewModel
                {
                    FieldId = f.FieldId,
                    Name = f.Name,
                    Location = f.Location,
                    Price = 0, // Giá mặc định, sẽ được hiển thị từ FieldTimeSlot
                    SurfaceType = f.SurfaceType,
                    FieldType = f.FieldType,
                    IsActive = f.IsActive,
                    AverageRating = f.Reviews != null && f.Reviews.Any() ? f.Reviews.Average(r => r.Rating) : 0,
                    ReviewCount = f.Reviews != null ? f.Reviews.Count : 0,
                    TodayBookings = f.Bookings != null ? f.Bookings.Count(b => 
                        b.Status != "Cancelled" && 
                        b.StartTime.Date == DateTime.Today) : 0,
                    Description = f.Description,
                    ImageUrl = string.IsNullOrEmpty(f.ImageUrl) ? string.Empty : f.ImageUrl.Trim()
                })
                .ToListAsync();

            return View(fields);
        }

        // GET: /Owner/Fields/Create
        public IActionResult CreateField()
        {
            var model = new FieldCreateViewModel
            {
                // Khởi tạo các khung giờ mặc định
                TimeSlots = new List<TimeSlotPricingViewModel>
                {
                    new TimeSlotPricingViewModel 
                    { 
                        TimeSlotName = "Sáng 5h-7h", 
                        StartTime = new TimeSpan(5, 0, 0), 
                        EndTime = new TimeSpan(7, 0, 0),
                        PricePerHour = 0,
                        IsActive = true
                    },
                    new TimeSlotPricingViewModel 
                    { 
                        TimeSlotName = "Sáng 7h-9h", 
                        StartTime = new TimeSpan(7, 0, 0), 
                        EndTime = new TimeSpan(9, 0, 0),
                        PricePerHour = 0,
                        IsActive = true
                    },
                    new TimeSlotPricingViewModel 
                    { 
                        TimeSlotName = "Sáng 9h-11h", 
                        StartTime = new TimeSpan(9, 0, 0), 
                        EndTime = new TimeSpan(11, 0, 0),
                        PricePerHour = 0,
                        IsActive = true
                    },
                    new TimeSlotPricingViewModel 
                    { 
                        TimeSlotName = "Chiều 13h-15h", 
                        StartTime = new TimeSpan(13, 0, 0), 
                        EndTime = new TimeSpan(15, 0, 0),
                        PricePerHour = 0,
                        IsActive = true
                    },
                    new TimeSlotPricingViewModel 
                    { 
                        TimeSlotName = "Chiều 15h-17h", 
                        StartTime = new TimeSpan(15, 0, 0), 
                        EndTime = new TimeSpan(17, 0, 0),
                        PricePerHour = 0,
                        IsActive = true
                    },
                    new TimeSlotPricingViewModel 
                    { 
                        TimeSlotName = "Tối 17h-19h", 
                        StartTime = new TimeSpan(17, 0, 0), 
                        EndTime = new TimeSpan(19, 0, 0),
                        PricePerHour = 0,
                        IsActive = true
                    },
                    new TimeSlotPricingViewModel 
                    { 
                        TimeSlotName = "Tối 19h-21h", 
                        StartTime = new TimeSpan(19, 0, 0), 
                        EndTime = new TimeSpan(21, 0, 0),
                        PricePerHour = 0,
                        IsActive = true
                    },
                    new TimeSlotPricingViewModel 
                    { 
                        TimeSlotName = "Tối 21h-23h", 
                        StartTime = new TimeSpan(21, 0, 0), 
                        EndTime = new TimeSpan(23, 0, 0),
                        PricePerHour = 0,
                        IsActive = true
                    }
                }
            };

            return View(model);
        }

        // POST: /Owner/Fields/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateField(FieldCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Lấy OwnerId từ User.Identity với xử lý lỗi
                var ownerId = GetCurrentOwnerId();
                if (!ownerId.HasValue)
                {
                    TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                    return RedirectToAction("Login", "Auth");
                }

                try
                {
                    var field = new Field
                    {
                        Name = model.Name,
                        Description = model.Description,
                        Location = model.Location,
                        ImageUrl = model.ImageUrl ?? string.Empty,
                        SurfaceType = model.SurfaceType,
                        FieldType = model.FieldType,
                        IsActive = true,
                        OwnerId = ownerId.Value
                    };

                    _context.Fields.Add(field);
                    await _context.SaveChangesAsync();

                    // Tạo các time slots với giá tiền
                    foreach (var timeSlot in model.TimeSlots.Where(ts => ts.IsActive))
                    {
                         var fieldTimeSlot = new FieldTimeSlot
                         {
                             FieldId = field.FieldId,
                             TimeSlotName = timeSlot.TimeSlotName,
                             StartTime = timeSlot.StartTime,
                             EndTime = timeSlot.EndTime,
                             Price = timeSlot.PricePerHour,
                             IsActive = timeSlot.IsActive,
                             Description = timeSlot.Description ?? string.Empty
                         };

                        _context.FieldTimeSlots.Add(fieldTimeSlot);
                    }

                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "Tạo sân mới thành công!";
                    return RedirectToAction(nameof(Fields));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Có lỗi xảy ra khi tạo sân. Vui lòng thử lại!");
                    // Log error for debugging
                    System.Diagnostics.Debug.WriteLine($"Error creating field: {ex.Message}");
                }
            }

            return View(model);
        }

        // GET: /Owner/Fields/Edit/{id}
        public async Task<IActionResult> EditField(int id)
        {
            var ownerId = GetCurrentOwnerId();
            if (!ownerId.HasValue)
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            var field = await _context.Fields
                .FirstOrDefaultAsync(f => f.FieldId == id && f.OwnerId == ownerId.Value);

            if (field == null)
            {
                return NotFound();
            }

            var model = new FieldEditViewModel
            {
                FieldId = field.FieldId,
                Name = field.Name,
                Description = field.Description,
                Location = field.Location,
                ImageUrl = string.IsNullOrEmpty(field.ImageUrl) ? string.Empty : field.ImageUrl,
                SurfaceType = field.SurfaceType,
                FieldType = field.FieldType,
                IsActive = field.IsActive
            };

            return View(model);
        }

        // POST: /Owner/Fields/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditField(int id, FieldEditViewModel model)
        {
            if (id != model.FieldId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var ownerId = GetCurrentOwnerId();
                if (!ownerId.HasValue)
                {
                    TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                    return RedirectToAction("Login", "Auth");
                }

                var field = await _context.Fields
                    .FirstOrDefaultAsync(f => f.FieldId == id && f.OwnerId == ownerId.Value);

                if (field == null)
                {
                    return NotFound();
                }

                // DEBUG: Log giá trị ImageUrl trước khi lưu
                Console.WriteLine($"ImageUrl before save: {model.ImageUrl}");

                field.Name = model.Name;
                field.Description = model.Description;
                field.Location = model.Location;
                field.ImageUrl = model.ImageUrl ?? string.Empty;
                field.SurfaceType = model.SurfaceType;
                field.FieldType = model.FieldType;
                field.IsActive = model.IsActive;

                try
                {
                    await _context.SaveChangesAsync();

                    // DEBUG: Log giá trị ImageUrl sau khi lưu
                    var savedField = await _context.Fields.FindAsync(id);
                    Console.WriteLine($"ImageUrl after save: {savedField?.ImageUrl}");

                    TempData["SuccessMessage"] = "Cập nhật sân thành công!";
                    return RedirectToAction(nameof(Fields));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Có lỗi xảy ra khi cập nhật sân. Vui lòng thử lại!");

                    Console.WriteLine($"Error updating field: {ex.Message}");
                    Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                }
            }

            // DEBUG: Log ModelState errors
            foreach (var error in ModelState)
            {
                if (error.Value.Errors.Count > 0)
                {
                    Console.WriteLine($"ModelState Error - {error.Key}: {string.Join(", ", error.Value.Errors.Select(e => e.ErrorMessage))}");
                }
            }

            return View(model);
        }

        // GET: /Owner/Bookings
        public async Task<IActionResult> Bookings()
        {
            // Auto-confirm: với các booking đã thanh toán online (Payment Success) hoặc chọn bank/vnpay,
            // nếu quá thời gian cấu hình vẫn PendingOwner thì tự động Confirmed
            await AutoConfirmPendingOwnerAsync();
            
            // Auto-cancel: hủy các booking PendingPayment hoặc PendingOwner quá cũ
            await AutoCancelOldPendingBookingsAsync();

            // Lấy OwnerId từ User.Identity với xử lý lỗi
            var ownerId = GetCurrentOwnerId();
            if (!ownerId.HasValue)
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            var bookings = await _context.Bookings
                .Include(b => b.Field)
                .Include(b => b.User)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .Include(b => b.Payments)
                .Where(b => b.Field.OwnerId == ownerId.Value)
                .OrderByDescending(b => b.StartTime)
                .ToListAsync();

            return View(bookings);
        }

        private async Task AutoConfirmPendingOwnerAsync()
        {
            var settings = _configuration.GetSection("BookingSettings").Get<BookingSettings>() ?? new BookingSettings();
            var threshold = DateTime.Now.AddMinutes(-settings.AutoConfirmTimeoutMinutes);
            
            var toConfirm = await _context.Bookings
                .Include(b => b.Payments)
                .Where(b => b.Status == "PendingOwner" && b.StartTime > DateTime.Now)
                .Where(b =>
                    // Có thanh toán online thành công
                    b.Payments.Any(p => p.Status == "Success" || p.Status == "Paid") ||
                    // Hoặc là phương thức bank/vnpay đã chọn và quá thời gian cấu hình
                    b.Payments.Any(p => p.Status == "Pending" && p.PaymentDate <= threshold)
                )
                .ToListAsync();

            if (toConfirm.Count == 0)
            {
                return;
            }

            foreach (var b in toConfirm)
            {
                b.Status = "Confirmed";
            }

            await _context.SaveChangesAsync();
            
            // Log auto-confirm activity (có thể thay bằng proper logging sau)
            if (toConfirm.Count > 0)
            {
                Console.WriteLine($"Auto-confirmed {toConfirm.Count} bookings after {settings.AutoConfirmTimeoutMinutes} minutes");
            }
        }

        private async Task AutoCancelOldPendingBookingsAsync()
        {
            var settings = _configuration.GetSection("BookingSettings").Get<BookingSettings>() ?? new BookingSettings();
            var cancelThreshold = DateTime.Now.AddMinutes(-settings.AutoCancelPendingPaymentMinutes);
            
            var bookingsToCancel = new List<Booking>();
            
            // Case 1: Hủy PendingPayment bookings - chờ thanh toán quá lâu
            var pendingPaymentBookings = await _context.Bookings
                .Include(b => b.Payments)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .Where(b => b.Status == "PendingPayment" && 
                           b.StartTime > DateTime.Now) // Chỉ hủy booking chưa đến giờ
                .ToListAsync();

            foreach (var booking in pendingPaymentBookings)
            {
                // Nếu không có payment nào hoặc chỉ có payment pending quá cũ
                var hasValidPayment = booking.Payments?.Any(p => 
                    p.Status == "Success" || p.Status == "Paid" || 
                    (p.Status == "Pending" && p.PaymentDate > cancelThreshold)) == true;
                
                if (!hasValidPayment)
                {
                    bookingsToCancel.Add(booking);
                }
            }

            // Case 2: Hủy PendingOwner bookings - chờ xác nhận quá lâu mà không có thanh toán thành công
            var pendingOwnerBookings = await _context.Bookings
                .Include(b => b.Payments)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .Where(b => b.Status == "PendingOwner" && 
                           b.StartTime > DateTime.Now) // Chỉ hủy booking chưa đến giờ
                .ToListAsync();

            foreach (var booking in pendingOwnerBookings)
            {
                // Hủy nếu không có thanh toán thành công và chỉ có payment pending quá cũ
                var hasSuccessPayment = booking.Payments?.Any(p => p.Status == "Success" || p.Status == "Paid") == true;
                var hasOldPendingPayment = booking.Payments?.Any(p => 
                    p.Status == "Pending" && p.PaymentDate <= cancelThreshold) == true;
                
                if (!hasSuccessPayment && hasOldPendingPayment)
                {
                    bookingsToCancel.Add(booking);
                }
            }

            if (bookingsToCancel.Count == 0)
            {
                return;
            }

            // Thực hiện hủy booking
            foreach (var booking in bookingsToCancel)
            {
                booking.Status = "Cancelled";
                
                // Trả lại phụ kiện về kho nếu có
                if (booking.BookingDetails?.Any() == true)
                {
                    foreach (var detail in booking.BookingDetails)
                    {
                        if (detail.Accessory != null)
                        {
                            // Cập nhật số lượng trong FieldAccessory
                            var fieldAccessory = await _context.FieldAccessories
                                .FirstOrDefaultAsync(fa => fa.AccessoryId == detail.AccessoryId && fa.FieldId == booking.FieldId);
                            
                            if (fieldAccessory != null)
                            {
                                fieldAccessory.Quantity += detail.Quantity;
                            }
                        }
                    }
                }

                // Cập nhật trạng thái payment thành Cancelled
                if (booking.Payments?.Any() == true)
                {
                    foreach (var payment in booking.Payments.Where(p => p.Status == "Pending"))
                    {
                        payment.Status = "Cancelled";
                    }
                }
            }

            await _context.SaveChangesAsync();
            
            // Log auto-cancel activity
            Console.WriteLine($"Auto-cancelled {bookingsToCancel.Count} old pending bookings after {settings.AutoCancelPendingPaymentMinutes} minutes");
        }

        // POST: /Owner/Bookings/Confirm/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmBooking(int id)
        {
            // Lấy OwnerId từ User.Identity
            var ownerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var booking = await _context.Bookings
                .Include(b => b.Field)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.Field.OwnerId == ownerId);

            if (booking == null)
            {
                return NotFound();
            }

            booking.Status = "Confirmed";
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Xác nhận booking thành công!";
            return RedirectToAction(nameof(Bookings));
        }

        // POST: /Owner/Bookings/Cancel/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelBooking(int id)
        {
            // Lấy OwnerId từ User.Identity
            var ownerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var booking = await _context.Bookings
                .Include(b => b.Field)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.Field.OwnerId == ownerId);

            if (booking == null)
            {
                return NotFound();
            }

            // Gọi service để hủy booking và trả lại phụ kiện
            var result = await _bookingService.CancelBookingByOwnerAsync(booking.BookingId);

            if (result.IsSuccess)
            {
                TempData["SuccessMessage"] = "Hủy booking thành công! Phụ kiện đã được trả lại vào kho.";
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction(nameof(Bookings));
        }

        // POST: /Owner/Bookings/Complete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteBooking(int id)
        {
            // Lấy OwnerId từ User.Identity
            var ownerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var booking = await _context.Bookings
                .Include(b => b.Field)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.Field.OwnerId == ownerId);

            if (booking == null)
            {
                return NotFound();
            }

            // Gọi service để hoàn thành booking và trả lại phụ kiện
            var result = await _bookingService.CompleteBookingAsync(booking.BookingId);

            if (result.IsSuccess)
            {
                TempData["SuccessMessage"] = "Hoàn thành booking thành công! Phụ kiện đã được trả lại vào kho.";
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction(nameof(Bookings));
        }

        // POST: /Owner/Bookings/MarkPaymentReceived/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkPaymentReceived(int id)
        {
            // Lấy OwnerId từ User.Identity
            var ownerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var booking = await _context.Bookings
                .Include(b => b.Field)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.Field.OwnerId == ownerId);

            if (booking == null)
            {
                return NotFound();
            }

            var pendingPayment = booking.Payments?.FirstOrDefault(p => p.Status == "Pending");
            if (pendingPayment == null)
            {
                TempData["ErrorMessage"] = "Không có khoản thanh toán đang chờ cho booking này.";
                return RedirectToAction(nameof(Bookings));
            }

            pendingPayment.Status = "Paid";
            pendingPayment.PaymentDate = DateTime.Now;

            // Nếu booking vẫn Pending, chuyển sang Confirmed khi đã nhận tiền tại sân
            if (booking.Status == "Pending")
            {
                booking.Status = "Confirmed";
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đã ghi nhận thanh toán tại sân.";
            return RedirectToAction(nameof(Bookings));
        }

        // GET: /Owner/Accessories
        public async Task<IActionResult> Accessories()
        {
            // Lấy OwnerId từ User.Identity với xử lý lỗi
            var ownerId = GetCurrentOwnerId();
            if (!ownerId.HasValue)
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            // Lấy accessories thuộc về các sân của owner hiện tại và đang hoạt động
            var accessories = await _context.Accessories
                .Include(a => a.FieldAccessories)
                    .ThenInclude(fa => fa.Field)
                .Where(a => a.IsActive && a.FieldAccessories.Any(fa => fa.Field.OwnerId == ownerId.Value && fa.IsActive))
                .OrderBy(a => a.Name)
                .ToListAsync();

            return View(accessories);
        }

        // GET: /Owner/Accessories/Create
        public async Task<IActionResult> CreateAccessory()
        {
            // Lấy OwnerId từ User.Identity với xử lý lỗi
            var ownerId = GetCurrentOwnerId();
            if (!ownerId.HasValue)
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            // Lấy danh sách sân của owner để chọn
            var fields = await _context.Fields
                .Where(f => f.OwnerId == ownerId.Value && f.IsActive)
                .Select(f => new { f.FieldId, f.Name })
                .ToListAsync();

            if (!fields.Any())
            {
                TempData["ErrorMessage"] = "Bạn cần có ít nhất một sân hoạt động để thêm phụ kiện.";
                return RedirectToAction("Fields");
            }

            ViewBag.Fields = fields;
            
            // Trả về model mặc định
            var model = new AccessoryCreateViewModel();
            return View(model);
        }

        // POST: /Owner/Accessories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAccessory(AccessoryCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Lấy OwnerId từ User.Identity với xử lý lỗi
                var ownerId = GetCurrentOwnerId();
                if (!ownerId.HasValue)
                {
                    TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                    return RedirectToAction("Login", "Auth");
                }

                // Kiểm tra các field có thuộc về owner hiện tại không
                var fields = await _context.Fields
                    .Where(f => model.FieldIds.Contains(f.FieldId) && f.OwnerId == ownerId.Value)
                    .ToListAsync();
                
                if (!fields.Any())
                {
                    TempData["ErrorMessage"] = "Không có sân nào hợp lệ hoặc bạn không có quyền thêm phụ kiện cho các sân này.";
                    return RedirectToAction(nameof(Accessories));
                }

                // Tạo phụ kiện mới
                var accessory = new Accessory
                {
                    Name = model.Name,
                    Description = model.Description ?? "",
                    ImageUrl = model.ImageUrl ?? "",
                    TotalQuantity = model.TotalQuantity * fields.Count, // Tổng = số lượng × số sân
                    RentalPrice = model.RentalPrice,
                    IsActive = true
                };

                _context.Accessories.Add(accessory);
                await _context.SaveChangesAsync(); // Lưu để lấy AccessoryId

                // Tạo quan hệ với các sân - mỗi sân có số lượng bằng input
                foreach (var field in fields)
                {
                    var fieldAccessory = new FieldAccessory
                    {
                        FieldId = field.FieldId,
                        AccessoryId = accessory.AccessoryId,
                        Quantity = model.TotalQuantity, // Mỗi sân có số lượng bằng input
                        IsActive = true
                    };

                    _context.FieldAccessories.Add(fieldAccessory);
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã tạo phụ kiện '{model.Name}' cho {fields.Count} sân thành công!";
                return RedirectToAction(nameof(Accessories));
            }

            // Nếu validation fail, cần load lại danh sách fields
            var ownerIdForView = GetCurrentOwnerId();
            if (ownerIdForView.HasValue)
            {
                var fields = await _context.Fields
                    .Where(f => f.OwnerId == ownerIdForView.Value && f.IsActive)
                    .Select(f => new { f.FieldId, f.Name })
                    .ToListAsync();
                ViewBag.Fields = fields;
            }

            return View(model);
        }

        // POST: /Owner/Accessories/CreateAjax - API endpoint cho AJAX request
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAccessoryAjax(AccessoryCreateViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();
                    
                    return Json(new { success = false, message = "Dữ liệu không hợp lệ", errors = errors });
                }

                // Lấy OwnerId từ User.Identity với xử lý lỗi
                var ownerId = GetCurrentOwnerId();
                if (!ownerId.HasValue)
                {
                    return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn" });
                }

                // Kiểm tra các field có thuộc về owner hiện tại không
                var fields = await _context.Fields
                    .Where(f => model.FieldIds.Contains(f.FieldId) && f.OwnerId == ownerId.Value)
                    .ToListAsync();
                
                if (!fields.Any())
                {
                    return Json(new { success = false, message = "Không có sân nào hợp lệ hoặc bạn không có quyền thêm phụ kiện cho các sân này." });
                }

                // Tạo phụ kiện mới
                var accessory = new Accessory
                {
                    Name = model.Name,
                    Description = model.Description ?? "",
                    ImageUrl = model.ImageUrl ?? "",
                    TotalQuantity = model.TotalQuantity * fields.Count, // Tổng = số lượng × số sân
                    RentalPrice = model.RentalPrice,
                    IsActive = true
                };

                _context.Accessories.Add(accessory);
                await _context.SaveChangesAsync(); // Lưu để lấy AccessoryId

                // Tạo quan hệ với các sân - mỗi sân có số lượng bằng input
                foreach (var field in fields)
                {
                    var fieldAccessory = new FieldAccessory
                    {
                        FieldId = field.FieldId,
                        AccessoryId = accessory.AccessoryId,
                        Quantity = model.TotalQuantity, // Mỗi sân có số lượng bằng input
                        IsActive = true
                    };

                    _context.FieldAccessories.Add(fieldAccessory);
                }

                await _context.SaveChangesAsync();

                return Json(new { 
                    success = true, 
                    message = $"Đã tạo phụ kiện '{model.Name}' cho {fields.Count} sân thành công!" 
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra khi tạo phụ kiện: " + ex.Message });
            }
        }

        // GET: /Owner/Accessories/Edit/{id}
        public async Task<IActionResult> EditAccessory(int id)
        {
            // Lấy OwnerId từ User.Identity với xử lý lỗi
            var ownerId = GetCurrentOwnerId();
            if (!ownerId.HasValue)
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            // Kiểm tra accessory có thuộc về owner hiện tại không
            var accessory = await _context.Accessories
                .Include(a => a.FieldAccessories)
                    .ThenInclude(fa => fa.Field)
                .FirstOrDefaultAsync(a => a.AccessoryId == id && a.FieldAccessories.Any(fa => fa.Field.OwnerId == ownerId.Value && fa.IsActive));
            
            if (accessory == null)
            {
                TempData["ErrorMessage"] = "Phụ kiện không tồn tại hoặc bạn không có quyền chỉnh sửa.";
                return RedirectToAction(nameof(Accessories));
            }

            var model = new AccessoryEditViewModel
            {
                AccessoryId = accessory.AccessoryId,
                Name = accessory.Name,
                TotalQuantity = accessory.TotalQuantity,
                RentalPrice = accessory.RentalPrice
            };

            return View(model);
        }

        // POST: /Owner/Accessories/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAccessory(int id, AccessoryEditViewModel model)
        {
            if (id != model.AccessoryId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                // Lấy OwnerId từ User.Identity với xử lý lỗi
                var ownerId = GetCurrentOwnerId();
                if (!ownerId.HasValue)
                {
                    TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                    return RedirectToAction("Login", "Auth");
                }

                // Kiểm tra accessory có thuộc về owner hiện tại không
                var accessory = await _context.Accessories
                    .Include(a => a.FieldAccessories)
                    .FirstOrDefaultAsync(a => a.AccessoryId == id && a.FieldAccessories.Any(fa => fa.Field.OwnerId == ownerId.Value && fa.IsActive));
                
                if (accessory == null)
                {
                    TempData["ErrorMessage"] = "Phụ kiện không tồn tại hoặc bạn không có quyền chỉnh sửa.";
                    return RedirectToAction(nameof(Accessories));
                }

                accessory.Name = model.Name;
                accessory.TotalQuantity = model.TotalQuantity;
                accessory.RentalPrice = model.RentalPrice;

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Cập nhật phụ kiện thành công!";
                return RedirectToAction(nameof(Accessories));
            }

            return View(model);
        }

        // GET: /Owner/Promotions
        public async Task<IActionResult> Promotions()
        {
            // Lấy OwnerId từ User.Identity
            var ownerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var promotions = await _context.Promotions
                .Where(p => p.OwnerId == ownerId)
                .OrderByDescending(p => p.StartDate)
                .ToListAsync();

            return View(promotions);
        }

        // GET: /Owner/Promotions/Create
        public IActionResult CreatePromotion()
        {
            return View();
        }

        // POST: /Owner/Promotions/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreatePromotion(PromotionCreateViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Lấy OwnerId từ User.Identity
                var ownerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

                var promotion = new Promotion
                {
                    Name = model.Name,
                    Description = model.Description,
                    DiscountPercentage = model.DiscountPercentage,
                    StartDate = model.StartDate,
                    EndDate = model.EndDate,
                    MaxUsage = model.MaxUsage,
                    CurrentUsage = 0,
                    Code = model.Code,
                    IsActive = true,
                    OwnerId = ownerId
                };

                _context.Promotions.Add(promotion);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Tạo ưu đãi mới thành công!";
                return RedirectToAction(nameof(Promotions));
            }

            return View(model);
        }

        // GET: /Owner/Reviews
        public async Task<IActionResult> Reviews()
        {
            // Lấy OwnerId từ User.Identity
            var ownerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var reviews = await _context.Reviews
                .Include(r => r.Field)
                .Include(r => r.User)
                .Where(r => r.Field.OwnerId == ownerId)
                .OrderByDescending(r => r.ReviewDate)
                .ToListAsync();

            return View(reviews);
        }

        // GET: /Owner/Community
        public async Task<IActionResult> Community()
        {
            var posts = await _context.CommunityPosts
                .Include(cp => cp.User)
                .Include(cp => cp.CommunityComments)
                .OrderByDescending(cp => cp.PostDate)
                .ToListAsync();

            return View(posts);
        }

        // POST: /Owner/Reviews/Respond
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RespondToReview(int reviewId, string response)
        {
            try
            {
                var review = await _context.Reviews
                    .Include(r => r.Field)
                    .FirstOrDefaultAsync(r => r.ReviewId == reviewId);

                if (review == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy đánh giá" });
                }

                // Kiểm tra quyền sở hữu
                var ownerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
                if (review.Field.OwnerId != ownerId)
                {
                    return Json(new { success = false, message = "Bạn không có quyền phản hồi đánh giá này" });
                }

                review.OwnerResponse = response;
                review.ResponseDate = DateTime.Now;

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Phản hồi thành công" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        // GET: /Owner/Bookings/Details/{id}
        public async Task<IActionResult> ViewBookingDetails(int id)
        {
            // Lấy OwnerId từ User.Identity
            var ownerId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

            var booking = await _context.Bookings
                .Include(b => b.Field)
                .Include(b => b.User)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.Field.OwnerId == ownerId);

            if (booking == null)
            {
                return NotFound();
            }

            return View(booking);
        }

        // POST: /Owner/Accessories/AdjustStock
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdjustStock(int accessoryId, int stockChange, string note)
        {
            try
            {
                var accessory = await _context.Accessories
                    .Include(a => a.FieldAccessories)
                    .FirstOrDefaultAsync(a => a.AccessoryId == accessoryId);
                
                if (accessory == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy phụ kiện" });
                }

                // Cập nhật tổng số lượng
                accessory.TotalQuantity += stockChange;
                if (accessory.TotalQuantity < 0)
                {
                    accessory.TotalQuantity = 0;
                }

                // Cập nhật số lượng tại từng sân (chia đều)
                if (accessory.FieldAccessories?.Any() == true)
                {
                    var quantityPerField = accessory.TotalQuantity / accessory.FieldAccessories.Count;
                    foreach (var fieldAccessory in accessory.FieldAccessories)
                    {
                        fieldAccessory.Quantity = quantityPerField;
                    }
                }

                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Cập nhật tồn kho thành công" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        // GET: /Owner/Schedule/{fieldId}
        public async Task<IActionResult> Schedule(int fieldId)
        {
            // Lấy OwnerId từ User.Identity với xử lý lỗi
            var ownerId = GetCurrentOwnerId();
            if (!ownerId.HasValue)
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            // Kiểm tra sân có thuộc về owner này không
            var field = await _context.Fields
                .FirstOrDefaultAsync(f => f.FieldId == fieldId && f.OwnerId == ownerId.Value);

            if (field == null)
            {
                return NotFound();
            }

            // Redirect đến trang quản lý lịch trình
            return RedirectToAction("CreateSchedule", "Owner", new { fieldId = fieldId });
        }

        // GET: /Owner/CreateSchedule/{fieldId}
        public async Task<IActionResult> CreateSchedule(int fieldId)
        {
            // Lấy OwnerId từ User.Identity với xử lý lỗi
            var ownerId = GetCurrentOwnerId();
            if (!ownerId.HasValue)
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            // Kiểm tra sân có thuộc về owner này không
            var field = await _context.Fields
                .FirstOrDefaultAsync(f => f.FieldId == fieldId && f.OwnerId == ownerId.Value);

            if (field == null)
            {
                return NotFound();
            }

            // Lấy các time slots hiện có của sân
            var existingTimeSlots = await _context.FieldTimeSlots
                .Where(ts => ts.FieldId == fieldId)
                .Include(ts => ts.AvailableDates)
                .OrderBy(ts => ts.StartTime)
                .ToListAsync();

            var model = new ScheduleViewModel
            {
                FieldId = field.FieldId,
                FieldName = field.Name,
                TimeSlots = existingTimeSlots.Select(ts => new TimeSlotScheduleViewModel
                {
                    TimeSlotId = ts.TimeSlotId,
                    StartTime = ts.StartTime,
                    EndTime = ts.EndTime,
                    Price = ts.Price,
                    IsActive = ts.IsActive,
                    AvailableDates = ts.AvailableDates != null
                        ? ts.AvailableDates
                            .Where(ad => ad.IsActive)
                            .Select(ad => ad.AvailableDate.ToDateTime(TimeOnly.MinValue))
                            .ToList()
                        : new List<DateTime>()
                }).ToList()
            };



            // Nếu chưa có time slots, tạo mặc định
            if (!model.TimeSlots.Any())
            {
                model.TimeSlots = new List<TimeSlotScheduleViewModel>
                {
                    new TimeSlotScheduleViewModel
                    {
                        StartTime = new TimeSpan(6, 0, 0), // 6:00 AM
                        EndTime = new TimeSpan(22, 0, 0),  // 10:00 PM
                        Price = 0, // Giá cố định mặc định, có thể cập nhật sau
                        AvailableDates = new List<DateTime>()
                    }
                };
            }

            return View(model);
        }

        // POST: /Owner/CreateSchedule
        [HttpPost]
        public async Task<IActionResult> CreateSchedule(ScheduleViewModel model)
        {
            try
            {


                // Lấy OwnerId từ User.Identity với xử lý lỗi
                var ownerId = GetCurrentOwnerId();
                if (!ownerId.HasValue)
                {
                    TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                    return RedirectToAction("Login", "Auth");
                }

                // Kiểm tra sân có thuộc về owner này không
                var field = await _context.Fields
                    .FirstOrDefaultAsync(f => f.FieldId == model.FieldId && f.OwnerId == ownerId.Value);

                if (field == null)
                {
                    return NotFound();
                }

                // Xóa các time slots cũ
                var existingTimeSlots = await _context.FieldTimeSlots
                    .Where(ts => ts.FieldId == model.FieldId)
                    .Include(ts => ts.AvailableDates)
                    .ToListAsync();

                // Xóa tất cả available dates cũ
                foreach (var timeSlot in existingTimeSlots)
                {
                    if (timeSlot.AvailableDates != null)
                    {
                        _context.FieldTimeSlotDates.RemoveRange(timeSlot.AvailableDates);
                    }
                }
                _context.FieldTimeSlots.RemoveRange(existingTimeSlots);

                // Tạo time slots mới
                foreach (var timeSlot in model.TimeSlots)
                {
                    var newTimeSlot = new FieldTimeSlot
                    {
                        FieldId = model.FieldId,
                        StartTime = timeSlot.StartTime,
                        EndTime = timeSlot.EndTime,
                        IsActive = timeSlot.IsActive,
                        TimeSlotName = $"Khung giờ {timeSlot.StartTime:hh\\:mm} - {timeSlot.EndTime:hh\\:mm}",
                        Price = timeSlot.Price, // Lấy giá cố định từ form
                        Description = "Khung giờ được tạo từ quản lý lịch trình"
                    };

                    _context.FieldTimeSlots.Add(newTimeSlot);
                    await _context.SaveChangesAsync(); // Lưu để lấy TimeSlotId

                    // Tạo available dates cho time slot này
                    if (timeSlot.AvailableDates != null && timeSlot.AvailableDates.Any())
                    {
                        foreach (var date in timeSlot.AvailableDates)
                        {
                            var availableDate = new FieldTimeSlotDate
                            {
                                TimeSlotId = newTimeSlot.TimeSlotId,
                                AvailableDate = DateOnly.FromDateTime(date),
                                IsActive = true
                            };
                            _context.FieldTimeSlotDates.Add(availableDate);
                        }
                    }
                }

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Lịch trình đã được lưu thành công!";
                return RedirectToAction("Fields", "Owner");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi lưu lịch trình: " + ex.Message;
                return RedirectToAction("CreateSchedule", "Owner", new { fieldId = model.FieldId });
            }
        }

        // GET: /Owner/GetOwnerFields - API endpoint để lấy danh sách sân của owner
        [HttpGet]
        public async Task<IActionResult> GetOwnerFields()
        {
            try
            {
                var ownerId = GetCurrentOwnerId();
                if (!ownerId.HasValue)
                {
                    return Unauthorized();
                }

                var fields = await _context.Fields
                    .Where(f => f.OwnerId == ownerId.Value && f.IsActive)
                    .Select(f => new { f.FieldId, f.Name })
                    .OrderBy(f => f.Name)
                    .ToListAsync();

                return Json(fields);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Có lỗi xảy ra khi lấy danh sách sân: " + ex.Message });
            }
        }

        // POST: /Owner/DeleteAccessory - Ẩn phụ kiện (set IsActive = false)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccessory(int id)
        {
            try
            {
                var ownerId = GetCurrentOwnerId();
                if (!ownerId.HasValue)
                {
                    return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn" });
                }

                // Tìm phụ kiện và kiểm tra quyền sở hữu
                var accessory = await _context.Accessories
                    .Include(a => a.FieldAccessories)
                    .FirstOrDefaultAsync(a => a.AccessoryId == id && a.FieldAccessories.Any(fa => fa.Field.OwnerId == ownerId.Value && fa.IsActive));

                if (accessory == null)
                {
                    return Json(new { success = false, message = "Phụ kiện không tồn tại hoặc bạn không có quyền xóa" });
                }

                // Kiểm tra xem phụ kiện có đang được sử dụng trong booking nào không
                var hasActiveBookings = await _context.BookingDetails
                    .AnyAsync(bd => bd.AccessoryId == id);

                if (hasActiveBookings)
                {
                    return Json(new { success = false, message = "Không thể ẩn phụ kiện đang được sử dụng trong các booking" });
                }

                // Thay vì xóa, set IsActive = false
                accessory.IsActive = false;
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Đã ẩn phụ kiện thành công" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra khi ẩn phụ kiện: " + ex.Message });
            }
        }

        // POST: /Owner/DeleteField - Ẩn sân bóng (set IsActive = false)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteField(int id)
        {
            try
            {
                var ownerId = GetCurrentOwnerId();
                if (!ownerId.HasValue)
                {
                    return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn" });
                }

                // Tìm sân và kiểm tra quyền sở hữu
                var field = await _context.Fields
                    .Include(f => f.Bookings)
                    .Include(f => f.FieldAccessories)
                    .FirstOrDefaultAsync(f => f.FieldId == id && f.OwnerId == ownerId.Value);

                if (field == null)
                {
                    return Json(new { success = false, message = "Sân không tồn tại hoặc bạn không có quyền xóa" });
                }

                // Kiểm tra xem sân có booking nào đang hoạt động không
                var hasActiveBookings = await _context.Bookings
                    .AnyAsync(b => b.FieldId == id && 
                                 (b.Status == "Confirmed" || b.Status == "PendingOwner" || b.Status == "PendingPayment"));

                if (hasActiveBookings)
                {
                    return Json(new { success = false, message = "Không thể ẩn sân đang có booking hoạt động" });
                }

                // Ẩn tất cả phụ kiện của sân
                if (field.FieldAccessories != null && field.FieldAccessories.Any())
                {
                    foreach (var fieldAccessory in field.FieldAccessories)
                    {
                        fieldAccessory.IsActive = false;
                    }
                }

                // Ẩn sân (set IsActive = false)
                field.IsActive = false;
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Đã ẩn sân thành công" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra khi ẩn sân: " + ex.Message });
            }
        }
    }
}
