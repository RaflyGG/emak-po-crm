using EmakCrm.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmakCrm.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _db;

    public HealthController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("db")]
    public async Task<IActionResult> CheckDatabase()
    {
        try
        {
            await _db.Database.OpenConnectionAsync();
            await _db.Database.CloseConnectionAsync();
            return Ok(new { status = "SUKSES", message = "Backend .NET resmi nyambung ke Supabase! 🚀" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                status = "GAGAL",
                error = ex.Message,
                inner = ex.InnerException?.Message,
                deepest = ex.InnerException?.InnerException?.Message
            });
        }
    }
}