using System.Text.Json;
using CanteenX.Models.Admin;
using Microsoft.Extensions.Caching.Memory;

namespace CanteenX.Middleware
{
    public class PlatformStatusMiddleware
    {
        public const string CacheKey = "CanteenX_PublicPlatformSettings";
        private readonly RequestDelegate _next;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;

        public PlatformStatusMiddleware(
            RequestDelegate next,
            IHttpClientFactory httpClientFactory,
            IMemoryCache cache)
        {
            _next = next;
            _httpClientFactory = httpClientFactory;
            _cache = cache;
        }

        private sealed class PublicSettingsWrapper
        {
            public bool Success { get; set; }
            public PublicPlatformSettingsDto? Data { get; set; }
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? string.Empty;

            if (path.StartsWith("/css", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/js", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/lib", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/img", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/images", StringComparison.OrdinalIgnoreCase) ||
                path.Equals("/favicon.ico", StringComparison.OrdinalIgnoreCase) ||
                path.Equals("/favicon.png", StringComparison.OrdinalIgnoreCase))
            {
                await _next(context);
                return;
            }

            var settings = await GetCachedSettingsAsync();
            context.Items["PlatformSettings"] = settings;

            if (settings.IsMaintenanceMode)
            {
                bool isAllowedPath =
                    path.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("/CanteenOwner", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("/Account", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("/Auth", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("/Home/Maintenance", StringComparison.OrdinalIgnoreCase);

                bool isPrivilegedRole =
                    context.User.IsInRole("Admin") ||
                    context.User.IsInRole("CanteenOwner") ||
                    context.User.IsInRole("CanteenStaff");

                if (!isAllowedPath && !isPrivilegedRole)
                {
                    if (context.Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsJsonAsync(new
                        {
                            success = false,
                            message = settings.MaintenanceMessage
                        });
                        return;
                    }

                    context.Response.Redirect("/Home/Maintenance");
                    return;
                }
            }

            await _next(context);
        }

        private async Task<PublicPlatformSettingsDto> GetCachedSettingsAsync()
        {
            if (_cache.TryGetValue(CacheKey, out PublicPlatformSettingsDto? cached) && cached != null)
                return cached;

            try
            {
                var client = _httpClientFactory.CreateClient("CanteenX.Api");
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                var res = await client.GetAsync("api/admin/settings/public", cts.Token);

                if (res.IsSuccessStatusCode)
                {
                    var wrapper = await res.Content.ReadFromJsonAsync<PublicSettingsWrapper>(
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                        cts.Token);

                    if (wrapper?.Data != null)
                    {
                        _cache.Set(CacheKey, wrapper.Data, TimeSpan.FromSeconds(15));
                        return wrapper.Data;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[PlatformStatusMiddleware] Error: {ex.Message}");
            }

            return new PublicPlatformSettingsDto();
        }
    }
}