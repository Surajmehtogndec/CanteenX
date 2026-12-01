using CanteenX.Models.CanteenOwner;
using CanteenX.Models.Auth;
namespace CanteenX.Service.CanteenOwner
{
    public interface ICanteenOwnerService
    {
        Task<int> GetCanteenIdByUserIdAsync(string userId, string token);
        Task<ApiResponseDto?> AddMenuItemAsync(AddMenuItems dto, CancellationToken cancellationToken);
        Task RevokeTokenAsync(string refreshToken);
        Task<CanteenProfileDto?> GetCanteenProfileDataAsync(string userId, string token, CancellationToken cancellationToken);
        Task<CanteenOwnerDashboardViewModel> GetDashboardAsync(string token, CancellationToken cancellationToken);
        Task<CanteenTransactionsViewModel> GetTransactionsAsync(string token, string? paymentStatus = null,
            string? search = null, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default);

        Task<CanteenOrderHistoryViewModel> GetOrderHistoryAsync(string token, string? stage = null, string? search = null,
            int page = 1, int pageSize = 10, CancellationToken cancellationToken = default);


        Task<CanteenMenuItemsViewModel> GetAllMenuItemsAsync(string token, string? availability = null, string? search = null, int page = 1, int pageSize = 10, CancellationToken cancellationToken = default);
        Task<(bool Success, string Message)> UpdateMenuItemAsync(string token, EditMenuItemInputModel input, CancellationToken cancellationToken = default);
        Task<(bool Success, string Message)> DeleteMenuItemAsync(string token, int menuItemId, CancellationToken cancellationToken = default);

        Task<CanteenMonthlyReportViewModel> GetMonthlyReportAsync(string token, int? year = null, int? month = null, CancellationToken cancellationToken = default);
        Task<CanteenOwnerMyProfileViewModel> GetMyProfileAsync(string token, CancellationToken cancellationToken = default);
        Task<(bool Success, string Message)> UpdateMyProfileAsync(string token, UpdateMyProfileInputModel input, CancellationToken cancellationToken = default);
        Task<(bool Success, string Message)> ToggleCanteenStatusAsync(string token, bool isActive, CancellationToken cancellationToken = default);
        Task<(bool Success, string Message)> ChangePasswordAsync(string token, ChangePasswordInputModel input, CancellationToken cancellationToken = default);

        Task<CanteenNotificationsViewModel> GetNotificationsAsync(string token, string? filter = null, CancellationToken ct = default);
        Task<int> GetUnreadNotificationCountAsync(string token, CancellationToken ct = default);
        Task<(bool Success, string Message)> SendMessageToAdminAsync(string token, string title, string message, CancellationToken ct = default);

        Task<(bool Success, string Message)> ReplyNotificationAsync(string token, int notificationId, string message, CancellationToken ct = default);
        Task MarkNotificationReadAsync(string token, int notificationId, CancellationToken ct = default);

        Task MarkAllNotificationsReadAsync(string token, CancellationToken ct = default);
        Task ClearNotificationAsync(string token, int notificationId, CancellationToken ct = default);

        Task ClearAllNotificationsAsync(string token, CancellationToken ct = default);
    }
}
