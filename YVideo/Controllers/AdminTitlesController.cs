using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using YVideo.Data;
using YVideo.Models;

namespace YVideo.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminTitlesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminTitlesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /AdminTitles
        public async Task<IActionResult> Index()
        {
            var items = await _context.Titles
                .Include(t => t.Genre)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return View(items);
        }

        // GET: /AdminTitles/Create
        public async Task<IActionResult> Create()
        {
            await LoadGenresAsync();
            return View(new Title
            {
                ActiveFrom = DateTime.Now,
                IsPublished = true
            });
        }

        // POST: /AdminTitles/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Title model)
        {
            if (!ModelState.IsValid)
            {
                await LoadGenresAsync();
                return View(model);
            }

            model.CreatedAt = DateTime.Now;
            model.UpdatedAt = DateTime.Now;

            _context.Titles.Add(model);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: /AdminTitles/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var title = await _context.Titles.FindAsync(id);
            if (title == null) return NotFound();

            await LoadGenresAsync();
            return View(title);
        }

        // POST: /AdminTitles/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Title model)
        {
            if (id != model.Id) return BadRequest();

            var dbTitle = await _context.Titles.FindAsync(id);
            if (dbTitle == null) return NotFound();

            if (!ModelState.IsValid)
            {
                await LoadGenresAsync();
                return View(model);
            }

            // update fields
            dbTitle.Name = model.Name;
            dbTitle.Type = model.Type;
            dbTitle.Description = model.Description;
            dbTitle.Year = model.Year;
            dbTitle.Price = model.Price;
            dbTitle.PosterUrl = model.PosterUrl;
            dbTitle.FilePath = model.FilePath;
            dbTitle.ActiveFrom = model.ActiveFrom;
            dbTitle.ActiveTo = model.ActiveTo;
            dbTitle.IsPublished = model.IsPublished;
            dbTitle.GenreId = model.GenreId;

            dbTitle.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: /AdminTitles/SoftDelete/5
        public async Task<IActionResult> SoftDelete(int id)
        {
            var title = await _context.Titles
                .Include(t => t.Genre)
                .FirstOrDefaultAsync(t => t.Id == id);

            if (title == null) return NotFound();
            return View(title);
        }

        // POST: /AdminTitles/SoftDelete/5
        [HttpPost, ActionName("SoftDelete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoftDeleteConfirmed(int id)
        {
            var title = await _context.Titles.FindAsync(id);
            if (title == null) return NotFound();

            title.IsDeleted = true;
            title.IsPublished = false;
            title.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // POST: /AdminTitles/Restore/5  (ако искаш да връщаш скрито заглавие)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            var title = await _context.Titles.FindAsync(id);
            if (title == null) return NotFound();

            title.IsDeleted = false;
            title.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadGenresAsync()
        {
            var genres = await _context.Genres.OrderBy(g => g.Name).ToListAsync();
            ViewBag.Genres = new SelectList(genres, "Id", "Name");
        }
    }
}
