using EmakCrm.Api.Data;
using EmakCrm.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace EmakCrm.Api.Controllers;


[ApiController]
[Route("api/[controller]")]
public class CustomersController : ControllerBase
{
    private readonly AppDbContext _db;

    public CustomersController(AppDbContext db)
    {
        _db = db;
    }

    [Authorize(Roles = "admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var customers = await _db.Customers
            .OrderBy(c => c.Id)
            .ToListAsync();

        return Ok(customers);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] Customer request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Nama pelanggan tidak boleh kosong!" });
        if (string.IsNullOrWhiteSpace(request.Phone))
            return BadRequest(new { message = "Nomor telepon pelanggan tidak boleh kosong!" });
        var phoneExists = await _db.Customers.AnyAsync(c => c.Phone == request.Phone.Trim());
        if (phoneExists)
            return Conflict(new { message = "Nomor WA ini sudah terdaftar!" });

        var newCustomer = new Customer
        {
            Name = request.Name.Trim(),
            Phone = request.Phone.Trim(),
            Address = request.Address?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Customers.Add(newCustomer);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), new { id = newCustomer.Id }, newCustomer);
    }


    // POST /api/customers/find-or-create -> Cari berdasarkan No WA; kalau belum ada buat baru!
    [HttpPost("find-or-create")]
    public async Task<IActionResult> FindOrCreate([FromBody] Customer request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Phone))
            return BadRequest(new { message = "Nama dan Nomor WA wajib diisi!" });

        var phone = request.Phone.Trim();
        var existing = await _db.Customers.FirstOrDefaultAsync(c => c.Phone == phone);

        if (existing is not null)
        {
            existing.Name = request.Name.Trim();
            if (!string.IsNullOrWhiteSpace(request.Address))
                existing.Address = request.Address.Trim();

            await _db.SaveChangesAsync();
            return Ok(existing);
        }

        var newCustomer = new Customer
        {
            Name = request.Name.Trim(),
            Phone = phone,
            Address = request.Address?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Customers.Add(newCustomer);
        await _db.SaveChangesAsync();
        return StatusCode(201, newCustomer);
    }
}