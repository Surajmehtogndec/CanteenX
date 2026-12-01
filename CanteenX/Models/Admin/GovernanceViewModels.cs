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

}
