using System.ComponentModel.DataAnnotations.Schema; // Library untuk label [Table] dan [Column]

namespace EmakCrm.Api.Models;


[Table("po_batches")]

public class PoBatch
{
    [Column("id")]
    public long Id { get; set; }

    [Column("title")]
    public string Title { get; set; } = string.Empty;

    [Column("status")]
    public string Status { get; set; } = "open";

    [Column("delivery_date")]
    public DateOnly DeliveryDate { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
