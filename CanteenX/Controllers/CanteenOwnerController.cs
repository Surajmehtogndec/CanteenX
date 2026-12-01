using CanteenX.Models.CanteenOwner;
using CanteenX.Service.CanteenOwner;
using CanteenX.Service.Orders;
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
        private readonly IOrderService _orderService;
        private readonly ILogger<CanteenOwnerController> _logger;

        public CanteenOwnerController(ICanteenOwnerService canteenOwnerService, IOrderService orderService, ILogger<CanteenOwnerController> logger)
        {
            _canteenOwnerService = canteenOwnerService;
            _orderService = orderService;
            _logger = logger;
        }

        private string GetAccessToken() =>
            HttpContext.Items["CanteenX_NewJwt"] as string ?? Request.Cookies["jwt_token"] ?? string.Empty;

      
        public IActionResult CanteenOwnerAccounts() => View();

        //[HttpGet]
        //public async Task<IActionResult> Profile(CancellationToken cancellationToken)
        //{
        //    var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        //    var token = GetAccessToken();

        //    if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
        //        return RedirectToAction("Login", "Account");

        //    var profileData = await _canteenOwnerService.GetCanteenProfileDataAsync(userId, token, cancellationToken);
        //    if (profileData == null)
        //    {
        //        TempData["ErrorMessage"] = "Could not retrieve profile data.";
        //        return View(new CanteenProfileDto());
        //    }

        //    return View(profileData);
        //}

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



        [HttpGet]
        
        public IActionResult ScanPickup()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
      
        public async Task<IActionResult> VerifyPickup([FromBody] VerifyPickupInput input, CancellationToken cancellationToken)
        {
            if (input == null || string.IsNullOrWhiteSpace(input.PickupToken))
                return BadRequest(new { success = false, message = "Pickup QR token is required." });

            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            if (string.IsNullOrWhiteSpace(token))
                return Unauthorized(new { success = false, message = "Session expired. Please login again." });

            var result = await _orderService.VerifyPickupQrAsync(input.PickupToken, token, cancellationToken);

            if (result == null || !result.Success)
            {
                return BadRequest(new
                {
                    success = false,
                    message = result?.Message ?? "Invalid or already used QR code."
                });
            }


            return Json(new
            {
                success = true,
                message = result.Message ?? "Order marked as Picked Up!",
                data = result.Data
            });
            ModelState.Clear();
        }

        public class VerifyPickupInput
        {
            public string PickupToken { get; set; } = string.Empty;
        }


        [HttpGet]
        public async Task<IActionResult> CanteenOwnerDashboard(CancellationToken cancellationToken)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var model = await _canteenOwnerService.GetDashboardAsync(token, cancellationToken);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Transactions(string? paymentStatus,string? search,int page = 1,int pageSize = 10,CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var model = await _canteenOwnerService.GetTransactionsAsync(
                token,
                paymentStatus,
                search,
                page,
                pageSize,
                cancellationToken);

            model.SelectedStatus = string.IsNullOrWhiteSpace(paymentStatus) ? "All" : paymentStatus;
            model.Search = search;

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> OrderHistory(string? stage,string? search,int page = 1,int pageSize = 10,CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var model = await _canteenOwnerService.GetOrderHistoryAsync(
                token,
                stage,
                search,
                page,
                pageSize,
                cancellationToken);

            model.SelectedStage = string.IsNullOrWhiteSpace(stage) ? "All" : stage;
            model.Search = search;

            // JavaScript fetch() call par JSON return karein (bina page reload ke)
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(model);
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> AllMenuItems(string? availability,string? search,int page = 1,int pageSize = 10,CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var model = await _canteenOwnerService.GetAllMenuItemsAsync(
                token,
                availability,
                search,
                page,
                pageSize,
                cancellationToken);

            model.SelectedAvailability = string.IsNullOrWhiteSpace(availability) ? "All" : availability;
            model.Search = search;

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(model);
            }

            return View(model);
        }


        [HttpPost]
        public async Task<IActionResult> EditMenuItem([FromForm] EditMenuItemInputModel input,CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, message) = await _canteenOwnerService.UpdateMenuItemAsync(token, input, cancellationToken);
            return Json(new { success, message });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteMenuItem(
        int menuItemId,
        CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, message) = await _canteenOwnerService.DeleteMenuItemAsync(token, menuItemId, cancellationToken);
            return Json(new { success, message });
        }


        [HttpGet]
        public async Task<IActionResult> MonthlyReports(int? year,int? month,CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var model = await _canteenOwnerService.GetMonthlyReportAsync(
                token,
                year,
                month,
                cancellationToken);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(model);
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> MyProfile(CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var model = await _canteenOwnerService.GetMyProfileAsync(token, cancellationToken);
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateMyProfile([FromForm] UpdateMyProfileInputModel input,CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, message) = await _canteenOwnerService.UpdateMyProfileAsync(token, input, cancellationToken);
            return Json(new { success, message });
        }


        [HttpPost]
        public async Task<IActionResult> ToggleCanteenStatus(bool isActive,CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, message) = await _canteenOwnerService.ToggleCanteenStatusAsync(token, isActive, cancellationToken);
            return Json(new { success, message, isActive });
        }


        [HttpPost]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordInputModel input,CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, message) = await _canteenOwnerService.ChangePasswordAsync(token, input, cancellationToken);
            return Json(new { success, message });
        }

        [HttpGet]
        public async Task<IActionResult> Notifications(string? filter, CancellationToken ct = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                       ?? Request.Cookies["jwt_token"]
                       ?? string.Empty;

            var model = await _canteenOwnerService.GetNotificationsAsync(token, filter, ct);
            model.SelectedFilter = string.IsNullOrWhiteSpace(filter) ? "All" : filter;

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(model);

            return View(model);
        }


        [HttpGet]
        public async Task<IActionResult> UnreadNotificationCount(CancellationToken ct = default)
        {

            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                       ?? Request.Cookies["jwt_token"]
                       ?? string.Empty;
            int count = await _canteenOwnerService.GetUnreadNotificationCountAsync(token, ct);
            return Json(new { unreadCount = count });
        }

        [HttpPost]
        public async Task<IActionResult> SendMessageToAdmin(string title, string message, CancellationToken ct = default)
        {

            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                       ?? Request.Cookies["jwt_token"]
                       ?? string.Empty;
            var (success, msg) = await _canteenOwnerService.SendMessageToAdminAsync(token, title, message, ct);
            return Json(new { success, message = msg });
        }


        [HttpPost]
        public async Task<IActionResult> ReplyNotification(int id, string message, CancellationToken ct = default)
        {

            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                       ?? Request.Cookies["jwt_token"]
                       ?? string.Empty;
            var (success, msg) = await _canteenOwnerService.ReplyNotificationAsync(token, id, message, ct);
            return Json(new { success, message = msg });
        }

        [HttpPost]
        public async Task<IActionResult> MarkNotificationRead(int id, CancellationToken ct = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                       ?? Request.Cookies["jwt_token"]
                       ?? string.Empty;
            await _canteenOwnerService.MarkNotificationReadAsync(token, id, ct);
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> MarkAllNotificationsRead(CancellationToken ct = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                   ?? Request.Cookies["jwt_token"]
                   ?? string.Empty;
            await _canteenOwnerService.MarkAllNotificationsReadAsync(token, ct);
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> ClearNotification(int id, CancellationToken ct = default)
        {

            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                   ?? Request.Cookies["jwt_token"]
                   ?? string.Empty;
            await _canteenOwnerService.ClearNotificationAsync(token, id, ct);
            return Json(new { success = true });
        }

        [HttpPost]
        public async Task<IActionResult> ClearAllNotifications(CancellationToken ct = default)
        {

            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                   ?? Request.Cookies["jwt_token"]
                   ?? string.Empty; 
            await _canteenOwnerService.ClearAllNotificationsAsync(token, ct);
            return Json(new { success = true });
        }




    }
}