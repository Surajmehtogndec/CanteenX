using CanteenX.Models.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CanteenX.Handlers
{
    public class AuthInterceptor : DelegatingHandler
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<AuthInterceptor> _logger;

        private const string AccessTokenCookie = "jwt_token";
        private const string RefreshTokenCookie = "refresh_token";
        private const string NewJwtItemKey = "CanteenX_NewJwt";
        private const string NewRefreshItemKey = "CanteenX_NewRefresh";

        // Parallel calls mein token-rotation logout rokne ke liye
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _refreshLocks = new();
        private static readonly ConcurrentDictionary<string, (AuthResponseDto Tokens, DateTime CachedAt)> _recentRefreshes = new();

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public AuthInterceptor(
            IHttpContextAccessor httpContextAccessor,
            IHttpClientFactory httpClientFactory,
            ILogger<AuthInterceptor> logger)
        {
            _httpContextAccessor = httpContextAccessor;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var context = _httpContextAccessor.HttpContext;
            if (context == null)
                return await base.SendAsync(request, cancellationToken);

            // 1. Agar isi request mein token refresh ho chuka hai toh fresh token use karein, warna cookie se lein
            var jwtToken = context.Items[NewJwtItemKey] as string
                           ?? context.Request.Cookies[AccessTokenCookie];

            if (!string.IsNullOrWhiteSpace(jwtToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);
            }

            // 2. Retry ke liye request body ko send karne se PEHLE buffer karein
            byte[]? bodyBytes = null;
            List<KeyValuePair<string, IEnumerable<string>>>? contentHeaders = null;

            if (request.Content != null)
            {
                bodyBytes = await request.Content.ReadAsByteArrayAsync(cancellationToken);
                contentHeaders = request.Content.Headers.ToList();

                var bufferedContent = new ByteArrayContent(bodyBytes);
                foreach (var h in contentHeaders)
                    bufferedContent.Headers.TryAddWithoutValidation(h.Key, h.Value);

                request.Content = bufferedContent;
            }

            // 3. Original API call bhejein
            var response = await base.SendAsync(request, cancellationToken);

            // 4. Agar 401 nahi hai, toh seedha return karein
            if (response.StatusCode != HttpStatusCode.Unauthorized)
                return response;

            // 5. Refresh token check karein
            var refreshToken = context.Items[NewRefreshItemKey] as string
                               ?? context.Request.Cookies[RefreshTokenCookie];

            if (string.IsNullOrWhiteSpace(refreshToken))
                return response;

            // 6. Silently naya token fetch karein (parallel calls locked)
            var newTokens = await TryRefreshTokenAsync(jwtToken ?? string.Empty, refreshToken, cancellationToken);

            if (newTokens != null &&
                !string.IsNullOrWhiteSpace(newTokens.AccessToken) &&
                !string.IsNullOrWhiteSpace(newTokens.RefreshToken))
            {
                // 7. Cookies + HttpContext.Items dono update karein
                UpdateCookies(context, newTokens.AccessToken, newTokens.RefreshToken);

                // 8. Purana 401 response dispose karke cloned request retry karein
                response.Dispose();

                using var clonedRequest = CloneHttpRequest(request, bodyBytes, contentHeaders, newTokens.AccessToken);
                return await base.SendAsync(clonedRequest, cancellationToken);
            }

            // Refresh token bhi expire/revoked hai -> clean logout
            if (!context.Response.HasStarted)
            {
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                context.Response.Cookies.Delete(AccessTokenCookie);
                context.Response.Cookies.Delete(RefreshTokenCookie);
            }

            return response;
        }

        private async Task<AuthResponseDto?> TryRefreshTokenAsync(
            string jwtToken,
            string refreshToken,
            CancellationToken cancellationToken)
        {
            var semaphore = _refreshLocks.GetOrAdd(refreshToken, _ => new SemaphoreSlim(1, 1));
            await semaphore.WaitAsync(cancellationToken);

            try
            {
                // Agar pichle 10 sec mein kisi parallel request ne yahi refresh token use kar liya hai
                if (_recentRefreshes.TryGetValue(refreshToken, out var cached) &&
                    DateTime.UtcNow - cached.CachedAt < TimeSpan.FromSeconds(10))
                {
                    return cached.Tokens;
                }

                // Named plain client (ApiSettings:BaseUrl se auto-configured, bina interceptor ke)
                var client = _httpClientFactory.CreateClient("CanteenX.AuthApi");

                var payload = JsonSerializer.Serialize(new { AccessToken = jwtToken, RefreshToken = refreshToken });
                using var content = new StringContent(payload, Encoding.UTF8, "application/json");

                var response = await client.PostAsync("api/Auth/refresh-token", content, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Refresh token API failed with status {StatusCode}", response.StatusCode);
                    return null;
                }

                var responseString = await response.Content.ReadAsStringAsync(cancellationToken);
                var result = JsonSerializer.Deserialize<AuthResponseDto>(responseString, _jsonOptions);

                if (result != null && result.Success &&
                    !string.IsNullOrWhiteSpace(result.AccessToken) &&
                    !string.IsNullOrWhiteSpace(result.RefreshToken))
                {
                    _recentRefreshes[refreshToken] = (result, DateTime.UtcNow);
                    CleanupOldCache();
                    return result;
                }

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while refreshing JWT token.");
                return null;
            }
            finally
            {
                semaphore.Release();
                _refreshLocks.TryRemove(refreshToken, out _);
            }
        }

        private static void UpdateCookies(HttpContext context, string newJwt, string newRefreshToken)
        {
            // Same MVC request ke baaki API calls ke liye
            context.Items[NewJwtItemKey] = newJwt;
            context.Items[NewRefreshItemKey] = newRefreshToken;

            if (context.Response.HasStarted)
                return;

            var options = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax, // Google/Razorpay redirects par cookie drop nahi hogi
                IsEssential = true,
                Expires = DateTimeOffset.UtcNow.AddDays(7)
            };

            context.Response.Cookies.Append(AccessTokenCookie, newJwt, options);
            context.Response.Cookies.Append(RefreshTokenCookie, newRefreshToken, options);
        }

        private static HttpRequestMessage CloneHttpRequest(
            HttpRequestMessage original,
            byte[]? bodyBytes,
            List<KeyValuePair<string, IEnumerable<string>>>? contentHeaders,
            string newAccessToken)
        {
            var clone = new HttpRequestMessage(original.Method, original.RequestUri)
            {
                Version = original.Version
            };

            foreach (var header in original.Headers)
            {
                if (!header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
                    clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            clone.Headers.Authorization = new AuthenticationHeaderValue("Bearer", newAccessToken);

            if (bodyBytes != null)
            {
                var content = new ByteArrayContent(bodyBytes);
                if (contentHeaders != null)
                {
                    foreach (var h in contentHeaders)
                        content.Headers.TryAddWithoutValidation(h.Key, h.Value);
                }
                clone.Content = content;
            }

            return clone;
        }

        private static void CleanupOldCache()
        {
            var cutoff = DateTime.UtcNow.AddSeconds(-30);
            foreach (var key in _recentRefreshes.Keys)
            {
                if (_recentRefreshes.TryGetValue(key, out var item) && item.CachedAt < cutoff)
                    _recentRefreshes.TryRemove(key, out _);
            }
        }
    }
}