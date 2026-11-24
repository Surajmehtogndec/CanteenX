using CanteenX.Models.Payments;
using CanteenX.Service.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CanteenX.Controllers
{
    [Authorize(Roles = "Student")]
    public class PaymentController : Controller
    {
        private readonly IPaymentService _paymentService;
        public PaymentController(IPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] CreatePaymentRequestDto request,
            CancellationToken cancellationToken)
        {
            var token = Request.Cookies["jwt_token"] ?? "";
            if (string.IsNullOrEmpty(token))
                return Unauthorized(new { success = false, message = "Session expired. Please login again." });

            var result = await _paymentService.CreatePaymentAsync(request, token, cancellationToken);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Verify(
            [FromBody] PaymentVerificationDto request,
            CancellationToken cancellationToken)
        {
            var token = Request.Cookies["jwt_token"] ?? "";
            if (string.IsNullOrEmpty(token))
                return Unauthorized(new { success = false, message = "Session expired. Please login again." });

            var result = await _paymentService.VerifyPaymentAsync(request, token, cancellationToken);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.Message });

            return Ok(result);
        }

    }
}
