using CanteenX.Models.Admin;
using CanteenX.Models.Auth;

namespace CanteenX.Service.Interface
{
    public interface IAdminService
    {
        // PDF Generation
        byte[] GenerateUsersPdf(List<ExportPdfDto> users);

        // API Calls
        Task<UserProfileDto?> GetProfileDataAsync(string userId, CancellationToken cancellationToken = default);
        Task<List<CanteenStaffDto>> GetCanteenStaffAsync();
        Task<AuthResponseDto?> RegisterCanteenStaffAsync(RegisterCanteensDto model);
        Task RevokeTokenAsync(string refreshToken);
        Task<ApiResponseDto?> AddCanteenAsync(AddCanteens dto);
        Task<HttpResponseMessage> UpdateProfileAsync(string userId, UserProfileDto model, string token);
        Task<HttpResponseMessage> GetUserDirectoryAsync(string queryString, string token, CancellationToken cancellationToken);
        Task<HttpResponseMessage> UpdateUserAsync(string id, EditUserViewModel model, string token, CancellationToken cancellationToken);
        Task<HttpResponseMessage> DeleteUserAsync(string id, string token, CancellationToken cancellationToken);
        Task<HttpResponseMessage> GetCanteensDirectoryAsync(string queryString, string token, CancellationToken cancellationToken);
        Task<HttpResponseMessage> DeleteCanteenAsync(int canteenId, string token, CancellationToken cancellationToken);
        Task<AdminCanteenNotificationsViewModel> GetNotificationsAsync(
            string token,
            int? canteenId = null,
            string? filter = "All",
            CancellationToken ct = default);
        Task<(bool Success, string Message)> SendNotificationAsync(
            string token,
            int canteenId,
            string title,
            string message,
            CancellationToken ct = default);
        Task<(bool Success, string Message)> ReplyNotificationAsync(
            string token,
            int notificationId,
            string message,
            CancellationToken ct = default);

        Task<bool> MarkNotificationReadAsync(
            string token,
            int notificationId,
            CancellationToken ct = default);

        Task<bool> ClearNotificationAsync(
            string token,
            int notificationId,
            CancellationToken ct = default);

        Task<AdminDashboardViewModel> GetDashboardAsync(
         string token,
         int days = 7,
         CancellationToken cancellationToken = default);

        Task<(bool Success, string Message)> ToggleCanteenStatusAsync(
            string token,
            int canteenId,
            bool isActive,
            CancellationToken cancellationToken = default);


        Task<(bool Success, string Message)> ForceOverrideOrderStageAsync(
          string token,
          int canteenOrderId,
          string newStage,
          CancellationToken cancellationToken = default);

        Task<(bool Success, string Message)> ReconcileOrderPaymentAsync(
            string token,
            int orderId,
            string paymentStatus,
            string? transactionReference = null,
            CancellationToken cancellationToken = default);

        Task<(bool Success, string Message)> ForceResetUserPasswordAsync(
            string token,
            string userIdentifier,
            string newPassword,
            CancellationToken cancellationToken = default);

        Task<(bool Success, string Message, int AffectedCount)> CleanupAbandonedOrdersAsync(
            string token,
            int olderThanHours = 2,
            CancellationToken cancellationToken = default);

        Task<PlatformSettingsViewModel> GetPlatformSettingsAsync(string token, CancellationToken cancellationToken = default);
        Task<(bool Success, string Message)> UpdatePlatformSettingsAsync(string token, PlatformSettingsViewModel model, CancellationToken cancellationToken = default);
        Task<List<AdminAuditLogItem>> GetAuditLogsAsync(
          string token,
          string? role = null,
          string? actionType = null,
          string? search = null,
          string? fromDate = null,
          string? toDate = null,
          int limit = 200,
          CancellationToken cancellationToken = default);
        Task<GlobalMenuModerationApiData> GetGlobalMenuItemsAsync(string token, int? canteenId = null, string? status = null, string? search = null, CancellationToken cancellationToken = default);
        Task<(bool Success, string Message, bool IsAvailable)> ToggleGlobalMenuItemAsync(string token, int menuItemId, bool isAvailable, string? reason = null, CancellationToken cancellationToken = default);
        Task<(bool Success, string Message)> DeleteGlobalMenuItemAsync(string token, int menuItemId, string? reason = null, CancellationToken cancellationToken = default);

        Task<CanteenSettlementsViewModel> GetCanteenSettlementsAsync(string token, string? fromDate = null, string? toDate = null, int? canteenId = null, CancellationToken cancellationToken = default);
        Task<(byte[]? Bytes, string FileName)> DownloadSettlementPdfAsync(string token, string? fromDate = null, string? toDate = null, int? canteenId = null, CancellationToken cancellationToken = default);

    }
}
