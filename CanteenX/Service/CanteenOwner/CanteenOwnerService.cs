using CanteenX.Models.Auth;
using CanteenX.Models.CanteenOwner;
using CanteenX.Models.Orders;
using CanteenX.Services;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
namespace CanteenX.Service.CanteenOwner
{
    public class CanteenOwnerService : ICanteenOwnerService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<CanteenOwnerService> _logger;
        private const string ApiClientName = "CanteenX.Api";


        public CanteenOwnerService(IHttpClientFactory httpClientFactory, ILogger<CanteenOwnerService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }


        public async Task RevokeTokenAsync(string refreshToken)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            await client.PostAsJsonAsync("api/Auth/revoke-token", new { Token = refreshToken });
        }

        public async Task<int> GetCanteenIdByUserIdAsync(string userId, string token)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            // API call se pehle Token ko header mein attach karein
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            try
            {
                var response = await client.GetAsync("api/CanteenStaff/my-canteen-id");
                if (response.IsSuccessStatusCode)
                {
                    // 2. JSON response ko read karein (jaise { "canteenId": 5 })
                    var responseData = await response.Content.ReadFromJsonAsync<CanteenIdResponse>();

                    if (responseData != null && responseData.CanteenId > 0)
                    {
                      
                        return responseData.CanteenId; // Form CanteenId ke sath load hoga
                    }
                }
                // Agar CanteenId nahi mili toh user ko error dikhayein

                return 0;
            }
            catch (Exception)
            {

                return 0;
            }
        }

        public async Task<ApiResponseDto?> AddMenuItemAsync(AddMenuItems dto, CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            using var formdata = new MultipartFormDataContent();

            formdata.Add(new StringContent(dto.CanteenId.ToString()), "CanteenId");
            formdata.Add(new StringContent(dto.ItemName), "ItemName");
            formdata.Add(new StringContent(dto.Price.ToString()), "Price");
            formdata.Add(new StringContent(dto.IsAvailable.ToString()), "IsAvailable");
            if(dto.ImageUrl != null)
            {
                var imageContent = new StreamContent(dto.ImageUrl.OpenReadStream());
                imageContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(dto.ImageUrl.ContentType);
                formdata.Add(imageContent, "ImageUrl", dto.ImageUrl.FileName);
            }

            var response = await client.PostAsync("api/CanteenStaff/add-menu-item", formdata, cancellationToken);
            if(!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<ApiResponseDto>();
        }

        public async Task<CanteenProfileDto?> GetCanteenProfileDataAsync(string userId, string token, CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            if (!string.IsNullOrEmpty(token))
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            var response = await client.GetAsync($"api/CanteenStaff/canteen-profile", cancellationToken);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<CanteenProfileDto>(cancellationToken: cancellationToken);
        }


        public async Task<CanteenOwnerDashboardViewModel> GetDashboardAsync(string token,CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                if (!string.IsNullOrEmpty(token))
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }
                var response = await client.GetAsync("api/CanteenStaff/dashboard", cancellationToken);

                if (!response.IsSuccessStatusCode)
                    return new CanteenOwnerDashboardViewModel();

                var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<CanteenOwnerDashboardViewModel>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return wrapper?.Data ?? new CanteenOwnerDashboardViewModel();
            }
            catch
            {
                return new CanteenOwnerDashboardViewModel();
            }
        }

        public async Task<CanteenTransactionsViewModel> GetTransactionsAsync(string token,string? paymentStatus = null,string? search = null,
         int page = 1,
         int pageSize = 10,
         CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                if (!string.IsNullOrEmpty(token))
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var queryParams = new List<string>
        {
            $"page={Math.Max(1, page)}",
            $"pageSize={Math.Clamp(pageSize, 5, 5000)}"
        };

                if (!string.IsNullOrWhiteSpace(paymentStatus) && paymentStatus != "All")
                    queryParams.Add($"paymentStatus={Uri.EscapeDataString(paymentStatus)}");
                if (!string.IsNullOrWhiteSpace(search))
                    queryParams.Add($"search={Uri.EscapeDataString(search.Trim())}");

                var url = "api/CanteenStaff/transactions?" + string.Join("&", queryParams);

                var response = await client.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return new CanteenTransactionsViewModel();

                var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<CanteenTransactionsViewModel>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return wrapper?.Data ?? new CanteenTransactionsViewModel();
            }
            catch
            {
                return new CanteenTransactionsViewModel();
            }
        }


        public async Task<CanteenOrderHistoryViewModel> GetOrderHistoryAsync(string token,string? stage = null,string? search = null,int page = 1,int pageSize = 10,CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                if (!string.IsNullOrEmpty(token))
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var queryParams = new List<string>
        {
               $"page={Math.Max(1, page)}",
               $"pageSize={Math.Clamp(pageSize, 5, 100)}"
        };

                if (!string.IsNullOrWhiteSpace(stage) && stage != "All")
                    queryParams.Add($"stage={Uri.EscapeDataString(stage)}");
                if (!string.IsNullOrWhiteSpace(search))
                    queryParams.Add($"search={Uri.EscapeDataString(search.Trim())}");

                var url = "api/CanteenStaff/order-history?" + string.Join("&", queryParams);

                var response = await client.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return new CanteenOrderHistoryViewModel();

                var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<CanteenOrderHistoryViewModel>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return wrapper?.Data ?? new CanteenOrderHistoryViewModel();
            }
            catch
            {
                return new CanteenOrderHistoryViewModel();
            }
        }

        public async Task<CanteenMenuItemsViewModel> GetAllMenuItemsAsync(
          string token,
          string? availability = null,
          string? search = null,
          int page = 1,
          int pageSize = 10,
          CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                if (!string.IsNullOrEmpty(token))
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var queryParams = new List<string>
        {
                $"page={Math.Max(1, page)}",
                $"pageSize={Math.Clamp(pageSize, 5, 100)}"
        };

                if (!string.IsNullOrWhiteSpace(availability) && availability != "All")
                    queryParams.Add($"availability={Uri.EscapeDataString(availability)}");
                if (!string.IsNullOrWhiteSpace(search))
                    queryParams.Add($"search={Uri.EscapeDataString(search.Trim())}");

                var url = "api/CanteenStaff/menu-items?" + string.Join("&", queryParams);
                var response = await client.GetAsync(url, cancellationToken);

                if (!response.IsSuccessStatusCode)
                    return new CanteenMenuItemsViewModel();

                var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<CanteenMenuItemsViewModel>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return wrapper?.Data ?? new CanteenMenuItemsViewModel();
            }
            catch
            {
                return new CanteenMenuItemsViewModel();
            }
        }


        public async Task<(bool Success, string Message)> UpdateMenuItemAsync(
    string token,
    EditMenuItemInputModel input,
    CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                if (!string.IsNullOrEmpty(token))
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                using var form = new MultipartFormDataContent();
                form.Add(new StringContent(input.ItemName ?? string.Empty), "ItemName");
                form.Add(new StringContent(input.Price ?? string.Empty), "Price");
                form.Add(new StringContent(input.IsAvailable.ToString()), "IsAvailable");

                if (input.ImageFile != null && input.ImageFile.Length > 0)
                {
                    var streamContent = new StreamContent(input.ImageFile.OpenReadStream());
                    streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(input.ImageFile.ContentType);
                    form.Add(streamContent, "ImageFile", input.ImageFile.FileName);
                }

                var response = await client.PutAsync($"api/CanteenStaff/menu-items/{input.MenuItemId}", form, cancellationToken);
                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (response.IsSuccessStatusCode, result?.Message ?? (response.IsSuccessStatusCode ? "Updated successfully." : "Failed to update item."));
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }


        public async Task<(bool Success, string Message)> DeleteMenuItemAsync(
    string token,
    int menuItemId,
    CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                if (!string.IsNullOrEmpty(token))
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var response = await client.DeleteAsync($"api/CanteenStaff/menu-items/{menuItemId}", cancellationToken);
                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (response.IsSuccessStatusCode, result?.Message ?? (response.IsSuccessStatusCode ? "Deleted successfully." : "Failed to delete item."));
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<CanteenMonthlyReportViewModel> GetMonthlyReportAsync(string token,int? year = null,int? month = null,CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                if (!string.IsNullOrEmpty(token))
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var queryParams = new List<string>();
                if (year.HasValue) queryParams.Add($"year={year.Value}");
                if (month.HasValue) queryParams.Add($"month={month.Value}");

                var url = "api/CanteenStaff/monthly-report" +
                          (queryParams.Any() ? "?" + string.Join("&", queryParams) : "");

                var response = await client.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return new CanteenMonthlyReportViewModel();

                var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<CanteenMonthlyReportViewModel>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return wrapper?.Data ?? new CanteenMonthlyReportViewModel();
            }
            catch
            {
                return new CanteenMonthlyReportViewModel();
            }
        }


        public async Task<CanteenOwnerMyProfileViewModel> GetMyProfileAsync(string token,CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                if (!string.IsNullOrEmpty(token))
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var response = await client.GetAsync("api/CanteenStaff/my-profile", cancellationToken);

                if (!response.IsSuccessStatusCode)
                    return new CanteenOwnerMyProfileViewModel();

                var wrapper = await response.Content.ReadFromJsonAsync<ApiResponse<CanteenOwnerMyProfileViewModel>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return wrapper?.Data ?? new CanteenOwnerMyProfileViewModel();
            }
            catch
            {
                return new CanteenOwnerMyProfileViewModel();
            }
        }


        public async Task<(bool Success, string Message)> UpdateMyProfileAsync(string token,UpdateMyProfileInputModel input,CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                if (!string.IsNullOrEmpty(token))
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                using var form = new MultipartFormDataContent();
                form.Add(new StringContent(input.FullName ?? string.Empty), "FullName");
                form.Add(new StringContent(input.PhoneNumber ?? string.Empty), "PhoneNumber");
                form.Add(new StringContent(input.CanteenName ?? string.Empty), "CanteenName");
                form.Add(new StringContent(input.Location ?? string.Empty), "Location");
                form.Add(new StringContent(input.Description ?? string.Empty), "Description");
                form.Add(new StringContent(input.IsActive.ToString()), "IsActive");

                if (input.ImageFile != null && input.ImageFile.Length > 0)
                {
                    var streamContent = new StreamContent(input.ImageFile.OpenReadStream());
                    streamContent.Headers.ContentType =
                        new System.Net.Http.Headers.MediaTypeHeaderValue(input.ImageFile.ContentType);
                    form.Add(streamContent, "ImageFile", input.ImageFile.FileName);
                }

                var response = await client.PutAsync("api/CanteenStaff/my-profile", form, cancellationToken);
                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (response.IsSuccessStatusCode,
                        result?.Message ?? (response.IsSuccessStatusCode ? "Profile updated." : "Failed to update profile."));
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }


        public async Task<(bool Success, string Message)> ToggleCanteenStatusAsync(string token,bool isActive,CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                if (!string.IsNullOrEmpty(token))
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var request = new HttpRequestMessage(HttpMethod.Patch, $"api/CanteenStaff/toggle-status?isActive={isActive}");
                var response = await client.SendAsync(request, cancellationToken);

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (response.IsSuccessStatusCode,
                        result?.Message ?? (response.IsSuccessStatusCode ? "Status updated." : "Failed to update status."));
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool Success, string Message)> ChangePasswordAsync(string token,ChangePasswordInputModel input,CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient(ApiClientName);
                if (!string.IsNullOrEmpty(token))
                {
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }

                var response = await client.PostAsJsonAsync("api/CanteenStaff/change-password", input, cancellationToken);

                var result = await response.Content.ReadFromJsonAsync<ApiResponse<object>>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

                return (response.IsSuccessStatusCode,
                        result?.Message ?? (response.IsSuccessStatusCode ? "Password changed." : "Failed to change password."));
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }



    }
}
