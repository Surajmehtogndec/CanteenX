using CanteenX.Models.Orders;
using CanteenX.Models.Payments;
using CanteenX.Service.Orders;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CanteenX.Service.Payments
{
    public class PaymentService : IPaymentService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<PaymentService> _logger;
        private const string ApiClientName = "CanteenX.Api";
        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };


        public PaymentService(IHttpClientFactory httpClientFactory, ILogger<PaymentService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        private HttpClient CreateAuthorizedClient(string token)
        {
            var client = _httpClientFactory.CreateClient(ApiClientName);
            if (!string.IsNullOrWhiteSpace(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);
            }
            return client;
        }


        public async Task<ApiResponse<PaymentResponseDto>> CreatePaymentAsync(
            CreatePaymentRequestDto request, string token, CancellationToken cancellationToken = default)
        {
            var client = CreateAuthorizedClient(token);
            var json = JsonSerializer.Serialize(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync("api/payments/create", content, cancellationToken);
            return await ReadApiResponseAsync<PaymentResponseDto>(response, cancellationToken);
        }

        public async Task<ApiResponse<PaymentResponseDto>> VerifyPaymentAsync(
            PaymentVerificationDto request, string token, CancellationToken cancellationToken = default)
        {
            var client = CreateAuthorizedClient(token);
            var json = JsonSerializer.Serialize(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync("api/payments/verify", content, cancellationToken);
            return await ReadApiResponseAsync<PaymentResponseDto>(response, cancellationToken);
        }


        private static async Task<ApiResponse<T>> ReadApiResponseAsync<T>(
            HttpResponseMessage response, CancellationToken cancellationToken)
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
                catch { }
            }

            return new ApiResponse<T>
            {
                Success = response.IsSuccessStatusCode,
                Message = response.IsSuccessStatusCode
                    ? "Success"
                    : $"Payment request failed ({(int)response.StatusCode})."
            };
        }

    }
}
