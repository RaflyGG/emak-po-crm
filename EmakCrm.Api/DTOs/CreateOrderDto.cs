namespace EmakCrm.Api.DTOs;

public class CreateOrderDto
{
    public long CustomerId { get; set; }
    public long PoBatchId { get; set; }
    public string PaymentMethod { get; set; } = "transfer";
    public string? Notes { get; set; }
    public List<CreateOrderItemDto> Items { get; set; } = new();
}

public class CreateOrderItemDto
{
    public long ProductId { get; set; }
    public int Quantity { get; set; }
}