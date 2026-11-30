namespace CanteenX.Models.Orders
{
    public class VerifyPickupResponseDto
    {
        public int OrderId { get; set; }
        public int CanteenOrderId { get; set; }
        public string CurrentStage { get; set; } = string.Empty;
        public DateTime PickedUpAt { get; set; }
    }
}
