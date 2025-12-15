using YVideo.Models;

namespace YVideo.Models.ViewModels
{
    public class TitleDetailsViewModel
    {
        public Title Title { get; set; } = null!;
        public bool IsActive { get; set; }
        public bool IsFileAvailable { get; set; }
        public string? MainFilePath { get; set; }

        public bool IsPurchasedByCurrentUser { get; set; }
        public bool IsReservedByCurrentUser { get; set; } // to do!!!
        public DateTime? ReservationExpiresAt { get; set; }
    }
}
