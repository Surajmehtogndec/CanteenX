using CanteenX.Models.Admin;
using CanteenX.Models.Auth;
using CanteenX.Models.CanteenOwner;
using CanteenX.Service.Interface;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Net.Http.Headers;
using System.Text.Json;

namespace CanteenX.Services
{
    public class AdminService : IAdminService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<AdminService> _logger;
        private const string ApiClientName = "CanteenX.Api";

        public AdminService(IHttpClientFactory httpClientFactory, ILogger<AdminService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }
        public byte[] GenerateUsersPdf(List<ExportPdfDto> users)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    // 1. HEADER
                    page.Header().PaddingBottom(20).Row(row =>
                    {
                        string basePath = System.IO.Directory.GetCurrentDirectory();
                        string canteenLogoPath = System.IO.Path.Combine(basePath, "wwwroot", "img", "CanteenXLogo.png");
                        string gndecLogoPath = System.IO.Path.Combine(basePath, "wwwroot", "img", "GNDEC.jpg");

                        // Left Logo
                        row.ConstantItem(70).Height(60).Element(imgContainer =>
                        {
                            if (System.IO.File.Exists(canteenLogoPath))
                            {
                                imgContainer.Image(canteenLogoPath).FitArea();
                            }
                            else
                            {
                                imgContainer.AlignCenter().AlignMiddle().Text("CanteenX").FontSize(10);
                            }
                        });

                        // Center Text
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().AlignCenter().Text("Guru Nanak Dev Engineering College Ludhiana")
                                .FontSize(18).SemiBold().FontColor(Colors.Blue.Darken2);

                            col.Item().AlignCenter().Text("CanteenX ")
                                .FontSize(14).FontColor(Colors.Red.Medium);

                            col.Item().AlignCenter().Text($"Generated on: {DateTime.Now:dd MMM yyyy hh:mm tt}")
                                .FontSize(10).FontColor(Colors.Grey.Medium);
                        });

                        // Right Logo
                        row.ConstantItem(70).Height(80).Element(imgContainer =>
                        {
                            if (System.IO.File.Exists(gndecLogoPath))
                            {
                                imgContainer.Image(gndecLogoPath).FitArea();
                            }
                            else
                            {
                                imgContainer.AlignCenter().AlignMiddle().Text("GNDEC").FontSize(10);
                            }
                        });
                    }); // <-- YAHAN HEADER ROW CLOSE HONA CHAHIYE THA (Jo missing tha)

                    // 2. CONTENT (Table)
                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(); columns.RelativeColumn();
                            columns.RelativeColumn(); columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        table.Header(header =>
                        {
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Name").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Email").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Role").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Status").SemiBold();
                            header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text("Joined").SemiBold();
                        });

                        foreach (var user in users)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(4).Text(user.FullName ?? "_");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(4).Text(user.Email ?? "_");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(4).Text(user.Role ?? "_");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(4).Text(user.Status ?? "_");
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(4).Text(user.JoinedDate ?? "_");
                        }
                    });

                    // 3. FOOTER
                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Page "); x.CurrentPageNumber(); x.Span(" of "); x.TotalPages();
                    });
                });
            }); // <-- DOCUMENT CREATE YAHAN CLOSE HOGA

            return document.GeneratePdf();
        }


        // ==========================================
        // API CALL LOGIC
        // ==========================================
        public async Task<UserProfileDto?> GetProfileDataAsync(string userId, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                var response = await client.GetAsync($"api/admin/loadprofiledata/{userId}", cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    var apiResponse = await response.Content.ReadFromJsonAsync<ApiAdminResponseDto<UserProfileDto>>(cancellationToken: cancellationToken);
                    return apiResponse?.Data;
                }
                _logger.LogWarning("API Error: {StatusCode} while fetching profile.", response.StatusCode);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in GetProfileDataAsync.");
                return null;
            }
        }

        public async Task<List<CanteenStaffDto>> GetCanteenStaffAsync()
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            var response = await client.GetAsync("api/admin/canteen-staff");

            if (!response.IsSuccessStatusCode) return new List<CanteenStaffDto>();

            var result = await response.Content.ReadFromJsonAsync<CanteenStaffResponseDto>();
            return result?.Data ?? new List<CanteenStaffDto>();
        }

        public async Task<AuthResponseDto?> RegisterCanteenStaffAsync(RegisterCanteensDto model)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            var response = await client.PostAsJsonAsync("api/admin/CanteenStaffRegister", new
            {
                model.FullName, model.Email, model.PhoneNumber, model.Password, model.ConfirmPassword
            });
            return await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        }

        public async Task RevokeTokenAsync(string refreshToken)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            await client.PostAsJsonAsync("api/Auth/revoke-token", new { Token = refreshToken });
        }

        public async Task<ApiResponseDto?> AddCanteenAsync(AddCanteens dto)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var formdata = new MultipartFormDataContent();

            formdata.Add(new StringContent(dto.UserId), "UserId");
            formdata.Add(new StringContent(dto.Location ?? ""), "Location");
            formdata.Add(new StringContent(dto.Description ?? ""), "Description");
            formdata.Add(new StringContent(dto.IsActive.ToString()), "IsActive");

            if (dto.ImageUrl != null)
            {
                var streamContent = new StreamContent(dto.ImageUrl.OpenReadStream());
                streamContent.Headers.ContentType = new MediaTypeHeaderValue(dto.ImageUrl.ContentType);
                formdata.Add(streamContent, "ImageUrl", dto.ImageUrl.FileName);
            }

            var response = await client.PostAsync("api/admin/canteen", formdata);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<ApiResponseDto>();
        }

        public async Task<HttpResponseMessage> UpdateProfileAsync(string userId, UserProfileDto model, string token)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var request = new HttpRequestMessage(HttpMethod.Put, $"api/admin/updateprofiledata/{userId}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content = JsonContent.Create(new { model.FullName, model.Email, model.PhoneNumber, model.IsActive });
            return await client.SendAsync(request);
        }

        public async Task<HttpResponseMessage> GetUserDirectoryAsync(string queryString, string token, CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/admin/user-directory?{queryString}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Accept.ParseAdd("application/json");
            return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }

        public async Task<HttpResponseMessage> UpdateUserAsync(string id, EditUserViewModel model, string token, CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var request = new HttpRequestMessage(HttpMethod.Put, $"api/admin/updateuserdirectory/{Uri.EscapeDataString(id)}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content = JsonContent.Create(new { model.FullName, model.Email, model.Role, model.IsActive });
            return await client.SendAsync(request, cancellationToken);
        }

        public async Task<HttpResponseMessage> DeleteUserAsync(string id, string token, CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/admin/deleteuserdirectory/{id}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return await client.SendAsync(request, cancellationToken);
        }


        public async Task<HttpResponseMessage> GetCanteensDirectoryAsync(string queryString, string token, CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var request = new HttpRequestMessage(HttpMethod.Get, $"api/admin/canteen-directory?{queryString}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Accept.ParseAdd("application/json");
            return await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }

        public async Task<HttpResponseMessage> DeleteCanteenAsync(int canteenId, string token, CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/admin/deletecanteen/{canteenId}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return await client.SendAsync(request, cancellationToken);
        }




        // ==========================================
        // CANTEEN NOTIFICATIONS & SUPPORT
        // ==========================================
        private sealed class NotificationApiWrapper<T>
        {
            public bool Success { get; set; }
            public string? Message { get; set; }
            public T? Data { get; set; }
        }

        public async Task<AdminCanteenNotificationsViewModel> GetNotificationsAsync(
            string token,
            int? canteenId = null,
            string? filter = "All",
            CancellationToken cancellationToken = default)
        {
            var activeFilter = string.IsNullOrWhiteSpace(filter) ? "All" : filter;
            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);

                // 1. Canteens Dropdown Fetch Karein
                var canteens = new List<AdminCanteenOption>();
                using (var canteenReq = new HttpRequestMessage(HttpMethod.Get, "api/admin/notifications/canteens"))
                {
                    canteenReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    canteenReq.Headers.Accept.ParseAdd("application/json");

                    var canteenRes = await client.SendAsync(canteenReq, cancellationToken);
                    if (canteenRes.IsSuccessStatusCode)
                    {
                        var wrapper = await canteenRes.Content
                            .ReadFromJsonAsync<NotificationApiWrapper<List<AdminCanteenOption>>>(jsonOptions, cancellationToken);
                        if (wrapper?.Data != null)
                            canteens = wrapper.Data;
                    }
                }

                // 2. Notification Threads Fetch Karein
                var threads = new List<NotificationThreadItem>();
                var threadUrl = "api/admin/notifications" +
                                (canteenId.HasValue && canteenId.Value > 0 ? $"?canteenId={canteenId.Value}" : "");

                using (var threadReq = new HttpRequestMessage(HttpMethod.Get, threadUrl))
                {
                    threadReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    threadReq.Headers.Accept.ParseAdd("application/json");

                    var threadRes = await client.SendAsync(threadReq, cancellationToken);
                    if (threadRes.IsSuccessStatusCode)
                    {
                        var wrapper = await threadRes.Content
                            .ReadFromJsonAsync<NotificationApiWrapper<List<NotificationThreadItem>>>(jsonOptions, cancellationToken);
                        if (wrapper?.Data != null)
                            threads = wrapper.Data;
                    }
                    else
                    {
                        _logger.LogWarning("API Error {StatusCode} while fetching admin notifications.", threadRes.StatusCode);
                    }
                }

                int unreadCount = threads.Count(t => !t.IsRead);

                // 3. Filter Apply Karein
                if (activeFilter.Equals("Unread", StringComparison.OrdinalIgnoreCase))
                    threads = threads.Where(t => !t.IsRead).ToList();
                else if (activeFilter.Equals("FromCanteens", StringComparison.OrdinalIgnoreCase))
                    threads = threads.Where(t => t.SenderRole == "CanteenOwner").ToList();
                else if (activeFilter.Equals("SentByAdmin", StringComparison.OrdinalIgnoreCase))
                    threads = threads.Where(t => t.SenderRole == "Admin").ToList();

                return new AdminCanteenNotificationsViewModel
                {
                    SelectedCanteenId = canteenId,
                    SelectedFilter = activeFilter,
                    UnreadCount = unreadCount,
                    TotalThreadsCount = threads.Count,
                    Canteens = canteens,
                    Threads = threads
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in GetNotificationsAsync.");
                return new AdminCanteenNotificationsViewModel
                {
                    SelectedCanteenId = canteenId,
                    SelectedFilter = activeFilter
                };
            }
        }

        public async Task<(bool Success, string Message)> SendNotificationAsync(
            string token,
            int canteenId,
            string title,
            string message,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(HttpMethod.Post, "api/admin/notifications/send");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Content = JsonContent.Create(new { canteenId, title, message });

                var response = await client.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadFromJsonAsync<NotificationApiWrapper<object>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (
                    response.IsSuccessStatusCode,
                    body?.Message ?? (response.IsSuccessStatusCode ? "Notification sent to canteen." : "Failed to send notification.")
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending notification to canteen {CanteenId}.", canteenId);
                return (false, "An error occurred while sending notification.");
            }
        }

        public async Task<(bool Success, string Message)> ReplyNotificationAsync(
            string token,
            int notificationId,
            string message,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(HttpMethod.Post, $"api/admin/notifications/{notificationId}/reply");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Content = JsonContent.Create(new { message });

                var response = await client.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadFromJsonAsync<NotificationApiWrapper<object>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (
                    response.IsSuccessStatusCode,
                    body?.Message ?? (response.IsSuccessStatusCode ? "Reply sent." : "Failed to send reply.")
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error replying to notification {NotificationId}.", notificationId);
                return (false, "An error occurred while sending reply.");
            }
        }

        public async Task<bool> MarkNotificationReadAsync(
            string token,
            int notificationId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(HttpMethod.Patch, $"api/admin/notifications/{notificationId}/read");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                var response = await client.SendAsync(request, cancellationToken);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking notification {NotificationId} as read.", notificationId);
                return false;
            }
        }

        public async Task<bool> ClearNotificationAsync(
            string token,
            int notificationId,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(HttpMethod.Delete, $"api/admin/notifications/{notificationId}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                var response = await client.SendAsync(request, cancellationToken);
                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error clearing notification {NotificationId}.", notificationId);
                return false;
            }
        }



        public async Task<AdminDashboardViewModel> GetDashboardAsync(
         string token,
         int days = 7,
         CancellationToken cancellationToken = default)
        {
            days = days == 30 ? 30 : 7;
            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(HttpMethod.Get, $"api/admin/dashboard?days={days}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Headers.Accept.ParseAdd("application/json");

                var response = await client.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("API Error {StatusCode} while fetching admin dashboard.", response.StatusCode);
                    return new AdminDashboardViewModel { RangeDays = days };
                }

                var wrapper = await response.Content
                    .ReadFromJsonAsync<NotificationApiWrapper<AdminDashboardViewModel>>(jsonOptions, cancellationToken);

                return wrapper?.Data ?? new AdminDashboardViewModel { RangeDays = days };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in GetDashboardAsync.");
                return new AdminDashboardViewModel { RangeDays = days };
            }
        }

        public async Task<(bool Success, string Message)> ToggleCanteenStatusAsync(
            string token,
            int canteenId,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(
                    HttpMethod.Patch,
                    $"api/admin/canteens/{canteenId}/toggle-status?isActive={isActive.ToString().ToLowerInvariant()}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                var response = await client.SendAsync(request, cancellationToken);
                var body = await response.Content
                    .ReadFromJsonAsync<NotificationApiWrapper<object>>(jsonOptions, cancellationToken);

                return (
                    response.IsSuccessStatusCode,
                    body?.Message ?? (response.IsSuccessStatusCode ? "Canteen status updated." : "Failed to update canteen status.")
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling status for canteen {CanteenId}.", canteenId);
                return (false, "An error occurred while updating canteen status.");
            }
        }

        // ==========================================
        // PHASE 2: ZERO-DB ADMIN CONTROLS
        // ==========================================
        private sealed class CleanupApiResponse
        {
            public bool Success { get; set; }
            public string? Message { get; set; }
            public int AffectedCount { get; set; }
        }

        public async Task<(bool Success, string Message)> ForceOverrideOrderStageAsync(
            string token,
            int canteenOrderId,
            string newStage,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(HttpMethod.Post, "api/admin/orders/force-stage");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Content = JsonContent.Create(new { canteenOrderId, newStage });

                var response = await client.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadFromJsonAsync<NotificationApiWrapper<object>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (
                    response.IsSuccessStatusCode,
                    body?.Message ?? (response.IsSuccessStatusCode ? "Order stage updated." : "Failed to override stage.")
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error overriding stage for CanteenOrder {CanteenOrderId}.", canteenOrderId);
                return (false, "An error occurred while updating order stage.");
            }
        }

        public async Task<(bool Success, string Message)> ReconcileOrderPaymentAsync(
            string token,
            int orderId,
            string paymentStatus,
            string? transactionReference = null,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(HttpMethod.Post, "api/admin/orders/reconcile-payment");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Content = JsonContent.Create(new { orderId, paymentStatus, transactionReference });

                var response = await client.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadFromJsonAsync<NotificationApiWrapper<object>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (
                    response.IsSuccessStatusCode,
                    body?.Message ?? (response.IsSuccessStatusCode ? "Payment reconciled." : "Failed to reconcile payment.")
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reconciling payment for Order {OrderId}.", orderId);
                return (false, "An error occurred while reconciling payment.");
            }
        }

        public async Task<(bool Success, string Message)> ForceResetUserPasswordAsync(
            string token,
            string userIdentifier,
            string newPassword,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(HttpMethod.Post, "api/admin/users/force-reset-password");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Content = JsonContent.Create(new { userIdentifier, newPassword });

                var response = await client.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadFromJsonAsync<NotificationApiWrapper<object>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (
                    response.IsSuccessStatusCode,
                    body?.Message ?? (response.IsSuccessStatusCode ? "Password reset successful." : "Password reset failed.")
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting password for user {Identifier}.", userIdentifier);
                return (false, "An error occurred while resetting user password.");
            }
        }

        public async Task<(bool Success, string Message, int AffectedCount)> CleanupAbandonedOrdersAsync(
            string token,
            int olderThanHours = 2,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    $"api/admin/orders/cleanup-abandoned?olderThanHours={olderThanHours}");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                var response = await client.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadFromJsonAsync<CleanupApiResponse>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (
                    response.IsSuccessStatusCode,
                    body?.Message ?? "Cleanup completed.",
                    body?.AffectedCount ?? 0
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cleaning up abandoned orders.");
                return (false, "An error occurred during cleanup.", 0);
            }
        }


        // ==========================================
        // PHASE 3: GOVERNANCE (SETTINGS & AUDIT LOGS)
        // ==========================================
        public async Task<PlatformSettingsViewModel> GetPlatformSettingsAsync(
            string token,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(HttpMethod.Get, "api/admin/settings");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                var response = await client.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return new PlatformSettingsViewModel();

                var wrapper = await response.Content.ReadFromJsonAsync<NotificationApiWrapper<PlatformSettingsViewModel>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return wrapper?.Data ?? new PlatformSettingsViewModel();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching platform settings.");
                return new PlatformSettingsViewModel();
            }
        }

        public async Task<(bool Success, string Message)> UpdatePlatformSettingsAsync(
            string token,
            PlatformSettingsViewModel model,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var request = new HttpRequestMessage(HttpMethod.Put, "api/admin/settings");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Content = JsonContent.Create(model);

                var response = await client.SendAsync(request, cancellationToken);
                var body = await response.Content.ReadFromJsonAsync<NotificationApiWrapper<object>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (
                    response.IsSuccessStatusCode,
                    body?.Message ?? (response.IsSuccessStatusCode ? "Settings saved." : "Failed to save settings.")
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating platform settings.");
                return (false, "An error occurred while saving settings.");
            }
        }

        public async Task<List<AdminAuditLogItem>> GetAuditLogsAsync(
     string token,
     string? role = null,
     string? actionType = null,
     string? search = null,
     string? fromDate = null,
     string? toDate = null,
     int limit = 200,
     CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                var queryParams = new List<string> { $"limit={limit}" };

                if (!string.IsNullOrWhiteSpace(role) && role != "All")
                    queryParams.Add($"role={Uri.EscapeDataString(role)}");
                if (!string.IsNullOrWhiteSpace(actionType) && actionType != "All")
                    queryParams.Add($"actionType={Uri.EscapeDataString(actionType)}");
                if (!string.IsNullOrWhiteSpace(search))
                    queryParams.Add($"search={Uri.EscapeDataString(search)}");
                if (!string.IsNullOrWhiteSpace(fromDate))
                    queryParams.Add($"fromDate={Uri.EscapeDataString(fromDate)}");
                if (!string.IsNullOrWhiteSpace(toDate))
                    queryParams.Add($"toDate={Uri.EscapeDataString(toDate)}");

                var url = "api/admin/audit-logs?" + string.Join("&", queryParams);
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                var response = await client.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return new List<AdminAuditLogItem>();

                var wrapper = await response.Content.ReadFromJsonAsync<NotificationApiWrapper<List<AdminAuditLogItem>>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return wrapper?.Data ?? new List<AdminAuditLogItem>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching audit logs.");
                return new List<AdminAuditLogItem>();
            }
        }

        public async Task<GlobalMenuModerationApiData> GetGlobalMenuItemsAsync(
     string token, int? canteenId = null, string? status = null, string? search = null, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                var query = new List<string>();
                if (canteenId.HasValue && canteenId.Value > 0) query.Add($"canteenId={canteenId.Value}");
                if (!string.IsNullOrWhiteSpace(status) && status != "All") query.Add($"status={Uri.EscapeDataString(status)}");
                if (!string.IsNullOrWhiteSpace(search)) query.Add($"search={Uri.EscapeDataString(search)}");

                var url = "api/admin/menu-moderation" + (query.Any() ? "?" + string.Join("&", query) : "");
                using var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                var res = await client.SendAsync(req, cancellationToken);
                if (!res.IsSuccessStatusCode) return new GlobalMenuModerationApiData();

                var wrapper = await res.Content.ReadFromJsonAsync<NotificationApiWrapper<GlobalMenuModerationApiData>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken);

                return wrapper?.Data ?? new GlobalMenuModerationApiData();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading global menu moderation items.");
                return new GlobalMenuModerationApiData();
            }
        }

        public async Task<(bool Success, string Message, bool IsAvailable)> ToggleGlobalMenuItemAsync(
            string token, int menuItemId, bool isAvailable, string? reason = null, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                using var req = new HttpRequestMessage(HttpMethod.Patch, $"api/admin/menu-moderation/{menuItemId}/status");
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                req.Content = JsonContent.Create(new { isAvailable, reason });

                var res = await client.SendAsync(req, cancellationToken);
                var body = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
                var msg = body.TryGetProperty("message", out var m) ? m.GetString() ?? "Updated." : "Updated.";
                return (res.IsSuccessStatusCode, msg, isAvailable);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, isAvailable);
            }
        }

        public async Task<(bool Success, string Message)> DeleteGlobalMenuItemAsync(
            string token, int menuItemId, string? reason = null, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                var url = $"api/admin/menu-moderation/{menuItemId}" +
                          (!string.IsNullOrWhiteSpace(reason) ? $"?reason={Uri.EscapeDataString(reason)}" : "");
                using var req = new HttpRequestMessage(HttpMethod.Delete, url);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                var res = await client.SendAsync(req, cancellationToken);
                var body = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
                var msg = body.TryGetProperty("message", out var m) ? m.GetString() ?? "Deleted." : "Deleted.";
                return (res.IsSuccessStatusCode, msg);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<CanteenSettlementsViewModel> GetCanteenSettlementsAsync(
            string token, string? fromDate = null, string? toDate = null, int? canteenId = null, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                var query = new List<string>();
                if (!string.IsNullOrWhiteSpace(fromDate)) query.Add($"fromDate={Uri.EscapeDataString(fromDate)}");
                if (!string.IsNullOrWhiteSpace(toDate)) query.Add($"toDate={Uri.EscapeDataString(toDate)}");
                if (canteenId.HasValue && canteenId.Value > 0) query.Add($"canteenId={canteenId.Value}");

                var url = "api/admin/settlements" + (query.Any() ? "?" + string.Join("&", query) : "");
                using var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                var res = await client.SendAsync(req, cancellationToken);
                if (!res.IsSuccessStatusCode) return new CanteenSettlementsViewModel();

                var wrapper = await res.Content.ReadFromJsonAsync<NotificationApiWrapper<CanteenSettlementsViewModel>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken);

                return wrapper?.Data ?? new CanteenSettlementsViewModel();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading canteen settlements.");
                return new CanteenSettlementsViewModel();
            }
        }

        public async Task<(byte[]? Bytes, string FileName)> DownloadSettlementPdfAsync(
            string token, string? fromDate = null, string? toDate = null, int? canteenId = null, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                var query = new List<string>();
                if (!string.IsNullOrWhiteSpace(fromDate)) query.Add($"fromDate={Uri.EscapeDataString(fromDate)}");
                if (!string.IsNullOrWhiteSpace(toDate)) query.Add($"toDate={Uri.EscapeDataString(toDate)}");
                if (canteenId.HasValue && canteenId.Value > 0) query.Add($"canteenId={canteenId.Value}");

                var url = "api/admin/settlements/export-pdf" + (query.Any() ? "?" + string.Join("&", query) : "");
                using var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

                var res = await client.SendAsync(req, cancellationToken);
                if (!res.IsSuccessStatusCode) return (null, "Settlement.pdf");

                var bytes = await res.Content.ReadAsByteArrayAsync(cancellationToken);
                var fileName = res.Content.Headers.ContentDisposition?.FileNameStar
                               ?? res.Content.Headers.ContentDisposition?.FileName?.Trim('"')
                               ?? $"CanteenX_Settlement_{DateTime.Now:yyyyMMdd}.pdf";

                return (bytes, fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading settlement PDF.");
                return (null, "Settlement.pdf");
            }
        }
    }
}