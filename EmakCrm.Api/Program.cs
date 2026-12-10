// ============================================================================
// FILE 0: PROGRAM.CS (Panel Saklar Utama)
// Tugas: File pertama yang dijalankan saat 'dotnet run'.
//        Babak 1 (builder): Daftarkan alat-alat yang dipakai aplikasi.
//        Babak 2 (app): Atur urutan pintu yang dilewati request, lalu nyalakan server!
// ============================================================================

using EmakCrm.Api.Data;
using Microsoft.EntityFrameworkCore;

// BABAK 1: Siapkan "kontraktor" (otomatis baca appsettings.json & User Secrets)
var builder = WebApplication.CreateBuilder(args);

// Daftarkan fitur Controller agar semua file di folder Controllers/ bisa diakses lewat URL
builder.Services.AddControllers();

// Colokkan kabel database: daftarkan AppDbContext pakai driver Npgsql (PostgreSQL)
// Alamat koneksinya diambil secara aman dari User Secrets ("DefaultConnection")
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Daftarkan pembuat dokumentasi API otomatis (OpenAPI)
builder.Services.AddOpenApi();

// GARIS BATAS: Kontraktor selesai kerja -> gedung server ('app') resmi jadi!
var app = builder.Build();

// BABAK 2: Atur urutan jalur lalu lintas setiap request yang masuk (dari atas ke bawah)
if (app.Environment.IsDevelopment())
{
    // Nyalakan dokumentasi API hanya saat ngoding di laptop lokal
    app.MapOpenApi();
}

// Arahkan akses http biasa ke https yang aman
app.UseHttpsRedirection();

// Pintu pengecekan izin akses / login (akan dipakai di Pos 4)
app.UseAuthorization();

// Arahkan URL tamu (misal /api/products) ke Controller yang cocok di folder Controllers/
app.MapControllers();

// BUKA TOKO! Server nyala terus mendengarkan request sampai dimatikan (Ctrl + C)
app.Run();
