using CanteenX.Models.Admin;
using CanteenX.Models.Auth;
using CanteenX.Service.Interface;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace CanteenX.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IAdminService _adminService;
        private readonly ILogger<AdminController> _logger;

        public AdminController(IAdminService adminService, ILogger<AdminController> logger)
        {
            _adminService = adminService;
            _logger = logger;
        }

        // Fresh JWT hamesha cookie (ya current request ke refreshed token) se uthayein
        private string? GetAccessToken() =>
            HttpContext.Items["CanteenX_NewJwt"] as string ?? Request.Cookies["jwt_token"];

        public IActionResult AdminDashboard() => View();
        public IActionResult UserDirectory() => View();
        public IActionResult Transactions() => View();
        public IActionResult OrderHistorys() => View();
        public IActionResult CanteenDirectory() => View();
        public IActionResult RegisterCanteenLogin() => View();

        [HttpGet]
        public async Task<IActionResult> UserProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
                return RedirectToAction("Login", "Account");

            var profileData = await _adminService.GetProfileDataAsync(userId);

            if (profileData == null)
            {
                TempData["ErrorMessage"] = "Could not load profile data from the server.";
                profileData = new UserProfileDto();
            }

            return View(profileData);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterCanteenLogin(RegisterCanteensDto model)
        {
            if (!ModelState.IsValid) return View(model);

            var result = await _adminService.RegisterCanteenStaffAsync(model);

            if (result == null || !result.Success)
            {
                TempData["ErrorMessage"] = result?.Message ?? "An error occurred while registering the canteen.";
                return View(model);
            }

            ModelState.Clear();
            TempData["SuccessMessage"] = "Canteen staff account created successfully!";
            return View(new RegisterCanteensDto());
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            var refreshToken = Request.Cookies["refresh_token"];
            if (!string.IsNullOrEmpty(refreshToken))
            {
                await _adminService.RevokeTokenAsync(refreshToken);
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            Response.Cookies.Delete("jwt_token");
            Response.Cookies.Delete("refresh_token");
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public async Task<IActionResult> AddCanteens()
        {
            ViewBag.CanteenStaff = await _adminService.GetCanteenStaffAsync();
            return View(new AddCanteens());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCanteens(AddCanteens dto)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.CanteenStaff = await _adminService.GetCanteenStaffAsync();
                return View(dto);
            }

            var result = await _adminService.AddCanteenAsync(dto);

            if (result == null || !result.Success)
            {
                ViewBag.CanteenStaff = await _adminService.GetCanteenStaffAsync();
                ModelState.AddModelError("", result?.Message ?? "API Request Failed. Please check your data.");
                return View(dto);
            }

            ModelState.Clear();
            ViewBag.CanteenStaff = await _adminService.GetCanteenStaffAsync();
            ViewBag.SuccessMessage = "Canteen added successfully.";
            return View(new AddCanteens());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(UserProfileDto model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ProfileError"] = "Please enter valid profile details.";
                return RedirectToAction("UserProfile");
            }

            var accessToken = GetAccessToken();
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(userId))
                return RedirectToAction("Login", "Account");

            var response = await _adminService.UpdateProfileAsync(userId, model, accessToken);

            if (response.IsSuccessStatusCode)
            {
                TempData["ProfileSuccess"] = "Profile updated successfully!";
                if (User.Identity is ClaimsIdentity identity)
                {
                    var existingClaim = identity.FindFirst(identity.NameClaimType) ?? identity.FindFirst("FullName");
                    if (existingClaim != null) identity.RemoveClaim(existingClaim);
                    identity.AddClaim(new Claim(existingClaim?.Type ?? ClaimTypes.Name, model.FullName!));

                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(identity),
                        new AuthenticationProperties
                        {
                            IsPersistent = true,
                            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7),
                            AllowRefresh = true
                        });
                }
            }
            else
            {
                TempData["ProfileError"] = response.StatusCode == System.Net.HttpStatusCode.Unauthorized
                    ? "Your session may have expired."
                    : "Unable to update profile.";
            }

            return RedirectToAction("UserProfile");
        }

        [HttpGet]
        public async Task<IActionResult> GetUserDirectory(int pageNumber = 1, int pageSize = 10, string? searchTerm = null, string? status = null, string? role = null, CancellationToken cancellationToken = default)
        {
            try
            {
                var accessToken = GetAccessToken();
                if (string.IsNullOrWhiteSpace(accessToken))
                    return Unauthorized(new { success = false, message = "Access token is missing." });

                var query = new Dictionary<string, string?>
                {
                    ["PageNumber"] = Math.Max(1, pageNumber).ToString(),
                    ["PageSize"] = Math.Clamp(pageSize, 1, 50).ToString(),
                    ["SearchTerm"] = searchTerm,
                    ["Status"] = status,
                    ["Role"] = role
                };

                var queryString = string.Join("&", query.Where(x => !string.IsNullOrWhiteSpace(x.Value)).Select(x => $"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value!)}"));

                var response = await _adminService.GetUserDirectoryAsync(queryString, accessToken, cancellationToken);
                var json = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                    return StatusCode((int)response.StatusCode, new { success = false, message = "API request failed." });

                using var document = JsonDocument.Parse(json);
                return Content(document.RootElement.GetRawText(), "application/json");
            }
            catch (OperationCanceledException) { return StatusCode(499, new { success = false, message = "Request cancelled." }); }
            catch (Exception) { return StatusCode(502, new { success = false, message = "Unable to connect." }); }
        }

        [HttpGet]
        public IActionResult EditUser(string id, string fullName, string email, string role, bool isActive)
        {
            if (string.IsNullOrWhiteSpace(id)) return RedirectToAction(nameof(UserDirectory));
            LoadEditUserRoles(role);
            return View(new EditUserViewModel { Id = id, FullName = fullName, Email = email, Role = role, IsActive = isActive });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(EditUserViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                LoadEditUserRoles(model.Role);
                return View(model);
            }

            var accessToken = GetAccessToken();
            if (string.IsNullOrWhiteSpace(accessToken)) return RedirectToAction("Login", "Account");

            try
            {
                var response = await _adminService.UpdateUserAsync(model.Id!, model, accessToken, cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    TempData["SuccessMessage"] = "User details updated successfully.";
                    return RedirectToAction(nameof(UserDirectory));
                }

                ModelState.AddModelError(string.Empty, response.StatusCode == System.Net.HttpStatusCode.Forbidden
                    ? "You are not authorized."
                    : "Unable to update user details.");
            }
            catch (Exception)
            {
                ModelState.AddModelError(string.Empty, "Unable to connect to the API.");
            }

            LoadEditUserRoles(model.Role);
            return View(model);
        }

        [HttpDelete("Admin/DeleteUser/{id}")]
        public async Task<IActionResult> DeleteUser(string id, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(id)) return Json(new { success = false, message = "User ID is required." });

            var accessToken = GetAccessToken();
            if (string.IsNullOrWhiteSpace(accessToken)) return Json(new { success = false, message = "Session expired." });

            try
            {
                var response = await _adminService.DeleteUserAsync(id, accessToken, cancellationToken);

                if (response.IsSuccessStatusCode) return Json(new { success = true, message = "User deleted successfully." });
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return Json(new { success = false, message = "User not found." });

                return Json(new { success = false, message = "Failed to delete user." });
            }
            catch (Exception) { return Json(new { success = false, message = "Server error occurred." }); }
        }

        [HttpPost("Admin/ExportUserPdf")]
        public IActionResult ExportUsersPdf([FromBody] List<ExportPdfDto> users)
        {
            if (users == null || !users.Any()) return BadRequest(new { message = "No users data received." });

            try
            {
                byte[] pdfBytes = _adminService.GenerateUsersPdf(users);
                return File(pdfBytes, "application/pdf", "CanteenX_Selected_Users.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "QUESTPDF ERROR");
                return StatusCode(500, new { message = "PDF Generation Error: " + ex.Message });
            }
        }

        private void LoadEditUserRoles(string? selectedRole)
        {
            ViewBag.Roles = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
                new[] { new { Value = "Admin", Text = "Admin" }, new { Value = "Student", Text = "Student" }, new { Value = "CanteenStaff", Text = "Canteen Staff" } },
                "Value", "Text", selectedRole);
        }

        [HttpGet]
        public async Task<IActionResult> GetCanteenDirectory(int pageNumber = 1, int pageSize = 10, string? searchTerm = null, string? status = null, CancellationToken cancellationToken = default)
        {
            try
            {
                var accessToken = GetAccessToken();
                if (string.IsNullOrWhiteSpace(accessToken))
                    return Unauthorized(new { success = false, message = "Access token is missing." });

                var query = new Dictionary<string, string?>
                {
                    ["PageNumber"] = Math.Max(1, pageNumber).ToString(),
                    ["PageSize"] = Math.Clamp(pageSize, 1, 50).ToString(),
                    ["SearchTerm"] = searchTerm,
                    ["Status"] = status,
                };
                var queryString = string.Join("&", query.Where(x => !string.IsNullOrWhiteSpace(x.Value)).Select(x => $"{Uri.EscapeDataString(x.Key)}={Uri.EscapeDataString(x.Value!)}"));
                var response = await _adminService.GetCanteensDirectoryAsync(queryString, accessToken, cancellationToken);
                var json = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode)
                    return StatusCode((int)response.StatusCode, new { success = false, message = "API request failed." });

                using var document = JsonDocument.Parse(json);
                return Content(document.RootElement.GetRawText(), "application/json");
            }
            catch (OperationCanceledException) { return StatusCode(499, new { success = false, message = "Request cancelled." }); }
            catch (Exception) { return StatusCode(502, new { success = false, message = "Unable to connect." }); }
        }

        [HttpDelete("Admin/DeleteCanteen/{canteenId}")]
        public async Task<IActionResult> DeleteCanteen(int canteenId, CancellationToken cancellationToken)
        {
            if (canteenId <= 0) return Json(new { success = false, message = "Invalid canteen ID." });

            var accessToken = GetAccessToken();
            if (string.IsNullOrWhiteSpace(accessToken)) return Json(new { success = false, message = "Session expired." });

            try
            {
                var response = await _adminService.DeleteCanteenAsync(canteenId, accessToken, cancellationToken);
                if (response.IsSuccessStatusCode) return Json(new { success = true, message = "Canteen deleted successfully." });
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return Json(new { success = false, message = "Canteen not found." });
                return Json(new { success = false, message = "Failed to delete canteen." });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "Server error occurred." });
            }
        }


        [HttpGet]
        public async Task<IActionResult> Notifications(
    int? canteenId,
    string? filter = "All",
    CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var model = await _adminService.GetNotificationsAsync(
                token,
                canteenId,
                filter,
                cancellationToken);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(model);

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SendNotification(
            int canteenId,
            string title,
            string message,
            CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, msg) = await _adminService.SendNotificationAsync(
                token,
                canteenId,
                title,
                message,
                cancellationToken);

            return Json(new { success, message = msg });
        }

        [HttpPost]
        public async Task<IActionResult> ReplyNotification(
            int id,
            string message,
            CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, msg) = await _adminService.ReplyNotificationAsync(
                token,
                id,
                message,
                cancellationToken);

            return Json(new { success, message = msg });
        }

        [HttpPost]
        public async Task<IActionResult> MarkNotificationRead(
            int id,
            CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var success = await _adminService.MarkNotificationReadAsync(
                token,
                id,
                cancellationToken);

            return Json(new { success });
        }

        [HttpPost]
        public async Task<IActionResult> ClearNotification(
            int id,
            CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var success = await _adminService.ClearNotificationAsync(
                token,
                id,
                cancellationToken);

            return Json(new { success });
        }

        [HttpGet]
        public async Task<IActionResult> AdminDashboard(
    int days = 7,
    CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var model = await _adminService.GetDashboardAsync(token, days, cancellationToken);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(model);

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> ToggleCanteenStatus(
            int canteenId,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, message) = await _adminService.ToggleCanteenStatusAsync(
                token,
                canteenId,
                isActive,
                cancellationToken);

            return Json(new { success, message, isActive });
        }


        [HttpPost]
        public async Task<IActionResult> ForceOverrideOrderStage(
    int canteenOrderId,
    string newStage,
    CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, message) = await _adminService.ForceOverrideOrderStageAsync(
                token, canteenOrderId, newStage, cancellationToken);

            return Json(new { success, message });
        }

        [HttpPost]
        public async Task<IActionResult> ReconcileOrderPayment(
            int orderId,
            string paymentStatus,
            string? transactionReference,
            CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, message) = await _adminService.ReconcileOrderPaymentAsync(
                token, orderId, paymentStatus, transactionReference, cancellationToken);

            return Json(new { success, message });
        }

        [HttpPost]
        public async Task<IActionResult> ForceResetUserPassword(
            string userIdentifier,
            string newPassword,
            CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, message) = await _adminService.ForceResetUserPasswordAsync(
                token, userIdentifier, newPassword, cancellationToken);

            return Json(new { success, message });
        }

        [HttpPost]
        public async Task<IActionResult> CleanupAbandonedOrders(
            int olderThanHours = 2,
            CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, message, affectedCount) = await _adminService.CleanupAbandonedOrdersAsync(
                token, olderThanHours, cancellationToken);

            return Json(new { success, message, affectedCount });
        }

        [HttpGet]
        public async Task<IActionResult> PlatformSettings(CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var model = await _adminService.GetPlatformSettingsAsync(token, cancellationToken);
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePlatformSettings(
            [FromBody] PlatformSettingsViewModel model,
            CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var (success, message) = await _adminService.UpdatePlatformSettingsAsync(token, model, cancellationToken);
            return Json(new { success, message });
        }
        [HttpGet]
        public async Task<IActionResult> AuditLogs(
    string? role = "All",
    string? actionType = "All",
    string? search = "",
    string? fromDate = "",
    string? toDate = "",
    CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            var logs = await _adminService.GetAuditLogsAsync(
                token, role, actionType, search, fromDate, toDate, 250, cancellationToken);

            var model = new AdminAuditLogsViewModel
            {
                SelectedRole = string.IsNullOrWhiteSpace(role) ? "All" : role,
                SelectedActionType = string.IsNullOrWhiteSpace(actionType) ? "All" : actionType,
                SearchTerm = search ?? string.Empty,
                FromDate = fromDate ?? string.Empty,
                ToDate = toDate ?? string.Empty,
                Logs = logs
            };

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(model);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> DownloadAuditLogsTxt(
            string? role = "All",
            string? actionType = "All",
            string? search = "",
            string? fromDate = "",
            string? toDate = "",
            CancellationToken cancellationToken = default)
        {
            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            // Export ke liye 5000 tak filtered records fetch karein
            var logs = await _adminService.GetAuditLogsAsync(
                token, role, actionType, search, fromDate, toDate, 5000, cancellationToken);

            var nowIst = DateTime.UtcNow.AddMinutes(330);
            var sb = new StringBuilder();

            sb.AppendLine("====================================================================================");
            sb.AppendLine("                         CANTEENX - SYSTEM AUDIT LOG REPORT                         ");
            sb.AppendLine("====================================================================================");
            sb.AppendLine($"Generated At (IST) : {nowIst:dd MMM yyyy, hh:mm:ss tt}");
            sb.AppendLine($"Generated By       : {User.Identity?.Name ?? "Admin"}");
            sb.AppendLine($"Role Filter        : {(string.IsNullOrWhiteSpace(role) ? "All" : role)}");
            sb.AppendLine($"Action Filter      : {(string.IsNullOrWhiteSpace(actionType) ? "All" : actionType)}");
            sb.AppendLine($"Date Range (IST)   : {(string.IsNullOrWhiteSpace(fromDate) ? "Start" : fromDate)} to {(string.IsNullOrWhiteSpace(toDate) ? "Today" : toDate)}");
            if (!string.IsNullOrWhiteSpace(search))
                sb.AppendLine($"Search Keyword     : {search}");
            sb.AppendLine($"Total Records      : {logs.Count}");
            sb.AppendLine("====================================================================================");
            sb.AppendLine();

            if (!logs.Any())
            {
                sb.AppendLine("No audit records found matching the selected filters.");
            }
            else
            {
                foreach (var log in logs)
                {
                    var logIst = log.CreatedAt.AddMinutes(330).ToString("dd MMM yyyy, hh:mm:ss tt");
                    var target = string.IsNullOrWhiteSpace(log.TargetId)
                        ? log.EntityName
                        : $"{log.EntityName} #{log.TargetId}";

                    sb.AppendLine($"[#{log.AuditLogId}] {logIst} IST");
                    sb.AppendLine($"  User    : {log.AdminName} ({log.UserRole})");
                    sb.AppendLine($"  Action  : {log.ActionType}  |  Target: {target}");
                    sb.AppendLine($"  Details : {log.Details}");
                    sb.AppendLine("------------------------------------------------------------------------------------");
                }
            }

            var fileName = $"CanteenX_AuditLogs_{(string.IsNullOrWhiteSpace(role) ? "All" : role)}_{nowIst:yyyyMMdd_HHmmss}.txt";
            var fileBytes = Encoding.UTF8.GetBytes(sb.ToString());

            return File(fileBytes, "text/plain; charset=utf-8", fileName);
        }

    }
}