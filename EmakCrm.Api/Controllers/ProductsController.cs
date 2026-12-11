// ============================================================================
// FILE 3: CONTROLLER (Resepsionis / Pintu Masuk API)
// Tugas: Menerima permintaan HTTP (GET, POST, PUT, DELETE) dari browser/HP,
//        mengecek validasi input, menyuruh AppDbContext baca/tulis ke Supabase,
//        lalu mengirim balik jawaban JSON + Status Code (200, 201, 400, 404).
// ============================================================================

using EmakCrm.Api.Data;
using EmakCrm.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

namespace EmakCrm.Api.Controllers;

// [ApiController] -> aktifkan fitur otomatis Web API (seperti baca JSON otomatis).
// [Route("api/[controller]")] -> alamat URL otomatis diambil dari nama class ini tanpa kata 'Controller'.
// Karena namanya 'ProductsController', alamat URL-nya otomatis jadi: /api/products
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    // Variabel privat untuk menyimpan "Remote Control Database" (_db).
    private readonly AppDbContext _db;

    // DEPENDENCY INJECTION:
    // Kita TIDAK perlu nulis 'new AppDbContext()'. Karena sudah didaftarkan di Program.cs,
    // .NET otomatis menyodorkan AppDbContext ke constructor ini tiap ada request masuk!
    public ProductsController(AppDbContext db)
    {
        _db = db;
    }

    // ------------------------------------------------------------------------
    // 1. READ: GET /api/products
    // Alur: Tamu minta daftar menu -> .NET query ke Supabase -> balas JSON (200 OK)
    // ------------------------------------------------------------------------
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        // 'async / await' mirip Coroutine di Unity: tunggu jawaban internet dari Supabase tanpa bikin server macet.
        // Kode LINQ ini otomatis diterjemahkan EF Core menjadi SQL:
        // SELECT * FROM products WHERE is_active = true ORDER BY id ASC;
        var products = await _db.Products
            .Where(p => p.IsActive)
            .OrderBy(p => p.Id)
            .ToListAsync();

        // Ok(...) = balas HTTP 200 OK beserta daftar products dalam format JSON.
        return Ok(products);
    }

    // ------------------------------------------------------------------------
    // 2. CREATE: POST /api/products
    // Alur: Terima JSON -> Cek validasi -> Masukkan ke Supabase -> balas 201 Created
    // ------------------------------------------------------------------------
    [Authorize(Roles = "admin")]
    [HttpPost]
    // [FromBody] = ambil JSON yang dikirim user di Body request, lalu ubah jadi objek 'Product'
    public async Task<IActionResult> Create([FromBody] Product request)
    {
        // VALIDASI: Jangan pernah percaya input user mentah-mentah!
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Nama menu tidak boleh kosong!" }); // HTTP 400

        if (request.Price <= 0)
            return BadRequest(new { message = "Harga menu harus lebih dari 0!" }); // HTTP 400

        // Susun objek baru yang bersih (Trim() menghapus spasi tak sengaja di awal/akhir nama)
        var newProduct = new Product
        {
            Name = request.Name.Trim(),
            Price = request.Price,
            IsActive = true
        };

        // Add() baru menandai data di memori C# (belum terkirim ke Supabase)
        _db.Products.Add(newProduct);

        // SaveChangesAsync() = TOMBOL KIRIM! Baru di baris ini perintah INSERT benar-benar dikirim ke Supabase.
        await _db.SaveChangesAsync();

        // Balas HTTP 201 Created beserta data baru yang sudah punya 'Id' dari Supabase.
        return CreatedAtAction(nameof(GetAll), new { id = newProduct.Id }, newProduct);
    }

    // ------------------------------------------------------------------------
    // 3. UPDATE: PUT /api/products/{id}  (contoh: PUT /api/products/1)
    // Alur: Cari data by ID -> Jika tidak ada balas 404 -> Validasi -> Timpa nilai -> Save -> 200 OK
    // ------------------------------------------------------------------------
    [Authorize(Roles = "admin")]
    [HttpPut("{id:long}")] // '{id:long}' menangkap angka ID dari URL dan memasukkannya ke parameter 'long id'
    public async Task<IActionResult> Update(long id, [FromBody] Product request)
    {
        // FindAsync(id) = cara tercepat mencari 1 baris berdasarkan Primary Key (id)
        var product = await _db.Products.FindAsync(id);

        // Kalau ID tidak ketemu di database, langsung stop dan balas HTTP 404 Not Found
        if (product is null)
            return NotFound(new { message = $"Menu dengan ID {id} tidak ditemukan." });

        // Validasi input baru
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Nama menu tidak boleh kosong!" });

        if (request.Price <= 0)
            return BadRequest(new { message = "Harga menu harus lebih dari 0!" });

        // Ubah nilai properti objek yang sedang dipantau oleh EF Core
        product.Name = request.Name.Trim();
        product.Price = request.Price;

        // EF Core otomatis tahu ada properti yang berubah, lalu mengirim perintah UPDATE ke Supabase!
        await _db.SaveChangesAsync();

        return Ok(product); // HTTP 200 OK + data terbaru
    }

    // ------------------------------------------------------------------------
    // 4. DELETE (SOFT DELETE): DELETE /api/products/{id}
    // Alur: Cari data by ID -> Ubah IsActive = false (bukan hapus permanen!) -> Save -> 200 OK
    // ------------------------------------------------------------------------
    [Authorize(Roles = "admin")]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Deactivate(long id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null)
            return NotFound(new { message = $"Menu dengan ID {id} tidak ditemukan." });

        // SOFT DELETE: Jangan pakai _db.Products.Remove(product) agar riwayat order lama tidak rusak!
        product.IsActive = false;

        // Simpan perubahan (UPDATE products SET is_active = false WHERE id = ...)
        await _db.SaveChangesAsync();

        return Ok(new { message = $"Menu '{product.Name}' berhasil dinonaktifkan." });
    }
}