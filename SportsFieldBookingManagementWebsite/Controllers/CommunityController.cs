using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFieldBookingManagementWebsite.Data;
using SportsFieldBookingManagementWebsite.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using SportsFieldBookingManagementWebsite.Hubs;

namespace SportsFieldBookingManagementWebsite.Controllers
{
    public class CommunityController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IHubContext<CommunityHub> _hubContext;

        public CommunityController(AppDbContext db, IHubContext<CommunityHub> hubContext)
        {
            _db = db;
            _hubContext = hubContext;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index(string? type = null, string? location = null)
        {
            var query = _db.CommunityPosts
                .Include(p => p.User)
                .Where(p => p.Status == "Active")
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(type))
            {
                query = query.Where(p => p.Type == type);
            }

            if (!string.IsNullOrWhiteSpace(location))
            {
                query = query.Where(p => p.Location != null && p.Location.Contains(location));
            }

            var posts = await query
                .OrderByDescending(p => p.PostDate)
                .ToListAsync();

            ViewBag.SelectedType = type;
            ViewBag.SelectedLocation = location;
            return View(posts);
        }

        [Authorize]
        public IActionResult Create()
        {
            ViewBag.Fields = _db.Fields
                .Where(f => f.IsActive)
                .Select(f => new { f.FieldId, f.Name, f.Location })
                .OrderBy(f => f.Name)
                .ToList();
            return View(new CommunityPost());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CommunityPost model)
        {
            // Ignore validation for navigation-only properties
            ModelState.Remove("User");
            ModelState.Remove("CommunityComments");

            if (!ModelState.IsValid)
            {
                // Collect validation messages for quick feedback
                var errors = ModelState.Where(kv => kv.Value?.Errors?.Count > 0)
                    .Select(kv => $"{kv.Key}: {string.Join(", ", kv.Value!.Errors.Select(e => e.ErrorMessage))}")
                    .ToList();
                if (errors.Any())
                {
                    TempData["ErrorMessage"] = "Dữ liệu không hợp lệ: " + string.Join(" | ", errors);
                }
                ViewBag.Fields = await _db.Fields
                    .Where(f => f.IsActive)
                    .Select(f => new { f.FieldId, f.Name, f.Location })
                    .OrderBy(f => f.Name)
                    .ToListAsync();
                return View(model);
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            // Optional extra form fields for matching: FieldId, PlayDate, StartTime, EndTime
            int? selectedFieldId = null;
            if (int.TryParse(Request.Form["FieldId"], out var fieldIdValue))
            {
                selectedFieldId = fieldIdValue;
            }

            DateTime? playDate = null;
            if (DateTime.TryParse(Request.Form["PlayDate"], out var playDateValue))
            {
                playDate = playDateValue.Date;
            }

            TimeSpan? startTime = null;
            if (TimeSpan.TryParse(Request.Form["StartTime"], out var startTs))
            {
                startTime = startTs;
            }

            TimeSpan? endTime = null;
            if (TimeSpan.TryParse(Request.Form["EndTime"], out var endTs))
            {
                endTime = endTs;
            }

            string composedLocation = model.Location?.Trim() ?? string.Empty;
            string composedDescription = model.Description?.Trim() ?? string.Empty;

            if (selectedFieldId.HasValue)
            {
                var field = await _db.Fields.FirstOrDefaultAsync(f => f.FieldId == selectedFieldId.Value);
                if (field != null)
                {
                    composedLocation = field.Location;
                    var whenText = playDate.HasValue && startTime.HasValue && endTime.HasValue
                        ? $" | Thời gian: {playDate.Value:dd/MM/yyyy} {startTime:hh\\:mm}-{endTime:hh\\:mm}"
                        : string.Empty;
                    composedDescription = $"[Sân: {field.Name}{whenText}]\n" + composedDescription;
                }
            }

            var post = new CommunityPost
            {
                Title = model.Title?.Trim() ?? string.Empty,
                Description = composedDescription,
                Location = composedLocation,
                Type = string.IsNullOrWhiteSpace(model.Type) ? "General" : model.Type.Trim(),
                Status = "Active", // Có thể đổi sang "Pending" nếu cần duyệt
                IsReported = false,
                UserId = userId,
                PostDate = DateTime.UtcNow
            };

            try
            {
                _db.CommunityPosts.Add(post);
                var affected = await _db.SaveChangesAsync();
                if (affected <= 0)
                {
                    TempData["ErrorMessage"] = "Không thể lưu bài viết. Vui lòng thử lại.";
                    ViewBag.Fields = await _db.Fields
                        .Where(f => f.IsActive)
                        .Select(f => new { f.FieldId, f.Name, f.Location })
                        .OrderBy(f => f.Name)
                        .ToListAsync();
                    return View(model);
                }

                TempData["SuccessMessage"] = "Đăng bài thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Có lỗi khi lưu bài: " + ex.Message;
                ViewBag.Fields = await _db.Fields
                    .Where(f => f.IsActive)
                    .Select(f => new { f.FieldId, f.Name, f.Location })
                    .OrderBy(f => f.Name)
                    .ToListAsync();
                return View(model);
            }
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var post = await _db.CommunityPosts
                .Include(p => p.User)
                .Include(p => p.CommunityComments)
                    .ThenInclude(c => c.User)
                .FirstOrDefaultAsync(p => p.PostId == id && p.Status != "Deleted");

            if (post == null)
            {
                return NotFound();
            }

            return View(post);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int postId, string comment)
        {
            if (string.IsNullOrWhiteSpace(comment))
            {
                TempData["ErrorMessage"] = "Bình luận không được để trống.";
                return RedirectToAction(nameof(Details), new { id = postId });
            }

            var post = await _db.CommunityPosts.FirstOrDefaultAsync(p => p.PostId == postId && p.Status != "Deleted");
            if (post == null)
            {
                return NotFound();
            }

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                TempData["ErrorMessage"] = "Phiên đăng nhập hết hạn. Vui lòng đăng nhập lại.";
                return RedirectToAction("Login", "Auth");
            }

            var cmt = new CommunityComment
            {
                PostId = postId,
                UserId = userId,
                Comment = comment.Trim(),
                CommentDate = DateTime.UtcNow,
                Status = "Active"
            };

            _db.CommunityComments.Add(cmt);
            await _db.SaveChangesAsync();

            // Broadcast to group for this post
            await _hubContext.Clients.Group($"post-{postId}").SendAsync("ReceiveComment", new
            {
                postId,
                userName = User.FindFirst(ClaimTypes.GivenName)?.Value ?? User.Identity?.Name ?? "",
                comment = cmt.Comment,
                commentDate = cmt.CommentDate.ToLocalTime().ToString("dd/MM/yyyy HH:mm")
            });

            TempData["SuccessMessage"] = "Đã thêm bình luận.";
            return RedirectToAction(nameof(Details), new { id = postId });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Report(int id)
        {
            var post = await _db.CommunityPosts.FirstOrDefaultAsync(p => p.PostId == id && p.Status != "Deleted");
            if (post == null)
            {
                return NotFound();
            }

            post.IsReported = true;
            await _db.SaveChangesAsync();

            TempData["SuccessMessage"] = "Đã báo cáo bài viết.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}


