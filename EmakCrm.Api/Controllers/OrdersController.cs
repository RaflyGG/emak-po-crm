using EmakCrm.Api.Data;
using EmakCrm.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmakCrm.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using EmakCrm.Api.Services;

namespace EmakCrm.Api.Controllers;

[ApiController]
[Route("api/[controller]")]

public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly WhatsAppService _wa;

    public OrdersController(AppDbContext db, WhatsAppService wa)
    {
        _db = db;
        _wa = wa;
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto request)
    {
        // 1. Validasi dasar
        if (request.Items.Count == 0)
            return BadRequest(new { message = "Order harus memiliki setidaknya 1 item!" });
        if (request.Items.Any(i => i.Quantity <= 0))
            return BadRequest(new { message = "Kuantitas item harus lebih dari 0!" });
        var validPayments = new[] { "transfer", "cod" };
        if (!validPayments.Contains(request.PaymentMethod))
            return BadRequest(new { message = "Metode pembayaran harus 'transfer' atau 'cod'!" });
        // 2. Cek customer ada
        var customer = await _db.Customers.FindAsync(request.CustomerId);
        if (customer == null)
            return NotFound(new { message = "Pelanggan tidak ditemukan!" });

        var poBatch = await _db.PoBatches.FindAsync(request.PoBatchId);
        if (poBatch == null)
            return NotFound(new { message = "PO Batch tidak ditemukan!" });

        // 3. Cek PO ada dan statusnya "open"
        if (poBatch.Status != "open")
            return BadRequest(new { message = "PO Batch tidak dalam status 'open'!" });
        // 4. Ambil produk dari database
        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products
            .Where(p => productIds.Contains(p.Id) && p.IsActive)
            .ToDictionaryAsync(p => p.Id);

        if (products.Count != productIds.Count)
            return NotFound(new { message = "Beberapa produk tidak ditemukan atau tidak aktif!" });
        // 5. Hitung total dari harga database
        decimal total = 0;
        foreach (var item in request.Items)
        {
            var product = products[item.ProductId];
            total += product.Price * item.Quantity;
        }
        // 6. Simpan Order, lalu OrderItem dalam 1 Transaction (sukses bareng / gagal bareng)
        using var transaction = await _db.Database.BeginTransactionAsync();

        var order = new Order
        {
            CustomerId = request.CustomerId,
            PoBatchId = request.PoBatchId,
            PaymentMethod = request.PaymentMethod,
            Notes = request.Notes,
            TotalAmount = total,
            CreatedAt = DateTime.UtcNow
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync(); // <-- Supabase otomatis mengisi order.Id di sini!

        foreach (var item in request.Items)
        {
            var product = products[item.ProductId];
            var orderItem = new OrderItem
            {
                OrderId = order.Id,       // <-- Pakai ID dari order yang barusan dibuat
                ProductId = item.ProductId,
                Quantity = item.Quantity,
                UnitPrice = product.Price // <-- Snapshot harga saat transaksi!
            };
            _db.OrderItems.Add(orderItem);
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync(); // <-- Resmi sah, kedua tabel tersimpan utuh!

        return StatusCode(201, new
        {
            message = "Pesanan berhasil dibuat!",
            orderId = order.Id,
            totalAmount = order.TotalAmount
        });

    }

    [Authorize(Roles = "admin,courier")]
    [HttpPatch("{id:long}/status")]
    public async Task<IActionResult> UpdateStatus(long id, [FromBody] UpdateOrderStatusDto request)
    {
        var order = await _db.Orders.FindAsync(id);
        if (order == null)
            return NotFound(new { message = "Order tidak ditemukan!" });

        if (!string.IsNullOrEmpty(request.PaymentStatus))
        {
            var validPaymentStatuses = new[] { "paid", "unpaid" };
            if (!validPaymentStatuses.Contains(request.PaymentStatus))
                return BadRequest(new { message = "Status pembayaran harus 'paid' atau 'unpaid'!" });
            order.PaymentStatus = request.PaymentStatus;
        }

        if (!string.IsNullOrEmpty(request.DeliveryStatus))
        {
            var validDeliveryStatuses = new[] { "pending", "cooking", "on_delivery", "delivered" };
            if (!validDeliveryStatuses.Contains(request.DeliveryStatus))
                return BadRequest(new { message = "Status pengiriman harus 'pending', 'cooking', 'on_delivery', atau 'delivered'!" });
            order.DeliveryStatus = request.DeliveryStatus;
        }

        await _db.SaveChangesAsync();
        return Ok(order);
    }

    // GET /api/orders/po/{poBatchId} -> Daftar Antar Kurir + Link WA sekali klik!
    [Authorize(Roles = "admin,courier")]
    [HttpGet("po/{poBatchId:long}")]
    public async Task<IActionResult> GetDeliveryList(long poBatchId)
    {
        // LANGKAH A: Tarik data Order + gabung Customer dari Supabase
        var rawOrders = await _db.Orders
            .Where(o => o.PoBatchId == poBatchId)
            .Join(
                _db.Customers,
                o => o.CustomerId,
                c => c.Id,
                (o, c) => new
                {
                    o.Id,
                    CustomerName = c.Name,
                    c.Phone,
                    c.Address,
                    o.TotalAmount,
                    o.PaymentMethod,
                    o.PaymentStatus,
                    o.DeliveryStatus,
                    o.Notes
                }
            )
            .OrderBy(x => x.Id)
            .ToListAsync();

        // LANGKAH B: Setelah data ada di C#, rakit link WhatsApp untuk tiap pesanan
        var deliveryList = rawOrders.Select(x =>
        {
            var tagihan = x.PaymentStatus == "paid"
                ? "Sudah LUNAS"
                : $"Tagihan {x.PaymentMethod.ToUpper()} Rp{x.TotalAmount:N0}";

            var pesan = $"Halo {x.CustomerName}, pesanan PO Anda ({tagihan}) sedang diantar ya!";

            return new
            {
                x.Id,
                x.CustomerName,
                x.Phone,
                x.Address,
                x.TotalAmount,
                x.PaymentMethod,
                x.PaymentStatus,
                x.DeliveryStatus,
                x.Notes,
                WhatsappLink = _wa.GenerateWhatsAppLink(x.Phone, pesan)
            };
        });

        return Ok(deliveryList);
    }

}