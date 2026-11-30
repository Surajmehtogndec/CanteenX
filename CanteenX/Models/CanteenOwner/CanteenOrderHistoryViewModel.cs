namespace CanteenX.Models.CanteenOwner
{
    public class CanteenOrderHistoryViewModel
    {
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = "My Canteen";

        // KPI Stats
        public int TotalOrdersCount { get; set; }
        public int PickedUpCount { get; set; }
        public int InProgressCount { get; set; }
        public decimal TotalOrderValue { get; set; }

        // Pagination Metadata
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalRecords { get; set; }
        public int TotalPages { get; set; } = 1;

        // Filter State
        public string SelectedStage { get; set; } = "All";
        public string? Search { get; set; }

        public List<CanteenOrderHistoryRow> Orders { get; set; } = new();
    }
    public class CanteenOrderHistoryRow
    {
        public int CanteenOrderId { get; set; }
        public int OrderId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string? CustomerEmail { get; set; }
        public string ItemsSummary { get; set; } = string.Empty;
        public int TotalQuantity { get; set; }
        public decimal SubTotal { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string CurrentStage { get; set; } = string.Empty;
        public DateTime PlacedAt { get; set; }
        public DateTime? EstimatedReadyAt { get; set; }
        public List<OrderHistoryLineItem> Items { get; set; } = new();
    }
    public class OrderHistoryLineItem
    {
        public int MenuItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SubTotal { get; set; }
    }


}
