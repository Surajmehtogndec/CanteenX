namespace CanteenX.Models.CanteenOwner
{
    public class CanteenMenuItemsViewModel
    {
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = "My Canteen";

        // KPI Stats
        public int TotalItemsCount { get; set; }
        public int AvailableItemsCount { get; set; }
        public int OutOfStockItemsCount { get; set; }

        // Pagination Metadata
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalRecords { get; set; }
        public int TotalPages { get; set; } = 1;

        // Filter State
        public string SelectedAvailability { get; set; } = "All";
        public string? Search { get; set; }

        public List<CanteenMenuItemRow> Items { get; set; } = new();
    }
    public class CanteenMenuItemRow
    {
        public int MenuItemId { get; set; }
        public int CanteenId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public string Price { get; set; } = "0";
        public decimal NumericPrice { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class EditMenuItemInputModel
    {
        public int MenuItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public string Price { get; set; } = string.Empty;
        public bool IsAvailable { get; set; }
        public IFormFile? ImageFile { get; set; }
    }


}
