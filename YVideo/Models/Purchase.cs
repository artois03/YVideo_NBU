using System.ComponentModel.DataAnnotations;
using YVideo.Models;

namespace YVideo.Models
{
    public class Purchase
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int TitleId { get; set; }
        public Title? Title { get; set; }

        public decimal PriceAtPurchase { get; set; }

        public DateTime PurchasedAt { get; set; } = DateTime.UtcNow;
    }
}
