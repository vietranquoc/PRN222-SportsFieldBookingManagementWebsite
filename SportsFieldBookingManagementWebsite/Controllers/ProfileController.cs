using Microsoft.AspNetCore.Mvc;
using SportsFieldBookingManagementWebsite.Models;
using SportsFieldBookingManagementWebsite.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace SportsFieldBookingManagementWebsite.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly AppDbContext _context;

        public ProfileController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Profile
        public async Task<IActionResult> Index(int page = 1, int pageSize = 6)
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var user = await _context.Users
                .Include(u => u.Bookings)
                    .ThenInclude(b => b.Field)
                .Include(u => u.Bookings)
                    .ThenInclude(b => b.Reviews)
                .Include(u => u.Bookings)
                    .ThenInclude(b => b.BookingDetails)
                        .ThenInclude(bd => bd.Accessory)
                .Include(u => u.Bookings)
                    .ThenInclude(b => b.Payments)
                .Include(u => u.Reviews)
                    .ThenInclude(r => r.Field)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            // Phân trang cho bookings
            if (user.Bookings != null)
            {
                var totalBookings = user.Bookings.Count;
                var totalPages = (int)Math.Ceiling((double)totalBookings / pageSize);
                
                // Đảm bảo page hợp lệ
                page = Math.Max(1, Math.Min(page, totalPages));
                
                var pagedBookings = user.Bookings
                    .OrderByDescending(b => b.StartTime)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = totalPages;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalBookings = totalBookings;
                ViewBag.CompletedBookings = user.Bookings.Count(b => b.Status == "Completed");
                ViewBag.CurrentUserId = userId;
                
                user.Bookings = pagedBookings;
            }

            // Sắp xếp reviews
            if (user.Reviews != null)
            {
                user.Reviews = user.Reviews.OrderByDescending(r => r.ReviewDate).ToList();
            }

            return View(user);
        }

        // GET: /Profile/History (partial for AJAX pagination)
        [HttpGet]
        public async Task<IActionResult> History(int page = 1, int pageSize = 6)
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
            {
                return Unauthorized();
            }

            var user = await _context.Users
                .Include(u => u.Bookings)
                    .ThenInclude(b => b.Field)
                .Include(u => u.Bookings)
                    .ThenInclude(b => b.Reviews)
                .Include(u => u.Bookings)
                    .ThenInclude(b => b.BookingDetails)
                        .ThenInclude(bd => bd.Accessory)
                .Include(u => u.Bookings)
                    .ThenInclude(b => b.Payments)
                .FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                return Unauthorized();
            }

            if (user.Bookings != null)
            {
                var totalBookings = user.Bookings.Count;
                var totalPages = (int)Math.Ceiling((double)totalBookings / pageSize);

                page = Math.Max(1, Math.Min(page, Math.Max(totalPages, 1)));

                var pagedBookings = user.Bookings
                    .OrderByDescending(b => b.StartTime)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = totalPages;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalBookings = totalBookings;
                ViewBag.CompletedBookings = user.Bookings.Count(b => b.Status == "Completed");
                ViewBag.CurrentUserId = userId;

                user.Bookings = pagedBookings;
            }

            return PartialView("_BookingHistory", user);
        }

        // POST: /Profile/AddReview
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int bookingId, int rating, string? comment)
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
            {
                return RedirectToAction("Login", "Auth");
            }

            if (rating < 1 || rating > 5)
            {
                TempData["ErrorMessage"] = "Điểm đánh giá không hợp lệ";
                return RedirectToAction(nameof(Index));
            }

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.BookingId == bookingId && b.UserId == userId);

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy đặt sân";
                return RedirectToAction(nameof(Index));
            }

            if (booking.Status != "Completed")
            {
                TempData["ErrorMessage"] = "Chỉ có thể đánh giá sau khi đã sử dụng sân thành công.";
                return RedirectToAction(nameof(Index));
            }

            var alreadyReviewed = await _context.Reviews
                .AnyAsync(r => r.BookingId == bookingId && r.UserId == userId);
            if (alreadyReviewed)
            {
                TempData["ErrorMessage"] = "Bạn đã đánh giá lịch đặt này rồi.";
                return RedirectToAction(nameof(Index));
            }

            var review = new Review
            {
                BookingId = booking.BookingId,
                UserId = userId,
                FieldId = booking.FieldId,
                Rating = rating,
                Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
                ReviewDate = DateTime.Now
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đã gửi đánh giá. Cảm ơn bạn!";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Profile/BookingDetail/{id}
        public async Task<IActionResult> BookingDetail(int id)
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
            {
                return RedirectToAction("Login", "Auth");
            }

            var booking = await _context.Bookings
                .Include(b => b.Field)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Accessory)
                .Include(b => b.Promotion)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.UserId == userId);

            if (booking == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy thông tin đặt lịch";
                return RedirectToAction("Index");
            }

            return View(booking);
        }

        // GET: /Profile/Edit
        public async Task<IActionResult> Edit()
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
            {
                return RedirectToAction("Login", "Auth");
            }
            
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return RedirectToAction("Login", "Auth");
            }

            var editModel = new ProfileEditViewModel
            {
                UserId = user.UserId,
                Username = user.UserName,
                Email = user.Email,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber
            };

            return View(editModel);
        }

        // POST: /Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ProfileEditViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
                {
                    return RedirectToAction("Login", "Auth");
                }
                
                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                {
                    return RedirectToAction("Login", "Auth");
                }

                // Cập nhật thông tin user
                user.FullName = model.FullName;
                user.PhoneNumber = model.PhoneNumber;

                // Nếu có thay đổi email, kiểm tra email mới có bị trùng không
                if (user.Email != model.Email)
                {
                    if (await _context.Users.AnyAsync(u => u.Email == model.Email && u.UserId != userId))
                    {
                        ModelState.AddModelError("Email", "Email này đã được sử dụng bởi tài khoản khác!");
                        return View(model);
                    }
                    user.Email = model.Email;
                }

                try
                {
                    _context.Update(user);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Cập nhật thông tin thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception)
                {
                    ModelState.AddModelError("", "Có lỗi xảy ra khi cập nhật thông tin. Vui lòng thử lại!");
                }
            }

            return View(model);
        }

        // GET: /Profile/ChangePassword
        public async Task<IActionResult> ChangePassword()
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
            {
                return RedirectToAction("Login", "Auth");
            }
            
            return View();
        }

        // POST: /Profile/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
                {
                    return RedirectToAction("Login", "Auth");
                }
                
                var user = await _context.Users.FindAsync(userId);

                if (user == null)
                {
                    return RedirectToAction("Login", "Auth");
                }

                // Kiểm tra mật khẩu cũ
                var currentPasswordHash = HashPassword(model.CurrentPassword);
                if (user.PasswordHash != currentPasswordHash)
                {
                    ModelState.AddModelError("CurrentPassword", "Mật khẩu hiện tại không đúng!");
                    return View(model);
                }

                // Cập nhật mật khẩu mới
                user.PasswordHash = HashPassword(model.NewPassword);

                try
                {
                    _context.Update(user);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "Đổi mật khẩu thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception)
                {
                    ModelState.AddModelError("", "Có lỗi xảy ra khi đổi mật khẩu. Vui lòng thử lại!");
                }
            }

            return View(model);
        }

        // Helper method để hash password
        private string HashPassword(string password)
        {
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }




    }
}
