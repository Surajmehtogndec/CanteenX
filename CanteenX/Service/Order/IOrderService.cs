using CanteenX.Models.Orders;

namespace CanteenX.Service.Orders
{
    public interface IOrderService
    {
        Task<ApiResponse<OrderResponseDto>> CreateOrderAsync(CheckoutRequestDto request, string token, CancellationToken cancellationToken = default);
        Task<ApiResponse<OrderDetailsResponseDto>> GetOrderByIdAsync(int orderId, string token, CancellationToken cancellationToken = default);
        Task<ApiResponse<List<OrderDetailsResponseDto>>> GetMyOrdersAsync(string token, CancellationToken cancellationToken = default);
        Task<ApiResponse<object>> CancelOrderAsync(int orderId, string token, CancellationToken cancellationToken = default);
        Task<ApiResponse<object>> DeleteOrderAsync(int orderId, string token, CancellationToken cancellationToken = default);
        Task<ApiResponse<List<OrderTrackingResponseDto>>> GetOrderTrackingAsync(int orderId,string token,CancellationToken cancellationToken = default);
        Task<ApiResponse<VerifyPickupResponseDto>> VerifyPickupQrAsync(string pickupToken,string token,CancellationToken cancellationToken = default);
    }
}
