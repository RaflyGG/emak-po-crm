using System.ComponentModel.DataAnnotations.Schema; // Library untuk label [Table] dan [Column]

namespace EmakCrm.Api.Models;

[Table("order_items")]

public class OrderItem
{
    [Column("id")]
    public long Id { get; set; }

    [Column("order_id")]
    public long OrderId { get; set; }

    [Column("product_id")]
    public long ProductId { get; set; }

    [Column("quantity")]
    public int Quantity { get; set; }

    [Column("unit_price")]
    public decimal UnitPrice { get; set; }
}