namespace CanteenX.Models.CanteenOwner
{
    public class CanteenOwnerDashboardViewModel
    {
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = "My Canteen";
        public bool IsActive { get; set; }

        public decimal TodayRevenue { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TodayOrdersCount { get; set; }
        public int ActiveOrdersCount { get; set; }
        public int ReadyForPickupCount { get; set; }
        public int TotalMenuItems { get; set; }
        public int AvailableMenuItems { get; set; }

        public List<DashboardLiveOrderItem> LiveOrders { get; set; } = new();
        public List<TopSellingItem> TopSellingItems { get; set; } = new();
        public List<DashboardRecentOrderItem> RecentOrders { get; set; } = new();
    }

    public class DashboardLiveOrderItem
    {
        public int OrderId { get; set; }
        public int CanteenOrderId { get; set; }
        public string ItemsSummary { get; set; } = string.Empty;
        public int TotalQuantity { get; set; }
        public decimal SubTotal { get; set; }
        public string CurrentStage { get; set; } = "Order Placed";
        public DateTime PlacedAt { get; set; }
        public DateTime EstimatedReadyAt { get; set; }
    }


    public class TopSellingItem
    {
        public int MenuItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public int TotalSoldQty { get; set; }
        public decimal TotalRevenue { get; set; }
    }


    public class DashboardRecentOrderItem
    {
        public int OrderId { get; set; }
        public int CanteenOrderId { get; set; }
        public int ItemCount { get; set; }
        public decimal SubTotal { get; set; }
        public string CurrentStage { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

}
