namespace CanteenX.Models.CanteenOwner
{
    public class CanteenMonthlyReportViewModel
    {
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = "My Canteen";

        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthName { get; set; } = string.Empty;

        public decimal TotalRevenue { get; set; }
        public decimal PreviousMonthRevenue { get; set; }
        public decimal RevenueGrowthPercent { get; set; }
        public int PaidOrdersCount { get; set; }
        public int PendingOrFailedOrdersCount { get; set; }
        public int TotalItemsSold { get; set; }
        public decimal AverageOrderValue { get; set; }
        public string PeakDayLabel { get; set; } = "N/A";
        public decimal PeakDayRevenue { get; set; }

        public List<MonthlyDailyStatRow> DailyStats { get; set; } = new();
        public List<MonthlyTopItemRow> TopItems { get; set; } = new();
        public List<MonthlyPaymentMethodRow> PaymentMethods { get; set; } = new();
    }
    public class MonthlyDailyStatRow
    {
        public int Day { get; set; }
        public string DateLabel { get; set; } = string.Empty;
        public string FullDate { get; set; } = string.Empty;
        public int PaidOrdersCount { get; set; }
        public int ItemsSold { get; set; }
        public decimal Revenue { get; set; }
    }
    public class MonthlyTopItemRow
    {
        public int MenuItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public int TotalSoldQty { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal RevenueSharePercent { get; set; }
    }

    public class MonthlyPaymentMethodRow
    {
        public string Method { get; set; } = string.Empty;
        public int OrdersCount { get; set; }
        public decimal TotalAmount { get; set; }
    }

}
