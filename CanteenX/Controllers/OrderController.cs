using CanteenX.Models.Orders;
using CanteenX.Service.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CanteenX.Controllers
{
    [Authorize(Roles = "Student")]
    public class OrderController : Controller
    {
        private readonly IOrderService _orderService;

        public OrderController(IOrderService orderService)
        {
            _orderService = orderService;
        }



        // 1. Cart page se JS fetch call yahan aayegi
        [HttpPost]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequestDto request, CancellationToken cancellationToken)
        {
            var token = Request.Cookies["jwt_token"] ?? "";
            if (string.IsNullOrEmpty(token))
            {
                return Unauthorized(new { success = false, message = "Please login again to place an order." });
            }

            var result = await _orderService.CreateOrderAsync(request, token, cancellationToken);

            if (!result.Success)
            {
                return BadRequest(new { success = false, message = result.Message });
            }

            return Ok(result);
        }

        // 2. Student ke saare orders dikhane ke liye
        [HttpGet]
        public async Task<IActionResult> MyOrders(CancellationToken cancellationToken)
        {
            var token = Request.Cookies["jwt_token"] ?? "";
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Acccount");

            var result = await _orderService.GetMyOrdersAsync(token, cancellationToken);

            if (!result.Success)
                TempData["ErrorMessage"] = result.Message;

            return View(result.Data ?? new List<OrderDetailsResponseDto>());
        }

        // 3. Single Order ki full details (Canteen-wise items)
        [HttpGet]
        public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
        {
            var token = Request.Cookies["jwt_token"] ?? "";
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Account");

            var result = await _orderService.GetOrderByIdAsync(id, token, cancellationToken);

            if (!result.Success || result.Data == null)
            {
                TempData["ErrorMessage"] = result.Message ?? "Order not found.";
                return RedirectToAction(nameof(MyOrders));
            }

            return View(result.Data);
        }


        // 4. Pending Order Cancel karne ke liye
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, CancellationToken cancellationToken)
        {
            var token = Request.Cookies["jwt_token"] ?? "";
            if (string.IsNullOrEmpty(token))
                return RedirectToAction("Login", "Account");

            var result = await _orderService.CancelOrderAsync(id, token, cancellationToken);

            if (result.Success)
                TempData["SuccessMessage"] = result.Message ?? "Order cancelled successfully.";
            else
                TempData["ErrorMessage"] = result.Message ?? "Could not cancel order.";

            return RedirectToAction(nameof(MyOrders));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id,CancellationToken cancellationToken)
        {
            if (id <= 0)
            {
                TempData["ErrorMessage"] = "Invalid order ID.";
                return RedirectToAction(nameof(MyOrders));
            }

            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                ?? Request.Cookies["jwt_token"]
                ?? string.Empty;


            if (string.IsNullOrWhiteSpace(token))
                return RedirectToAction("Login", "Account");


            var result = await _orderService.DeleteOrderAsync(id, token, cancellationToken);

            if (result != null && result.Success)
            {
                TempData["SuccessMessage"] = result.Message ?? "Order deleted successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = result?.Message ?? "Could not delete the order.";
            }

            return RedirectToAction(nameof(MyOrders));
        }


        [HttpGet]
        public async Task<IActionResult> GetTracking(int id, CancellationToken cancellationToken)
        {
            if (id <= 0)
                return BadRequest(new { success = false, message = "Invalid order ID." });

            var token = HttpContext.Items["CanteenX_NewJwt"] as string
                        ?? Request.Cookies["jwt_token"]
                        ?? string.Empty;

            if (string.IsNullOrWhiteSpace(token))
                return Unauthorized(new { success = false, message = "Unauthorized." });

            var result = await _orderService.GetOrderTrackingAsync(id, token, cancellationToken);

            if (result == null || !result.Success)
                return Ok(new { success = false, data = new List<OrderTrackingResponseDto>() });

            return Json(new
            {
                success = true,
                data = result.Data ?? new List<OrderTrackingResponseDto>()
            });
        }

    }
}
