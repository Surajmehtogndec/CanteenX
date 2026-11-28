using CanteenX.Models.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CanteenX.Controllers
{
    public class AccountController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<AccountController> _logger;

        // Plain client (bina AuthInterceptor ke) — taaki login/logout par refresh loop na chale
        private const string AuthApiClientName = "CanteenX.AuthApi";
        private const string GoogleScheme = "GoogleExternal";

        public AccountController(IHttpClientFactory httpClientFactory, ILogger<AccountController> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpGet]
        public IActionResult AccessDenied() => View();

        [HttpGet]
        public IActionResult Register() => View();

        [HttpGet]
        public IActionResult ForgotPassword() => View();

        // ==========================================
        // LOCAL LOGIN
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginDto model)
        {
            if (!ModelState.IsValid)
                return View(model);

            try
            {
                var client = _httpClientFactory.CreateClient(AuthApiClientName);
                var response = await client.PostAsJsonAsync("api/Auth/login", new
                {
                    model.EmailOrPhone,
                    model.Password,
                    model.RememberMe
                });

                var result = await response.Content.ReadFromJsonAsync<AuthResponseDto>();

                if (result == null || !result.Success)
                {
                    TempData["LoginError"] = result?.Message ?? "Invalid email or password.";
                    return View(model);
                }

                await CreateUserSessionAsync(result, model.RememberMe);
                SetAuthCookies(result.AccessToken, result.RefreshToken);

                TempData["LoginSuccess"] = "Welcome back! You have successfully logged in.";

                switch (result.User.Role)
                {
                    case "Admin":
                        return RedirectToAction("AdminDashboard", "Admin");

                    case "CanteenStaff":
                        return RedirectToAction("CanteenOwnerDashboard", "CanteenOwner");

                    case "Student":
                        return RedirectToAction("Index", "Home");

                    default:
                        await ClearUserSessionAsync();
                        TempData["LoginError"] = "Invalid user role configuration.";
                        return View(model);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during local login for {Email}", model.EmailOrPhone);
                TempData["LoginError"] = "Server is currently unreachable. Please try again later.";
                return View(model);
            }
        }

        // ==========================================
        // GOOGLE LOGIN
        // ==========================================
        [HttpGet]
        public IActionResult GoogleLogin()
        {
            var properties = new AuthenticationProperties { RedirectUri = Url.Action(nameof(GoogleLoginCallback)) };
            return Challenge(properties, "Google");
        }

        [HttpGet("google-callback")]
        public async Task<IActionResult> GoogleLoginCallback()
        {
            try
            {
                var googleResult = await HttpContext.AuthenticateAsync(GoogleScheme);

                if (!googleResult.Succeeded)
                {
                    TempData["LoginError"] = "Google authentication was cancelled or failed.";
                    return RedirectToAction(nameof(Login));
                }

                var idToken = googleResult.Properties?.GetTokenValue("id_token");
                if (string.IsNullOrEmpty(idToken))
                {
                    TempData["LoginError"] = "Google configuration error. ID Token missing.";
                    return RedirectToAction(nameof(Login));
                }

                var client = _httpClientFactory.CreateClient(AuthApiClientName);
                var response = await client.PostAsJsonAsync("api/Auth/google/login", new { IdToken = idToken });
                var apiResult = await response.Content.ReadFromJsonAsync<AuthResponseDto>();

                if (!response.IsSuccessStatusCode || apiResult == null || !apiResult.Success)
                {
                    TempData["LoginError"] = apiResult?.Message ?? "Google login failed on the server.";
                    await HttpContext.SignOutAsync(GoogleScheme);
                    return RedirectToAction(nameof(Login));
                }

                await CreateUserSessionAsync(apiResult, rememberMe: true);
                SetAuthCookies(apiResult.AccessToken, apiResult.RefreshToken);

                await HttpContext.SignOutAsync(GoogleScheme);

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Critical error during Google Login Callback.");
                TempData["LoginError"] = "An unexpected network error occurred. Please try again.";
                return RedirectToAction(nameof(Login));
            }
        }

        // ==========================================
        // REGISTRATION & PASSWORD MANAGEMENT
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterDto model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                var client = _httpClientFactory.CreateClient(AuthApiClientName);
                var response = await client.PostAsJsonAsync("api/Auth/register", model);
                var result = await response.Content.ReadFromJsonAsync<AuthResponseDto>();

                if (!response.IsSuccessStatusCode || result == null || !result.Success)
                {
                    TempData["LoginError"] = result?.Message ?? "Registration failed. Please try again.";
                    return View(model);
                }

                await CreateUserSessionAsync(result, rememberMe: true);
                SetAuthCookies(result.AccessToken, result.RefreshToken);

                TempData["SuccessMessage"] = "Account created successfully!";
                ModelState.Clear();
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during registration.");
                TempData["LoginError"] = "Service unavailable. Please try again later.";
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                var client = _httpClientFactory.CreateClient(AuthApiClientName);
                var response = await client.PostAsJsonAsync("api/Auth/forgot-password", new { model.Email });
                var result = await response.Content.ReadFromJsonAsync<ApiResponseDto>();

                if (!response.IsSuccessStatusCode || result == null || !result.Success)
                {
                    ViewBag.ErrorMessage = result?.Message ?? "This email is not registered with us.";
                    return View(model);
                }

                ViewBag.SuccessMessage = "Password reset email sent successfully.";
                ModelState.Clear();
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error requesting password reset.");
                ViewBag.ErrorMessage = "Server error. Please try again later.";
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(string? email, string? token)
        {
            if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(token))
            {
                try
                {
                    var client = _httpClientFactory.CreateClient(AuthApiClientName);
                    var url = $"api/Auth/validate-reset-token?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
                    var response = await client.GetAsync(url);

                    if (!response.IsSuccessStatusCode)
                    {
                        TempData["Error"] = "This password reset link has expired or is invalid.";
                        return RedirectToAction(nameof(ForgotPassword));
                    }

                    HttpContext.Session.SetString("ResetPasswordEmail", email);
                    HttpContext.Session.SetString("ResetPasswordToken", token);
                    return RedirectToAction(nameof(ResetPassword));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error validating reset token.");
                    TempData["Error"] = "Service unavailable. Please try again.";
                    return RedirectToAction(nameof(ForgotPassword));
                }
            }

            var sessionEmail = HttpContext.Session.GetString("ResetPasswordEmail");
            var sessionToken = HttpContext.Session.GetString("ResetPasswordToken");

            if (string.IsNullOrWhiteSpace(sessionEmail) || string.IsNullOrWhiteSpace(sessionToken))
            {
                TempData["Error"] = "Invalid or expired session.";
                return RedirectToAction(nameof(ForgotPassword));
            }

            return View(new ResetPasswordDto { Email = sessionEmail, Token = sessionToken });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto model)
        {
            if (!ModelState.IsValid) return View(model);

            try
            {
                var client = _httpClientFactory.CreateClient(AuthApiClientName);
                var response = await client.PostAsJsonAsync("api/Auth/reset-password", model);
                var result = await response.Content.ReadFromJsonAsync<ApiResponseDto>();

                if (!response.IsSuccessStatusCode || result == null || !result.Success)
                {
                    ViewBag.ErrorMessage = result?.Message ?? "Unable to reset password.";
                    return View(model);
                }

                HttpContext.Session.Remove("ResetPasswordEmail");
                HttpContext.Session.Remove("ResetPasswordToken");

                TempData["SuccessMessage"] = "Password reset successfully. You can now login.";
                return RedirectToAction(nameof(Login));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error resetting password.");
                ViewBag.ErrorMessage = "Server error. Please try again later.";
                return View(model);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var refreshToken = Request.Cookies["refresh_token"];
            if (!string.IsNullOrEmpty(refreshToken))
            {
                try
                {
                    var client = _httpClientFactory.CreateClient(AuthApiClientName);
                    await client.PostAsJsonAsync("api/Auth/revoke-token", new { Token = refreshToken });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "API Error: Could not revoke token during logout.");
                }
            }

            await ClearUserSessionAsync();
            return RedirectToAction("Index", "Home");
        }

        // ==========================================
        // HELPER METHODS
        // ==========================================
        private void SetAuthCookies(string accessToken, string refreshToken)
        {
            // Dono cookies 7 din rakhein (API RefreshToken ki validity ke barabar)
            // JWT andar se 15-30 min baad expire hoga, tab AuthInterceptor 401 pakad kar refresh kar dega
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                IsEssential = true,
                Expires = DateTimeOffset.UtcNow.AddDays(7)
            };

            Response.Cookies.Append("jwt_token", accessToken, cookieOptions);
            Response.Cookies.Append("refresh_token", refreshToken, cookieOptions);
        }

        private async Task CreateUserSessionAsync(AuthResponseDto result, bool rememberMe = false)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, result.User.Id),
                new Claim(ClaimTypes.Name, result.User.FullName),
                new Claim(ClaimTypes.Email, result.User.Email ?? string.Empty),
                new Claim(ClaimTypes.Role, result.User.Role)
            };

            if (!string.IsNullOrEmpty(result.User.PhoneNumber))
            {
                claims.Add(new Claim(ClaimTypes.MobilePhone, result.User.PhoneNumber));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7),
                AllowRefresh = true
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);
        }

        private async Task ClearUserSessionAsync()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            Response.Cookies.Delete("jwt_token");
            Response.Cookies.Delete("refresh_token");
        }
    }
}