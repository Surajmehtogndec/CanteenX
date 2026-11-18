using CanteenX.Models.CanteenOwner;
using CanteenX.Service.CanteenOwner;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace CanteenX.Controllers
{
    [Authorize(Roles = "CanteenStaff")]
    public class CanteenOwnerController : Controller
    {
        private readonly ICanteenOwnerService _canteenOwnerService;
        private readonly ILogger<CanteenOwnerController> _logger;

        public CanteenOwnerController(ICanteenOwnerService canteenOwnerService,ILogger<CanteenOwnerController> logger)
        {
            _canteenOwnerService = canteenOwnerService;
            _logger = logger;
        }

      
        public async Task<IActionResult> Profile( CancellationToken cancellationToken)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";
            var token = Request.Cookies["jwt_token"] ?? "";


            var profiledata = await _canteenOwnerService.GetCanteenProfileDataAsync(userId,token,cancellationToken);
            if(profiledata == null)
            {
                TempData["ErrorMessage"] = "Could not retrieve profile data.";
                return View(new CanteenProfileDto());
            }
            return View(profiledata);
        }
       

        public IActionResult CanteenOwnerDashboard() => View();
        public IActionResult CanteenOwnerAccounts() => View();
      

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            var refreshToken = Request.Cookies["refresh_token"];
            if (!string.IsNullOrEmpty(refreshToken))
            {
                await _canteenOwnerService.RevokeTokenAsync(refreshToken);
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
            // Logged in user ki ID nikalna (agar zarurat ho)
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "";
            // 1. Cookie se JWT token nikalna
            var token = Request.Cookies["jwt_token"] ?? "";
            int canteenIdFromService = await _canteenOwnerService.GetCanteenIdByUserIdAsync(userId, token);
            // Service call karke CanteenId lana
            //int canteenId = await _canteenOwnerService.GetCanteenIdByUserIdAsync(userId);

            if (canteenIdFromService > 0)
            {
                // Agar CanteenId mil gayi, toh Model mein daal kar View ko bhej dein
                var model = new AddMenuItems
                {
                    CanteenId = canteenIdFromService
                };
                return View(model);
            }

            // Agar CanteenId nahi mili (0 aayi)
            TempData["ErrorMessage"] = "Could not find your canteen details.";
            return View(new AddMenuItems());
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMenuItem(AddMenuItems model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            // 1. POST request mein Token nikalna zaroori hai
            var token = Request.Cookies["jwt_token"] ?? "";
            var result = await _canteenOwnerService.AddMenuItemAsync(model,cancellationToken);
            if (result == null || !result.Success)
            {
                TempData["ErrorMessage"] = "Menu item could not be added. Please try again.";
                return View(model);
            }
            ModelState.Clear();
            TempData["SuccessMessage"] = "Menu item added successfully!";
            return RedirectToAction("AddMenuItem");
        }


        [HttpGet]
        public async Task<IActionResult> CanteenProfile(CancellationToken cancellationToken)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId))
                {
                    return Json(new { success = false, message = "User not logged in." });
                }
                var token = Request.Cookies["jwt_token"] ?? "";

                if (string.IsNullOrEmpty(token))
                {
                    return Json(new { success = false, message = "Authentication token missing." });
                }

                var canteenProfile = await _canteenOwnerService.GetCanteenProfileDataAsync(userId,token, cancellationToken);
                if (canteenProfile == null)
                {
                    return Json(new { success = false, message = "Profile not found from API." });
                }
                return Json(new { success = true, data = canteenProfile });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }




        }

    }
}
