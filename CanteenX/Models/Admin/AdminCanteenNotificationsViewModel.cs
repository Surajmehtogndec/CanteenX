using CanteenX.Models.CanteenOwner;

namespace CanteenX.Models.Admin
{
    public class AdminCanteenNotificationsViewModel
    {
        public int? SelectedCanteenId { get; set; }
        public string SelectedFilter { get; set; } = "All";
        public int UnreadCount { get; set; }
        public int TotalThreadsCount { get; set; }

        public List<AdminCanteenOption> Canteens { get; set; } = new();
        public List<NotificationThreadItem> Threads { get; set; } = new();
    }
    public class AdminCanteenOption
    {
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = string.Empty;
    }
}
