namespace CanteenX.Models.Orders
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public int? Count { get; set; }
        public T? Data { get; set; }
    }

    // Checkout Request (Cart se API ko bhejne ke liye)
    public class CheckoutRequestDto
    {
        public List<CheckoutItemDto> Items { get; set; } = new();
    }
    public class CheckoutItemDto
    {
        public int MenuItemId { get; set; }
        public int Quantity { get; set; }
    }


    // CreateOrder & MyOrders Response
    public class OrderResponseDto
    {
        public int OrderId { get; set; }
        public string TotalAmount { get; set; } = "0.00";
        public string OrderStatus { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string? Message { get; set; }
    }

    // GetOrderById Response
    public class OrderDetailsResponseDto
    {
        public int OrderId { get; set; }
        public string CanteenName { get; set; } = null!;
        public string TotalAmount { get; set; } = "0.00";
        public string OrderStatus { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? EstimatedReadyAt { get; set; }
        public List<CanteenOrderResponseDto> CanteenOrders { get; set; } = new();
    }

    public class CanteenOrderResponseDto
    {
        public int CanteenOrderId { get; set; }
        public int CanteenId { get; set; }
        public string CanteenName { get; set; } = string.Empty;
        public string SubTotal { get; set; } = "0.00";
        public string OrderStatus { get; set; } = string.Empty;
        public DateTime? EstimatedReadyAt { get; set; }
        public List<OrderItemResponseDto> Items { get; set; } = new();
    }


    public class OrderItemResponseDto
    {
        public int OrderItemId { get; set; }
        public int MenuItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public string UnitPrice { get; set; } = "0.00";
        public int Quantity { get; set; }
        public string SubTotal { get; set; } = "0.00";
    }





}
