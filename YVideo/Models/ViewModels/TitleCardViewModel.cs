using YVideo.Models;

namespace YVideo.Models.ViewModels
{
    public class TitleCardViewModel
    {
        public Title Title { get; set; } = null!;
        public bool IsFileAvailable { get; set; }
        public bool IsPurchasedByCurrentUser { get; set; }
        public bool IsReservedByCurrentUser { get; set; }
    }
}
