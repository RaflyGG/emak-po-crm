// ============================================================================
// FILE 0: PROGRAM.CS (Panel Saklar Utama)
// Tugas: File pertama yang dijalankan saat 'dotnet run'.
//        Babak 1 (builder): Daftarkan alat-alat yang dipakai aplikasi.
//        Babak 2 (app): Atur urutan pintu yang dilewati request, lalu nyalakan server!
// ============================================================================

using EmakCrm.Api.Data;
using Microsoft.EntityFrameworkCore;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using EmakCrm.Api.Services;

// BABAK 1: Siapkan "kontraktor" (otomatis baca appsettings.json & User Secrets)
var builder = WebApplication.CreateBuilder(args);
// Daftarkan fitur Controller agar semua file di folder Controllers/ bisa diakses lewat URL
builder.Services.AddControllers();

//CORS: Biar browser/HP bisa minta data ke server ini tanpa error CORS (Cross-Origin Resource Sharing)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// Colokkan kabel database: daftarkan AppDbContext pakai driver Npgsql (PostgreSQL)
// Alamat koneksinya diambil secara aman dari User Secrets ("DefaultConnection")
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
// Daftarkan pembuat dokumentasi API otomatis (OpenAPI)
builder.Services.AddOpenApi();
builder.Services.AddScoped<WhatsAppService>();


//jwt
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key belum diset di User Secrets!");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

// GARIS BATAS: Kontraktor selesai kerja -> gedung server ('app') resmi jadi!
var app = builder.Build();

// BABAK 2: Atur urutan jalur lalu lintas setiap request yang masuk (dari atas ke bawah)
if (app.Environment.IsDevelopment())
{
    // Nyalakan dokumentasi API hanya saat ngoding di laptop lokal
    app.MapOpenApi();
    app.UseAuthentication(); // Wajib di atas! (1. Cek siapa lu dulu)
    app.UseAuthorization();  // (2. Baru cek boleh masuk ruangan nggak)
    app.UseCors("AllowFrontend");
}

// Arahkan akses http biasa ke https yang aman
app.UseHttpsRedirection();

// Pintu pengecekan izin akses / login (akan dipakai di Pos 4)
app.UseAuthorization();

// Arahkan URL tamu (misal /api/products) ke Controller yang cocok di folder Controllers/
app.MapControllers();

// BUKA TOKO! Server nyala terus mendengarkan request sampai dimatikan (Ctrl + C)
app.Run();
