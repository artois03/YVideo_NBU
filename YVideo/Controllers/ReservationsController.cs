using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YVideo.Data;
using YVideo.Models;
using YVideo.Services;

namespace YVideo.Controllers
{
    [Authorize]
    public class ReservationsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ReservationsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Reservations/Confirm?titleId=5
        [HttpGet]
        public async Task<IActionResult> Confirm(int titleId)
        {
            var title = await _context.Titles
                .Include(t => t.Genre)
                .FirstOrDefaultAsync(t => t.Id == titleId);

            if (title == null) return NotFound();

            var now = DateTime.Now;
            var isActive =
                title.IsPublished &&
                !title.IsDeleted &&
                title.ActiveFrom <= now &&
                (title.ActiveTo == null || title.ActiveTo >= now);

            if (!isActive)
                return BadRequest("Title is not active.");

            // резервираме само ако НЕ е наличен файлът
            var available = MediaFileResolver.IsAvailable(title.FilePath);
            if (available)
                return BadRequest("Title is available. You can purchase it instead.");

            return View(title);
        }

        // POST: /Reservations/ConfirmPost
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPost(int titleId, string duration)
        {
            var title = await _context.Titles.FirstOrDefaultAsync(t => t.Id == titleId);
            if (title == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            // ако вече е купен — няма смисъл резервация
            bool purchased = await _context.Purchases.AnyAsync(p => p.UserId == user.Id && p.TitleId == titleId);
            if (purchased)
                return RedirectToAction("My", "Library");

            // ако вече е резервиран (и е активен) — няма дубликати
            var now = DateTime.Now;
            bool alreadyReserved = await _context.Reservations.AnyAsync(r =>
                r.UserId == user.Id &&
                r.TitleId == titleId &&
                r.ExpiresAt >= now);

            if (alreadyReserved)
                return RedirectToAction("My", "Library");

            // duration: "week" or "month"
            var expires = duration == "month"
                ? DateTime.Now.AddDays(30)
                : DateTime.Now.AddDays(7);

            _context.Reservations.Add(new Reservation
            {
                UserId = user.Id,
                TitleId = titleId,
                ReservedAt = DateTime.Now,
                ExpiresAt = expires
            });

            await _context.SaveChangesAsync();
            return RedirectToAction("My", "Library");
        }
    }
}
