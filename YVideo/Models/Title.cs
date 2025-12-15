using System.ComponentModel.DataAnnotations;
using YVideo.Models;

namespace YVideo.Models
{
    public class Title
    {
        public int Id { get; set; }

        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required]
        public TitleType Type { get; set; }

        [StringLength(4000)]
        public string? Description { get; set; }

        public int? Year { get; set; }

        [Range(0, 1000)]
        public decimal Price { get; set; }

        [Url, StringLength(2048)]
        public string? PosterUrl { get; set; }

        // Път към файл ИЛИ папка (напр. E:\Movies\Interstellar\Interstellar.mkv или E:\Movies\Interstellar\)
        [StringLength(2048)]
        public string? FilePath { get; set; }

        // Видимост във времето
        public DateTime ActiveFrom { get; set; } = DateTime.UtcNow;

        public DateTime? ActiveTo { get; set; }

        public bool IsPublished { get; set; } = true;

        // Soft delete (не трием физически)
        public bool IsDeleted { get; set; } = false;

        // FK към Genre
        public int? GenreId { get; set; }
        public Genre? Genre { get; set; }

        // За audit (по желание, но полезно за документация)
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
