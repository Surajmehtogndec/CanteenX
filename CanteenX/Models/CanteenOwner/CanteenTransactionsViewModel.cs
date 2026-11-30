namespace CanteenX.Models.CanteenOwner
{
    public class CanteenTransactionsViewModel
    {
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = "My Canteen";

        public decimal TotalPaidAmount { get; set; }
        public decimal TodayPaidAmount { get; set; }
        public decimal PendingAmount { get; set; }
        public int TotalTransactionsCount { get; set; }

        // Pagination Metadata
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalRecords { get; set; }
        public int TotalPages { get; set; } = 1;

        // Active Filter Values
        public string SelectedStatus { get; set; } = "All";
        public string? Search { get; set; }

        public List<CanteenTransactionRow> Transactions { get; set; } = new();
    }


    public class CanteenTransactionRow
    {
        public int CanteenOrderId { get; set; }
        public int OrderId { get; set; }
        public string TransactionRef { get; set; } = string.Empty;
        public string? RazorpayPaymentId { get; set; }
        public string? RazorPayOrderId { get; set; }
        public string Provider { get; set; } = "Razorpay";
        public string? PaymentMethod { get; set; }
        public string ItemsSummary { get; set; } = string.Empty;
        public int TotalItems { get; set; }
        public decimal Amount { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public string OrderStage { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
