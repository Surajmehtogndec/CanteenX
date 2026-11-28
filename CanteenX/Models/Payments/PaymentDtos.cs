namespace CanteenX.Models.Payments
{
    public class CreatePaymentRequestDto
    {
        public int OrderId { get; set; }
    }

    public class PaymentVerificationDto
    {
        public int OrderId { get; set; }
        public string? RazorPayOrderId { get; set; } 
        public string? RazorpayPaymentId { get; set; } 
        public string RazorpaySignature { get; set; } = string.Empty;
    }

    public class PaymentResponseDto
    {
        public int PaymentId { get; set; }
        public int OrderId { get; set; }
        public string? RazorPayOrderId { get; set; }
        public decimal Amount { get; set; } 
        public string Currency { get; set; } = "INR";
        public string PaymentStatus { get; set; } = string.Empty;
        public string RazorpayKeyId { get; set; } = string.Empty;
    }


}
