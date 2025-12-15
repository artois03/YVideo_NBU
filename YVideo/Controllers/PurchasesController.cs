using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YVideo.Data;
using YVideo.Models;
using YVideo.Services;

namespace YVideo.Controllers
{
    [Authorize] // трябва да е логнат, за да купува
    public class PurchasesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public PurchasesController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Purchases/Confirm?titleId=5
        [HttpGet]
        public async Task<IActionResult> Confirm(int titleId)
        {
            var title = await _context.Titles
                .Include(t => t.Genre)
                .FirstOrDefaultAsync(t => t.Id == titleId);

            if (title == null) return NotFound();

            // basic checks (active + not deleted + published)
            var now = DateTime.Now;
            var isActive =
                title.IsPublished &&
                !title.IsDeleted &&
                title.ActiveFrom <= now &&
                (title.ActiveTo == null || title.ActiveTo >= now);

            if (!isActive)
                return BadRequest("Title is not active.");

            // file availability check (optional rule)
            var available = MediaFileResolver.IsAvailable(title.FilePath);
            if (!available)
                return BadRequest("Title is not available (file missing).");

            return View(title);
        }

        // POST: /Purchases/Confirm
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPost(int titleId)
        {
            var title = await _context.Titles.FirstOrDefaultAsync(t => t.Id == titleId);
            if (title == null) return NotFound();

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            // prevent duplicates (we have unique index too, but we handle friendly)
            bool already = await _context.Purchases.AnyAsync(p => p.UserId == user.Id && p.TitleId == titleId);
            if (already)
                return RedirectToAction("My", "Library");

            var purchase = new Purchase
            {
                UserId = user.Id,
                TitleId = title.Id,
                PriceAtPurchase = title.Price,
                PurchasedAt = DateTime.Now
            };

            _context.Purchases.Add(purchase);
            await _context.SaveChangesAsync();

            return RedirectToAction("My", "Library");
        }
    }
}
