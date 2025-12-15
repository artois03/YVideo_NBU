using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using YVideo.Data;
using YVideo.Models.ViewModels;
using YVideo.Services;

namespace YVideo.Controllers
{
    public class TitlesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IWebHostEnvironment _env;

        public TitlesController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IWebHostEnvironment env)
        {
            _context = context;
            _userManager = userManager;
            _env = env;
        }

        // =========================
        // GET: /Titles (Catalog)
        // =========================
        public async Task<IActionResult> Index(string? search)
        {
            var now = DateTime.Now;

            var query = _context.Titles
                .Include(t => t.Genre)
                .Where(t =>
                    t.IsPublished &&
                    !t.IsDeleted &&
                    t.ActiveFrom <= now &&
                    (t.ActiveTo == null || t.ActiveTo >= now)
                );

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(t => t.Name.Contains(search));

            var titles = await query
                .OrderBy(t => t.Name)
                .ToListAsync();

            string? userId = null;
            if (User.Identity?.IsAuthenticated ?? false)
            {
                var user = await _userManager.GetUserAsync(User);
                userId = user?.Id;
            }

            HashSet<int> purchasedIds = new();
            HashSet<int> reservedIds = new();

            if (!string.IsNullOrEmpty(userId))
            {
                purchasedIds = (await _context.Purchases
                        .Where(p => p.UserId == userId)
                        .Select(p => p.TitleId)
                        .ToListAsync())
                    .ToHashSet();

                reservedIds = (await _context.Reservations
                        .Where(r => r.UserId == userId && r.ExpiresAt >= DateTime.Now)
                        .Select(r => r.TitleId)
                        .ToListAsync())
                    .ToHashSet();
            }

            var vm = titles.Select(t => new TitleCardViewModel
            {
                Title = t,
                IsFileAvailable = MediaFileResolver.IsAvailable(t.FilePath),
                IsPurchasedByCurrentUser = purchasedIds.Contains(t.Id),
                IsReservedByCurrentUser = reservedIds.Contains(t.Id)
            }).ToList();

            return View(vm);
        }

        // =========================
        // GET: /Titles/Details/{id}
        // =========================
        public async Task<IActionResult> Details(int id)
        {
            var title = await _context.Titles
                .Include(t => t.Genre)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (title == null)
                return NotFound();

            var now = DateTime.Now;

            bool isActive =
                title.IsPublished &&
                !title.IsDeleted &&
                title.ActiveFrom <= now &&
                (title.ActiveTo == null || title.ActiveTo >= now);

            bool isFileAvailable = MediaFileResolver.IsAvailable(title.FilePath);
            var mainFile = MediaFileResolver.ResolveMainVideoFile(title.FilePath);

            bool purchased = false;
            bool reserved = false;
            DateTime? reservationExpiresAt = null;

            if (User.Identity?.IsAuthenticated ?? false)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    purchased = await _context.Purchases
                        .AnyAsync(p => p.UserId == user.Id && p.TitleId == id);

                    reservationExpiresAt = await _context.Reservations
                        .Where(r =>
                            r.UserId == user.Id &&
                            r.TitleId == id &&
                            r.ExpiresAt >= now)
                        .Select(r => (DateTime?)r.ExpiresAt)
                        .FirstOrDefaultAsync();

                    reserved = reservationExpiresAt != null;
                }
            }

            var vm = new TitleDetailsViewModel
            {
                Title = title,
                IsActive = isActive,
                IsFileAvailable = isFileAvailable,
                MainFilePath = mainFile,
                IsPurchasedByCurrentUser = purchased,
                IsReservedByCurrentUser = reserved,
                ReservationExpiresAt = reservationExpiresAt
            };

            return View(vm);
        }

        // =========================
        // GET: /Titles/Watch/{id}
        // =========================
        [Authorize]
        public async Task<IActionResult> Watch(int id)
        {
            var title = await _context.Titles.FindAsync(id);
            if (title == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            if (!await HasAccessToTitleAsync(user.Id, id))
                return Forbid();

            var file = MediaFileResolver.ResolveMainVideoFile(title.FilePath);
            if (string.IsNullOrWhiteSpace(file) || !System.IO.File.Exists(file))
                return NotFound("File not found.");

            var hlsRoot = Path.Combine(_env.WebRootPath, "hls");
            Directory.CreateDirectory(hlsRoot);

            // ✅ FIX CS0165: initial value
            string error = "HLS was not created.";
            bool ok = false;

            if (HlsService.CanRemux(file))
            {
                ok = HlsService.EnsureHls(id, file, hlsRoot, out error);
            }
            else
            {
                error = "Cannot remux: input file not found or not accessible.";
            }

            if (!ok)
            {
                ViewBag.HlsError = error;
                return View("WatchFallback", title);
            }

            ViewBag.HlsUrl = $"/hls/{id}/master.m3u8";
            return View("WatchHls", title);
        }

        // =========================
        // GET: /Titles/Play/{id}
        // (директно стриймване – оставяме го, но не го рекламираме)
        // =========================
        [Authorize]
        public async Task<IActionResult> Play(int id)
        {
            try
            {
                var title = await _context.Titles.FirstOrDefaultAsync(t => t.Id == id);
                if (title == null) return NotFound();

                var user = await _userManager.GetUserAsync(User);
                if (user == null) return Unauthorized();

                if (!await HasAccessToTitleAsync(user.Id, id))
                    return Forbid();

                var path = MediaFileResolver.ResolveMainVideoFile(title.FilePath);

                if (string.IsNullOrWhiteSpace(path))
                    return NotFound("Resolver returned empty path.");

                if (!System.IO.File.Exists(path))
                    return NotFound("File not found: " + path);

                var provider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
                provider.Mappings[".mkv"] = "video/x-matroska";
                provider.Mappings[".mka"] = "audio/x-matroska";
                provider.Mappings[".mks"] = "video/x-matroska";

                if (!provider.TryGetContentType(path, out var contentType))
                    contentType = "application/octet-stream";

                return PhysicalFile(path, contentType, enableRangeProcessing: true);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Play failed: {ex.GetType().Name} - {ex.Message}");
            }
        }

        // =========================
        // GET: /Titles/OpenFolder/{id}
        // =========================
        [Authorize]
        public async Task<IActionResult> OpenFolder(int id)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (ip != "127.0.0.1" && ip != "::1")
                return Forbid();

            var title = await _context.Titles.FirstOrDefaultAsync(t => t.Id == id);
            if (title == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            if (!await HasAccessToTitleAsync(user.Id, id))
                return Forbid();

            var filePath = MediaFileResolver.ResolveMainVideoFile(title.FilePath);
            string? folderPath = null;

            if (!string.IsNullOrWhiteSpace(filePath))
            {
                if (System.IO.File.Exists(filePath))
                    folderPath = Path.GetDirectoryName(filePath);
                else if (Directory.Exists(filePath))
                    folderPath = filePath;
            }

            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                return NotFound("Folder not found.");

            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{folderPath}\"",
                UseShellExecute = true
            });

            return RedirectToAction(nameof(Details), new { id });
        }

        // =========================
        // Open in VLC (localhost only)
        // =========================
        [Authorize]
        public async Task<IActionResult> OpenVlc(int id)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (ip != "127.0.0.1" && ip != "::1")
                return Forbid();

            var title = await _context.Titles.FindAsync(id);
            if (title == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            if (!await HasAccessToTitleAsync(user.Id, id))
                return Forbid();

            var file = MediaFileResolver.ResolveMainVideoFile(title.FilePath);
            if (string.IsNullOrWhiteSpace(file) || !System.IO.File.Exists(file))
                return NotFound("File not found.");

            Process.Start(new ProcessStartInfo
            {
                FileName = "vlc.exe",
                Arguments = $"\"{file}\"",
                UseShellExecute = true
            });

            return RedirectToAction(nameof(Details), new { id });
        }

        // =========================
        // Helper: Purchased OR Active Reservation
        // =========================
        private async Task<bool> HasAccessToTitleAsync(string userId, int titleId)
        {
            bool purchased = await _context.Purchases
                .AnyAsync(p => p.UserId == userId && p.TitleId == titleId);

            if (purchased)
                return true;

            var now = DateTime.Now;

            bool reserved = await _context.Reservations
                .AnyAsync(r =>
                    r.UserId == userId &&
                    r.TitleId == titleId &&
                    r.ExpiresAt >= now);

            return reserved;
        }
    }
}
