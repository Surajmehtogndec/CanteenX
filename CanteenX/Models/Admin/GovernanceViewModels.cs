namespace CanteenX.Models.Admin
{
    public class PlatformSettingsViewModel
    {
        public bool IsMaintenanceMode { get; set; }
        public string MaintenanceMessage { get; set; } = string.Empty;
        public bool IsAnnouncementActive { get; set; }
        public string? AnnouncementBanner { get; set; }
        public int DefaultPrepTimeMinutes { get; set; } = 15;
        public decimal PlatformCommissionPercent { get; set; } = 0m;
        public string? UpdatedBy { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class AdminAuditLogsViewModel
    {
        public string SelectedRole { get; set; } = "All";
        public string SelectedActionType { get; set; } = "All";
        public string SearchTerm { get; set; } = string.Empty;
        public string FromDate { get; set; } = string.Empty;
        public string ToDate { get; set; } = string.Empty;
        public List<AdminAuditLogItem> Logs { get; set; } = new();
    }

    public class AdminAuditLogItem
    {
        public int AuditLogId { get; set; }
        public string AdminName { get; set; } = string.Empty;
        public string UserRole { get; set; } = "Admin";
        public string ActionType { get; set; } = string.Empty;
        public string EntityName { get; set; } = string.Empty;
        public string? TargetId { get; set; }
        public string Details { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
    public class PublicPlatformSettingsDto
    {
        public bool IsMaintenanceMode { get; set; }
        public string MaintenanceMessage { get; set; } = "CanteenX is currently under scheduled maintenance. Ordering will resume shortly.";
        public bool IsAnnouncementActive { get; set; }
        public string? AnnouncementBanner { get; set; }
        public int DefaultPrepTimeMinutes { get; set; } = 15;
    }
    // ==================== GLOBAL MENU MODERATION ====================
    public class GlobalMenuItemViewModel
    {
        public int MenuItemId { get; set; }
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = string.Empty;
        public bool CanteenIsActive { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public string Price { get; set; } = "0.00";
        public decimal NumericPrice { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsAvailable { get; set; }
        public int TotalOrdersCount { get; set; }
    }

    public class CanteenFilterOption
    {
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = string.Empty;
    }

    public class GlobalMenuModerationApiData
    {
        public int TotalItems { get; set; }
        public int AvailableItems { get; set; }
        public int OutOfStockItems { get; set; }
        public List<CanteenFilterOption> Canteens { get; set; } = new();
        public List<GlobalMenuItemViewModel> Items { get; set; } = new();
    }

    public class MenuModerationPageViewModel
    {
        public int? SelectedCanteenId { get; set; }
        public string SelectedStatus { get; set; } = "All";
        public string SearchTerm { get; set; } = string.Empty;
        public int TotalItems { get; set; }
        public int AvailableItems { get; set; }
        public int OutOfStockItems { get; set; }
        public List<CanteenFilterOption> Canteens { get; set; } = new();
        public List<GlobalMenuItemViewModel> Items { get; set; } = new();
    }

    // ==================== CANTEEN SETTLEMENTS ====================
    public class CanteenSettlementRowViewModel
    {
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = string.Empty;
        public string? Location { get; set; }
        public string? OwnerName { get; set; }
        public string? OwnerEmail { get; set; }
        public int PaidOrdersCount { get; set; }
        public int ItemsSoldCount { get; set; }
        public decimal GrossRevenue { get; set; }
        public decimal CommissionPercent { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal NetPayable { get; set; }
    }

    public class CanteenSettlementsViewModel
    {
        public int? SelectedCanteenId { get; set; }
        public string FromDate { get; set; } = string.Empty;
        public string ToDate { get; set; } = string.Empty;
        public decimal PlatformCommissionPercent { get; set; }
        public int TotalPaidOrders { get; set; }
        public decimal TotalGrossRevenue { get; set; }
        public decimal TotalPlatformCommission { get; set; }
        public decimal TotalNetPayable { get; set; }
        public List<CanteenSettlementRowViewModel> Canteens { get; set; } = new();
    }

}
