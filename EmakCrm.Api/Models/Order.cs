using System.ComponentModel.DataAnnotations.Schema; // Library untuk label [Table] dan [Column]

namespace EmakCrm.Api.Models;

[Table("orders")]
public class Order
{
    [Column("id")]
    public long Id { get; set; }

    [Column("customer_id")]
    public long CustomerId { get; set; }

    [Column("po_batch_id")]
    public long PoBatchId { get; set; }

    [Column("total_amount")]
    public decimal TotalAmount { get; set; }

    [Column("payment_method")]
    public string PaymentMethod { get; set; } = "transfer";

    [Column("payment_status")]
    public string PaymentStatus { get; set; } = "unpaid";

    [Column("delivery_status")]
    public string DeliveryStatus { get; set; } = "pending";

    [Column("notes")]
    public string? Notes { get; set; } = string.Empty;

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}