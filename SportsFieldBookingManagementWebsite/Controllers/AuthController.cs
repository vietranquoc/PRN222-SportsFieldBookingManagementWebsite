using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using SportsFieldBookingManagementWebsite.Models;
using SportsFieldBookingManagementWebsite.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace SportsFieldBookingManagementWebsite.Controllers
{
    public class AuthController : Controller
    {
        private readonly AppDbContext _context;

        public AuthController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Auth/Login
        public IActionResult Login()
        {
            return View();
        }

        // POST: /Auth/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Hash password để so sánh
                var hashedPassword = HashPassword(model.Password);
                
                // Tìm user trong database
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserName == model.Username && u.PasswordHash == hashedPassword);

                if (user != null)
                {
                    // Tạo claims cho user
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                        new Claim(ClaimTypes.Name, user.UserName),
                        new Claim(ClaimTypes.GivenName, user.FullName),
                        new Claim(ClaimTypes.Role, user.Role)
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    var authProperties = new AuthenticationProperties
                    {
                        IsPersistent = model.RememberMe,
                        ExpiresUtc = DateTimeOffset.UtcNow.AddHours(2)
                    };

                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(claimsIdentity),
                        authProperties);

                    TempData["SuccessMessage"] = "Đăng nhập thành công!";
                    
                    // Redirect dựa trên role
                    if (user.Role == "Owner")
                    {
                        return RedirectToAction("Dashboard", "Owner");
                    }
                    else
                    {
                        return RedirectToAction("Index", "Home");
                    }
                }
                else
                {
                    ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng!");
                }
            }

            return View(model);
        }

        // GET: /Auth/Register
        public IActionResult Register()
        {
            return View();
        }

        // POST: /Auth/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            try
            {
                if (ModelState.IsValid)
                {
                    // Kiểm tra email đã tồn tại chưa
                    if (await _context.Users.AnyAsync(u => u.Email == model.Email))
                    {
                        ModelState.AddModelError("Email", "Email này đã được sử dụng!");
                        return View(model);
                    }

                    // Kiểm tra username đã tồn tại chưa
                    if (await _context.Users.AnyAsync(u => u.UserName == model.Username))
                    {
                        ModelState.AddModelError("Username", "Tên đăng nhập này đã được sử dụng!");
                        return View(model);
                    }

                    // Tạo user mới
                    var user = new User
                    {
                        UserName = model.Username,
                        Email = model.Email,
                        PasswordHash = HashPassword(model.Password),
                        FullName = model.FullName,
                        PhoneNumber = model.PhoneNumber,
                        Role = model.Role, // Sử dụng role được chọn từ form
                        CreatedAt = DateTime.UtcNow,
                        IsActive = true
                    };

                    _context.Users.Add(user);
                    await _context.SaveChangesAsync();

                    var roleMessage = model.Role == "Owner" 
                        ? "Đăng ký tài khoản chủ sân thành công! Vui lòng đăng nhập để truy cập dashboard quản lý." 
                        : "Đăng ký tài khoản thành công! Vui lòng đăng nhập.";
                    
                    TempData["SuccessMessage"] = roleMessage;
                    return RedirectToAction(nameof(Login));
                }
            }
            catch (Exception)
            {
                // Log lỗi (có thể thêm logging service sau)
                ModelState.AddModelError("", "Có lỗi xảy ra trong quá trình đăng ký. Vui lòng thử lại!");
                return View(model);
            }

            return View(model);
        }

        // GET: /Auth/Logout
        public async Task<IActionResult> Logout()
        {
            // Đăng xuất
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["SuccessMessage"] = "Đã đăng xuất thành công!";
            return RedirectToAction("Index", "Home");
        }

        // GET: /Auth/AccessDenied
        public IActionResult AccessDenied()
        {
            return View();
        }

        // Helper method để hash password
        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }
    }
}
