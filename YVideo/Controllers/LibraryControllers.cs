using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YVideo.Data;
using YVideo.Models.ViewModels;
using YVideo.Services;

namespace YVideo.Controllers
{
    [Authorize]
    public class LibraryController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public LibraryController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // /Library/My?filter=all|purchased|reserved&sort=date_desc|date_asc|title_asc|title_desc
        public async Task<IActionResult> My(string filter = "all", string sort = "date_desc")
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();

            var purchases = await _context.Purchases
                .Where(p => p.UserId == user.Id)
                .Include(p => p.Title).ThenInclude(t => t.Genre)
                .ToListAsync();

            var reservations = await _context.Reservations
                .Where(r => r.UserId == user.Id)
                .Include(r => r.Title).ThenInclude(t => t.Genre)
                .ToListAsync();

            var items = new List<LibraryItemViewModel>();

            items.AddRange(purchases.Select(p => new LibraryItemViewModel
            {
                Type = LibraryItemType.Purchased,
                TitleId = p.TitleId,
                TitleName = p.Title?.Name ?? "(missing)",
                GenreName = p.Title?.Genre?.Name,
                Price = p.PriceAtPurchase,
                Date = p.PurchasedAt,
                IsAvailableNow = MediaFileResolver.IsAvailable(p.Title?.FilePath)
            }));

            items.AddRange(reservations.Select(r => new LibraryItemViewModel
            {
                Type = LibraryItemType.Reserved,
                TitleId = r.TitleId,
                TitleName = r.Title?.Name ?? "(missing)",
                GenreName = r.Title?.Genre?.Name,
                Price = null,
                Date = r.ReservedAt,
                IsAvailableNow = MediaFileResolver.IsAvailable(r.Title?.FilePath)
            }));

            // Filter
            items = filter switch
            {
                "purchased" => items.Where(i => i.Type == LibraryItemType.Purchased).ToList(),
                "reserved" => items.Where(i => i.Type == LibraryItemType.Reserved).ToList(),
                _ => items
            };

            // Sort
            items = sort switch
            {
                "date_asc" => items.OrderBy(i => i.Date).ToList(),
                "title_asc" => items.OrderBy(i => i.TitleName).ToList(),
                "title_desc" => items.OrderByDescending(i => i.TitleName).ToList(),
                _ => items.OrderByDescending(i => i.Date).ToList() // date_desc default
            };

            ViewBag.Filter = filter;
            ViewBag.Sort = sort;

            return View(items);
        }
    }
}
