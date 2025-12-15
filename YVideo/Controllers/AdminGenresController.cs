using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YVideo.Data;
using YVideo.Models;

namespace YVideo.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminGenresController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminGenresController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /AdminGenres
        public async Task<IActionResult> Index()
        {
            var genres = await _context.Genres
                .OrderBy(g => g.Name)
                .ToListAsync();

            return View(genres);
        }

        // GET: /AdminGenres/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: /AdminGenres/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Genre model)
        {
            if (!ModelState.IsValid)
                return View(model);

            _context.Genres.Add(model);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: /AdminGenres/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var genre = await _context.Genres.FindAsync(id);
            if (genre == null) return NotFound();

            return View(genre);
        }

        // POST: /AdminGenres/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Genre model)
        {
            if (id != model.Id) return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            var dbGenre = await _context.Genres.FindAsync(id);
            if (dbGenre == null) return NotFound();

            dbGenre.Name = model.Name;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: /AdminGenres/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            var genre = await _context.Genres.FindAsync(id);
            if (genre == null) return NotFound();

            return View(genre);
        }

        // POST: /AdminGenres/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var genre = await _context.Genres.FindAsync(id);
            if (genre == null) return NotFound();

            _context.Genres.Remove(genre);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
