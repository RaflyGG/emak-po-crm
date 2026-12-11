using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EmakCrm.Api.Data;
using EmakCrm.Api.DTOs;
using EmakCrm.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authorization;

namespace EmakCrm.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    // 1. POST /api/auth/register -> Daftar akun admin/kurir (password otomatis di-hash BCrypt!)
    [Authorize(Roles = "admin")]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] AuthRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Username dan password wajib diisi!" });

        if (request.Password.Length < 6)
            return BadRequest(new { message = "Password minimal 6 karakter!" });

        var validRoles = new[] { "admin", "courier" };
        if (!validRoles.Contains(request.Role))
            return BadRequest(new { message = "Role harus 'admin' atau 'courier'!" });

        var username = request.Username.Trim().ToLower();
        var exists = await _db.Users.AnyAsync(u => u.Username == username);
        if (exists)
            return Conflict(new { message = "Username sudah dipakai!" });

        var user = new User
        {
            Username = username,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Role = request.Role
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return StatusCode(201, new { message = "Akun berhasil dibuat!", user.Id, user.Username, user.Role });
    }

    // 2. POST /api/auth/login -> Cek password -> Cetak Gelang JWT (berlaku 24 jam)
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] AuthRequestDto request)
    {
        var username = request.Username.Trim().ToLower();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username);

        // Sengaja pakai pesan sama biar hacker nggak bisa nebak username mana yang ada!
        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { message = "Username atau password salah!" });

        // Isi Payload Gelang JWT (Claims)
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddHours(24),
            signingCredentials: creds
        );

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        return Ok(new { token = tokenString, user.Username, user.Role });
    }
}