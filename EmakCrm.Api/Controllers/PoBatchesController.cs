using EmakCrm.Api.Data;
using EmakCrm.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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



}