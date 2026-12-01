namespace CanteenX.Models.CanteenOwner
{
    public class CanteenNotificationsViewModel
    {
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = "My Canteen";
        public int UnreadCount { get; set; }
        public int TotalThreadsCount { get; set; }
        public string SelectedFilter { get; set; } = "All";
        public List<NotificationThreadItem> Threads { get; set; } = new();
    }

    public class NotificationThreadItem
    {
        public int NotificationId { get; set; }
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = string.Empty;
        public string SenderRole { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<NotificationReplyItem> Replies { get; set; } = new();
    }


    public class NotificationReplyItem
    {
        public int NotificationId { get; set; }
        public string SenderRole { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}
