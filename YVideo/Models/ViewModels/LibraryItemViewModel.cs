namespace YVideo.Models.ViewModels
{
    public enum LibraryItemType
    {
        Purchased = 1,
        Reserved = 2
    }

    public class LibraryItemViewModel
    {
        public LibraryItemType Type { get; set; }

        public int TitleId { get; set; }
        public string TitleName { get; set; } = "";
        public string? GenreName { get; set; }

        public decimal? Price { get; set; } // има цена при purchase, може да е null при reserve
        public DateTime Date { get; set; }  // PurchasedAt или ReservedAt

        public bool IsAvailableNow { get; set; } // проверка дали файлът вече го има
    }
}
