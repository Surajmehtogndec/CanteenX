namespace CanteenX.Models.Orders
{
    public class OrderTrackingResponseDto
    {
        public int TrackingId { get; set; }
        public int OrderId { get; set; }
        public int CanteenOrderId { get; set; }
        public string CanteenName { get; set; } = null!;
        public string CurrentStage { get; set; } = "Order Placed";
        public DateTime EstimatedReadyAt { get; set; }
        public DateTime PlacedAt { get; set; }
        public DateTime? PreparingAt { get; set; }
        public DateTime? ReadyAt { get; set; }
        public DateTime? PickedUpAt { get; set; }

        public string? PickupToken { get; set; }
    }
}
