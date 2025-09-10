using Microsoft.AspNetCore.Mvc;
using SportsFieldBookingManagementWebsite.Services;
using SportsFieldBookingManagementWebsite.Models;
using Microsoft.EntityFrameworkCore;
using SportsFieldBookingManagementWebsite.Data;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.IO;
using SportsFieldBookingManagementWebsite.Momo.Services;
using SportsFieldBookingManagementWebsite.Momo.Dtos;

namespace SportsFieldBookingManagementWebsite.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        private readonly BookingService _bookingService;
        private readonly AppDbContext _db;
        private readonly IMomoPaymentService _momoPaymentService;

        public BookingController(BookingService bookingService, AppDbContext db, IMomoPaymentService momoPaymentService)
        {
            _bookingService = bookingService;
            _db = db;
            _momoPaymentService = momoPaymentService;
        }

        /// <summary>
        /// Helper method để lấy UserId hiện tại từ claims
        /// </summary>
        private int? GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return null;
            }
            return userId;
        }

        // GET: /Booking
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var fields = await _bookingService.GetFieldsWithInfoAsync();
            return View(fields);
        }

        // GET: /Booking/FieldDetail/{id}
        [AllowAnonymous]
        public async Task<IActionResult> FieldDetail(int id)
        {
            var field = await _db.Fields
                .Include(f => f.Owner)
                .Include(f => f.Reviews)
                    .ThenInclude(r => r.User)
                .FirstOrDefaultAsync(f => f.FieldId == id);

            if (field == null || !field.IsActive)
            {
                TempData["ErrorMessage"] = "Không tìm thấy sân hoặc sân không khả dụng.";
                return RedirectToAction(nameof(Index));
            }

            var averageRating = field.Reviews != null && field.Reviews.Any()
                ? field.Reviews.Average(r => r.Rating)
                : 0.0;

            ViewBag.AverageRating = averageRating;
            ViewBag.ReviewCount = field.Reviews?.Count ?? 0;

            return View(field);
        }

        // GET: /Booking/SelectField/{id}
        [AllowAnonymous]
        public async Task<IActionResult> SelectField(int id)
        {
            var fields = await _bookingService.GetFieldsWithInfoAsync();
            var selectedField = fields.FirstOrDefault(f => f.FieldId == id);
            
            if (selectedField == null)
            {
                return RedirectToAction(nameof(Index));
            }

            ViewBag.SelectedField = selectedField;
            ViewBag.Accessories = await _bookingService.GetAvailableAccessoriesByFieldAsync(id);
            ViewBag.Promotions = await _bookingService.GetActivePromotionsByFieldOwnerAsync(id);
            
            return View();
        }

        // POST: /Booking/SelectField - Xử lý đặt lịch và chuyển đến thanh toán
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SelectField(int fieldId, string startTime, string endTime, bool isMonthlyBooking = false, int monthlyDuration = 1, decimal fieldPrice = 0, int? promotionId = null, string accessories = null)
        {
            try
            {
                // Tạo CreateBookingRequest từ form data
                var request = new CreateBookingRequest
                {
                    FieldId = fieldId,
                    StartTime = DateTime.Parse(startTime),
                    EndTime = DateTime.Parse(endTime),
                    IsMonthlyBooking = isMonthlyBooking,
                    MonthlyDuration = monthlyDuration,
                    FieldPrice = fieldPrice,
                    PromotionId = promotionId,
                    Accessories = new List<AccessoryRequest>()
                };

                // Parse accessories nếu có
                if (!string.IsNullOrEmpty(accessories))
                {
                    try
                    {
                        var accessoryArray = accessories.Split('|');
                        for (int i = 0; i < accessoryArray.Length; i += 2)
                        {
                            if (i + 1 < accessoryArray.Length)
                            {
                                request.Accessories.Add(new AccessoryRequest
                                {
                                    AccessoryId = int.Parse(accessoryArray[i]),
                                    Quantity = int.Parse(accessoryArray[i + 1])
                                });
                            }
                        }
                    }
                    catch
                    {
                        // Ignore parsing errors
                    }
                }

                // Lấy UserId từ authentication
                var currentUserId = GetCurrentUserId();
                if (!currentUserId.HasValue)
                {
                    TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                    return RedirectToAction("Login", "Auth");
                }
                request.UserId = currentUserId.Value;

                // Debug logging
                Console.WriteLine($"Creating booking for FieldId: {fieldId}, UserId: {currentUserId.Value}");
                Console.WriteLine($"StartTime: {startTime}, EndTime: {endTime}");
                Console.WriteLine($"FieldPrice: {fieldPrice}");

                var result = await _bookingService.CreateBookingAsync(request);

                // Debug logging
                Console.WriteLine($"Booking result - IsSuccess: {result.IsSuccess}, Message: {result.Message}");
                Console.WriteLine($"Booking data: {result.Data?.BookingId ?? 0}");

                if (result.IsSuccess)
                {
                    TempData["SuccessMessage"] = result.Message;
                    
                    var bookingId = result.Data?.BookingId ?? 0;
                    
                    if (bookingId > 0)
                    {
                        Console.WriteLine($"Redirecting to Payment with bookingId: {bookingId}");
                        return RedirectToAction(nameof(Payment), new { id = bookingId });
                    }
                    else
                    {
                        // Fallback nếu không có BookingId
                        Console.WriteLine("No BookingId returned, redirecting to Index");
                        TempData["ErrorMessage"] = "Tạo booking thành công nhưng không thể chuyển đến trang thanh toán";
                        return RedirectToAction(nameof(Index));
                    }
                }

                // Nếu có lỗi, quay lại trang SelectField với thông tin lỗi
                Console.WriteLine($"Booking failed: {result.Message}");
                TempData["ErrorMessage"] = result.Message;
                return RedirectToAction(nameof(SelectField), new { id = fieldId });
            }
            catch (Exception ex)
            {
                // Log exception
                Console.WriteLine($"Exception in SelectField POST: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");
                
                TempData["ErrorMessage"] = $"Có lỗi xảy ra: {ex.Message}";
                return RedirectToAction(nameof(SelectField), new { id = fieldId });
            }
        }

        // GET: /Booking/Payment/{id}
        public async Task<IActionResult> Payment(int id)
        {
            // Lấy thông tin booking từ database
            var booking = await _db.Bookings
                .Include(b => b.Field)
                .Include(b => b.User)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .Include(b => b.Promotion)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin đặt lịch";
                return RedirectToAction(nameof(Index));
            }

            // Truyền dữ liệu vào ViewBag
            ViewBag.Booking = booking;
            ViewBag.Field = booking.Field;
            ViewBag.Accessories = booking.BookingDetails;
            ViewBag.Promotion = booking.Promotion;
            
            return View();
        }

        // POST: /Booking/ProcessPayment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(int bookingId, string paymentMethod)
        {
            var booking = await _db.Bookings
                .Include(b => b.Field)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin đặt lịch";
                return RedirectToAction(nameof(Index));
            }

            switch (paymentMethod)
            {
                case "momo":
                    // Redirect to Momo payment
                    return RedirectToAction("CreateMomoPayment", new { bookingId });
                case "onsite":
                    // Thanh toán tại sân: chờ chủ sân xác nhận
                    booking.Status = "PendingOwner";
                    await _db.SaveChangesAsync();
                    // Redirect to success page
                    return RedirectToAction("PaymentSuccess", new { method = paymentMethod, bookingId });
                
                default:
                    TempData["ErrorMessage"] = "Phương thức thanh toán không hợp lệ";
                    return RedirectToAction("Payment", new { id = bookingId });
            }
        }

        // POST: /Booking/CreateMomoPayment - Xử lý thanh toán Momo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMomoPayment(int bookingId)
        {
            try
            {
                // Lấy thông tin booking
                var booking = await _db.Bookings
                    .Include(b => b.Field)
                    .Include(b => b.User)
                    .FirstOrDefaultAsync(b => b.BookingId == bookingId);

                if (booking == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy thông tin đặt lịch";
                    return RedirectToAction(nameof(Index));
                }

                // Tạo CreatePaymentDto
                var createPaymentRequest = new CreatePaymentDto
                {
                    PaymentContent = $"Thanh toán đặt sân {booking.Field?.Name} - {booking.StartTime:dd/MM/yyyy HH:mm}",
                    PaymentRefId = $"BK{bookingId:D6}",
                    RequiredAmount = booking.TotalPrice,
                    BookingId = bookingId
                };

                // Tạo payment URL thông qua MoMo Service
                var paymentResult = await _momoPaymentService.CreatePaymentAsync(createPaymentRequest);
                
                // Redirect đến trang thanh toán MoMo
                return Redirect(paymentResult.PaymentUrl);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi tạo thanh toán MoMo: " + ex.Message;
                return RedirectToAction("Payment", new { id = bookingId });
            }
        }

        // GET: /Booking/MomoCallback - Callback từ MoMo sau khi thanh toán
        [AllowAnonymous]
        public async Task<IActionResult> MomoCallback(
            int bookingId, 
            string resultCode, 
            string message,
            string partnerCode = "",
            string orderId = "",
            string requestId = "",
            long amount = 0,
            string orderInfo = "",
            string orderType = "",
            string transId = "",
            string payType = "",
            long responseTime = 0,
            string extraData = "",
            string signature = "")
        {
            try
            {
                // Log callback parameters để debug
                Console.WriteLine($"=== MoMo Callback Received ===");
                Console.WriteLine($"bookingId: {bookingId}");
                Console.WriteLine($"resultCode: {resultCode}");
                Console.WriteLine($"message: {message}");
                Console.WriteLine($"partnerCode: {partnerCode}");
                Console.WriteLine($"orderId: {orderId}");
                Console.WriteLine($"amount: {amount}");
                Console.WriteLine($"transId: {transId}");
                Console.WriteLine($"signature: {signature}");
                Console.WriteLine($"=============================");

                var booking = await _db.Bookings
                    .Include(b => b.Field)
                    .FirstOrDefaultAsync(b => b.BookingId == bookingId);

                if (booking == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy thông tin đặt lịch";
                    return RedirectToAction(nameof(Index));
                }

                if (resultCode == "0") // Thanh toán thành công
                {
                    // Cập nhật trạng thái payment
                    var payment = await _db.Payments
                        .FirstOrDefaultAsync(p => p.BookingId == bookingId && p.Status == "Pending");
                    
                    if (payment != null)
                    {
                        payment.Status = "Success";
                        payment.PaymentDate = DateTime.Now; // Cập nhật thời gian thanh toán
                        await _db.SaveChangesAsync();
                        
                        Console.WriteLine($"Payment updated: {payment.PaymentId} -> Success");
                    }
                    else
                    {
                        Console.WriteLine($"No pending payment found for booking {bookingId}");
                    }

                    // Cập nhật trạng thái booking
                    booking.Status = "PendingOwner"; // Chờ xác nhận từ owner
                    await _db.SaveChangesAsync();
                    
                    Console.WriteLine($"Booking updated: {bookingId} -> PendingOwner");

                    TempData["SuccessMessage"] = "Thanh toán MoMo thành công! Đang chờ xác nhận từ chủ sân.";
                    return RedirectToAction("PaymentSuccess", new { method = "momo", bookingId });
                }
                else
                {
                    // Thanh toán thất bại
                    TempData["ErrorMessage"] = $"Thanh toán Momo thất bại: {message}";
                    return RedirectToAction("Payment", new { id = bookingId });
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi xử lý callback Momo: " + ex.Message;
                return RedirectToAction("Payment", new { id = bookingId });
            }
        }

        // POST: /Booking/MomoIPN - IPN từ Momo (Instant Payment Notification)
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> MomoIPN()
        {
            try
            {
                // Đọc dữ liệu từ request body
                using var reader = new StreamReader(Request.Body);
                var requestBody = await reader.ReadToEndAsync();
                
                // Trong thực tế, sẽ xác thực chữ ký và xử lý dữ liệu từ Momo
                // Đây là demo để test
                
                return Ok("OK");
            }
            catch
            {
                return BadRequest();
            }
        }





        // GET: /Booking/CheckAvailability
        [AllowAnonymous]
        public async Task<IActionResult> CheckAvailability(int fieldId, string date)
        {
            if (DateOnly.TryParse(date, out var parsedDate))
            {
                var availableSlots = await _bookingService.GetAvailableTimeSlotsAsync(fieldId, parsedDate);
                return Json(availableSlots);
            }
            
            return BadRequest("Invalid date format");
        }

        // GET: /Booking/GetFieldTimeSlots
        [AllowAnonymous]
        public async Task<IActionResult> GetFieldTimeSlots(int fieldId, string date)
        {
            if (DateOnly.TryParse(date, out var parsedDate))
            {
                var slots = await _bookingService.GetFieldTimeSlotsForDateAsync(fieldId, parsedDate);
                return Json(slots);
            }
            
            return BadRequest("Invalid date format");
        }

        // GET: /Booking/GetMonthlyCalendar
        [AllowAnonymous]
        public async Task<IActionResult> GetMonthlyCalendar(int fieldId, int year, int month)
        {
            var calendar = await _bookingService.GetMonthlyCalendarAsync(fieldId, year, month);
            return Json(calendar);
        }

        // POST: /Booking/Cancel/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            var result = await _bookingService.CancelBookingAsync(id, currentUserId.Value);

            if (result.IsSuccess)
            {
                TempData["SuccessMessage"] = "Hủy booking thành công! Phụ kiện đã được trả lại vào kho.";
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: /Booking/PaymentSuccess
        public async Task<IActionResult> PaymentSuccess(string method, int bookingId)
        {
            var booking = await _db.Bookings
                .Include(b => b.Field)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin đặt lịch";
                return RedirectToAction(nameof(Index));
            }

            // Cập nhật trạng thái booking dựa trên phương thức thanh toán
            if (method == "cod")
            {
                booking.Status = "PendingOwner"; // Chờ xác nhận từ owner
                await _db.SaveChangesAsync();
            }

            ViewBag.Booking = booking;
            ViewBag.PaymentMethod = method;
            
            return View();
        }

        // GET: /Booking/MyBookings
        public async Task<IActionResult> MyBookings()
        {
            var currentUserId = GetCurrentUserId();
            if (!currentUserId.HasValue)
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            var bookings = await _db.Bookings
                .Include(b => b.Field)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .Include(b => b.Payments)
                .Where(b => b.UserId == currentUserId.Value)
                .OrderByDescending(b => b.StartTime)
                .ToListAsync();

            return View(bookings);
        }
    }
}
