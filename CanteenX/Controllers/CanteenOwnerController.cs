using CanteenX.Models.CanteenOwner;
using CanteenX.Service.CanteenOwner;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CanteenX.Controllers
{
    [Authorize(Roles = "CanteenStaff")]
    public class CanteenOwnerController : Controller
    {
        private readonly ICanteenOwnerService _canteenOwnerService;
        private readonly ILogger<CanteenOwnerController> _logger;

        public CanteenOwnerController(ICanteenOwnerService canteenOwnerService, ILogger<CanteenOwnerController> logger)
        {
            _canteenOwnerService = canteenOwnerService;
            _logger = logger;
        }

        private string GetAccessToken() =>
            HttpContext.Items["CanteenX_NewJwt"] as string ?? Request.Cookies["jwt_token"] ?? string.Empty;

        public IActionResult CanteenOwnerDashboard() => View();
        public IActionResult CanteenOwnerAccounts() => View();

        [HttpGet]
        public async Task<IActionResult> Profile(CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var token = GetAccessToken();

            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            var profileData = await _canteenOwnerService.GetCanteenProfileDataAsync(userId, token, cancellationToken);
            if (profileData == null)
            {
                TempData["ErrorMessage"] = "Could not retrieve profile data.";
                return View(new CanteenProfileDto());
            }

            return View(profileData);
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            var refreshToken = Request.Cookies["refresh_token"];
            if (!string.IsNullOrEmpty(refreshToken))
            {
                try
                {
                    await _canteenOwnerService.RevokeTokenAsync(refreshToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Could not revoke token during CanteenOwner logout.");
                }
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            Response.Cookies.Delete("jwt_token");
            Response.Cookies.Delete("refresh_token");
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> AddMenuItem()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var token = GetAccessToken();

            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");

            int canteenIdFromService = await _canteenOwnerService.GetCanteenIdByUserIdAsync(userId, token);

            if (canteenIdFromService > 0)
            {
                return View(new AddMenuItems { CanteenId = canteenIdFromService });
            }

            TempData["ErrorMessage"] = "Could not find your canteen details.";
            return View(new AddMenuItems());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMenuItem(AddMenuItems model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _canteenOwnerService.AddMenuItemAsync(model, cancellationToken);
            if (result == null || !result.Success)
            {
                TempData["ErrorMessage"] = result?.Message ?? "Menu item could not be added. Please try again.";
                return View(model);
            }

            ModelState.Clear();
            TempData["SuccessMessage"] = "Menu item added successfully!";
            return RedirectToAction(nameof(AddMenuItem));
        }

        [HttpGet]
        public async Task<IActionResult> CanteenProfile(CancellationToken cancellationToken)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                    return Json(new { success = false, message = "User not logged in." });

                var token = GetAccessToken();
                if (string.IsNullOrEmpty(token))
                    return Json(new { success = false, message = "Authentication token missing." });

                var canteenProfile = await _canteenOwnerService.GetCanteenProfileDataAsync(userId, token, cancellationToken);
                if (canteenProfile == null)
                    return Json(new { success = false, message = "Profile not found from API." });

                return Json(new { success = true, data = canteenProfile });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading CanteenProfile JSON.");
                return Json(new { success = false, message = "Failed to load canteen profile." });
            }
        }
    }
}