using CanteenX.Models.Orders;
using CanteenX.Service.Home;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CanteenX.Service.Orders
{
    public class OrderService : IOrderService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<OrderService> _logger;
        private const string ApiClientName = "CanteenX.Api";

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public OrderService(IHttpClientFactory httpClientFactory, ILogger<OrderService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }


        private HttpClient CreateAuthorizedClient(string token)
        {
            // Apne MVC Program.cs mein registered HttpClient ka exact naam use karein
            var client = _httpClientFactory.CreateClient(ApiClientName);
            if (!string.IsNullOrWhiteSpace(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }
            return client;
        }

        // 1. POST: api/orders
        public async Task<ApiResponse<OrderResponseDto>> CreateOrderAsync(CheckoutRequestDto request, string token, CancellationToken cancellationToken = default)
        {
            var client = CreateAuthorizedClient(token);
            var json = JsonSerializer.Serialize(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync("api/orders", content, cancellationToken);
            return await ReadApiResponseAsync<OrderResponseDto>(response, cancellationToken);
        }


        // 2. GET: api/orders/{orderId}
        public async Task<ApiResponse<OrderDetailsResponseDto>> GetOrderByIdAsync(int orderId, string token, CancellationToken cancellationToken = default)
        {
            var client = CreateAuthorizedClient(token);
            var response = await client.GetAsync($"api/orders/{orderId}", cancellationToken);
            return await ReadApiResponseAsync<OrderDetailsResponseDto>(response, cancellationToken);
        }



        // 3. GET: api/orders/my-orders
        public async Task<ApiResponse<List<OrderDetailsResponseDto>>> GetMyOrdersAsync(string token, CancellationToken cancellationToken = default)
        {
            var client = CreateAuthorizedClient(token);
            var response = await client.GetAsync("api/orders/my-orders", cancellationToken);
            return await ReadApiResponseAsync<List<OrderDetailsResponseDto>>(response, cancellationToken);
        }

        // 4. PATCH: api/orders/{orderId}/cancel
        public async Task<ApiResponse<object>> CancelOrderAsync(int orderId, string token, CancellationToken cancellationToken = default)
        {
            var client = CreateAuthorizedClient(token);
            var response = await client.PatchAsync($"api/orders/{orderId}/cancel", null, cancellationToken);
            return await ReadApiResponseAsync<object>(response, cancellationToken);
        }

        // soft delete order
        public async Task<ApiResponse<object>> DeleteOrderAsync(int orderId,string token,CancellationToken cancellationToken = default)
        {
            try
            {
                var client = CreateAuthorizedClient(token);
                var response = await client.DeleteAsync($"api/orders/{orderId}", cancellationToken);
                return await ReadApiResponseAsync<object>(response, cancellationToken);


            }
            catch (Exception ex)
            {
                return new ApiResponse<object>
                {
                    Success = false,
                    Message = "Unable to connect to the server while deleting the order."
                };
            }
        }


        public async Task<ApiResponse<List<OrderTrackingResponseDto>>> GetOrderTrackingAsync(int orderId,string token, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = CreateAuthorizedClient(token);
                var response = await client.GetAsync($"api/orders/{orderId}/tracking", cancellationToken);
                return await ReadApiResponseAsync<List<OrderTrackingResponseDto>>(response, cancellationToken);
            }
            catch
            {
                return new ApiResponse<List<OrderTrackingResponseDto>>
                {
                    Success = false,
                    Message = "Unable to fetch live tracking status."
                };
            }
        }


        public async Task<ApiResponse<VerifyPickupResponseDto>> VerifyPickupQrAsync(string pickupToken,string token, CancellationToken cancellationToken = default)
        {
            try
            {
                var client = CreateAuthorizedClient(token);
                var response = await client.PostAsJsonAsync(
                    "api/orders/verify-pickup",
                    new { pickupToken },
                    cancellationToken);

                return await ReadApiResponseAsync<VerifyPickupResponseDto>(response, cancellationToken);
            }
            catch
            {
                return new ApiResponse<VerifyPickupResponseDto>
                {
                    Success = false,
                    Message = "Unable to connect to server for pickup verification."
                };
            }
        }


        private static async Task<ApiResponse<T>> ReadApiResponseAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(body))
            {
                try
                {
                    var parsed = JsonSerializer.Deserialize<ApiResponse<T>>(body, _jsonOptions);
                    if (parsed != null)
                        return parsed;
                }
                catch { /* Fallback below if response is not JSON */ }
            }

            return new ApiResponse<T>
            {
                Success = response.IsSuccessStatusCode,
                Message = response.IsSuccessStatusCode
                    ? "Success"
                    : $"Request failed ({(int)response.StatusCode})."
            };
        }










    }
}
