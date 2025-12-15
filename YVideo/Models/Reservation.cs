using System.ComponentModel.DataAnnotations;

namespace YVideo.Models
{
    public class Reservation
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = null!;

        public int TitleId { get; set; }
        public Title Title { get; set; } = null!;

        public DateTime ReservedAt { get; set; } = DateTime.Now;

        public DateTime ExpiresAt { get; set; }
        public bool IsActive => DateTime.Now <= ExpiresAt;
    }
}
