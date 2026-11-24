using CanteenX.Models.Orders;
using CanteenX.Models.Payments;

namespace CanteenX.Service.Payments
{
    public interface IPaymentService
    {
        Task<ApiResponse<PaymentResponseDto>> CreatePaymentAsync(
            CreatePaymentRequestDto request, string token, CancellationToken cancellationToken = default);

        Task<ApiResponse<PaymentResponseDto>> VerifyPaymentAsync(
            PaymentVerificationDto request, string token, CancellationToken cancellationToken = default);
    }
}
