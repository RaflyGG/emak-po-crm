using EmakCrm.Api.Data;
using EmakCrm.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EmakCrm.Api.DTOs;
using Microsoft.AspNetCore.Authorization;

namespace EmakCrm.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PoBatchesController : ControllerBase
{
    private readonly AppDbContext _db;

    public PoBatchesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllPoBatches()
    {
        var poBatches = await _db.PoBatches.ToListAsync();
        return Ok(poBatches);
    }

    [Authorize(Roles = "admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] PoBatch request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest(new { message = "Judul PO tidak boleh kosong!" });

        var validStatuses = new[] { "open", "closed", "completed" };
        if (!validStatuses.Contains(request.Status))
            return BadRequest(new { message = "Status harus: open, closed, atau completed." });

        if (request.DeliveryDate == default)
            return BadRequest(new { message = "Tanggal antar wajib diisi!" });
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (request.DeliveryDate < today)
            return BadRequest(new { message = "Tanggal antar tidak boleh di masa lalu!" });

        var newPoBatch = new PoBatch
        {
            Title = request.Title.Trim(),
            Status = request.Status,
            DeliveryDate = request.DeliveryDate
        };

        _db.PoBatches.Add(newPoBatch);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAllPoBatches), new { id = newPoBatch.Id }, newPoBatch);
    }

    [Authorize(Roles = "admin")]
    [HttpGet("{id:long}/summary")]
    public async Task<IActionResult> GetPoBatchSummary(long id)
    {
        // 1. Cek PO Batch ada
        var poBatch = await _db.PoBatches.FindAsync(id);
        if (poBatch == null)
            return NotFound(new { message = "PO Batch tidak ditemukan!" });
        //ambil semua order yang terkait dengan PO Batch ini
        var orders = await _db.Orders
            .Where(o => o.PoBatchId == id)
            .ToListAsync();

        // 2. Hitung total order, total item, dan total harga
        var totalOrders = orders.Count;
        var totalrevenue = orders.Sum(o => o.TotalAmount);
        var paidrevenue = orders.Where(o => o.PaymentStatus == "paid").Sum(o => o.TotalAmount);
        var unpaidrevenue = orders.Where(o => o.PaymentStatus == "unpaid").Sum(o => o.TotalAmount);

        // 3. Hitung total masak
        var orderIds = orders.Select(o => o.Id).ToList();

        var kitchenSummaries = await _db.OrderItems
            .Where(oi => orderIds.Contains(oi.OrderId))
            .Join(_db.Products, oi => oi.ProductId, p => p.Id, (oi, p) => new { p.Name, oi.Quantity })
            .GroupBy(x => x.Name)
            .Select(g => new
            {
                ProductName = g.Key,
                TotalQuantity = g.Sum(x => x.Quantity)
            })
            .ToListAsync();


        return Ok(new
        {
            PoBatch = poBatch,
            TotalOrders = totalOrders,
            TotalRevenue = totalrevenue,
            PaidRevenue = paidrevenue,
            UnpaidRevenue = unpaidrevenue,
            KitchenSummaries = kitchenSummaries
        });

    }

}