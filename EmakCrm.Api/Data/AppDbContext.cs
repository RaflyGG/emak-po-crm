// ============================================================================
// FILE 2: DB CONTEXT (Jembatan & Remote Control Database)
// Tugas: Penghubung utama antara kode C# kita dan database PostgreSQL Supabase.
//        Bayangkan ini seperti 'DatabaseManager' di Unity.
// ============================================================================

using Microsoft.EntityFrameworkCore; // Mesin ORM (penerjemah C# <-> SQL otomatis)
using EmakCrm.Api.Models;            // Biar file ini kenal class 'Product'

namespace EmakCrm.Api.Data;

// ': DbContext' artinya class ini mewarisi semua kekuatan EF Core untuk ngobrol ke database
public class AppDbContext : DbContext
{
    // Constructor ini menerima setting koneksi (alamat Supabase & driver Npgsql)
    // yang sudah kita colokkan di Program.cs, lalu diteruskan ke mesin utama (: base(options)).
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // DbSet<Product> = "Remote Control" untuk tabel 'products'.
    // Anggap saja ini seperti List<Product> ajaib yang langsung tersambung ke Supabase.
    // Nanti tabel lain (Customers, PoBatches, Orders) tinggal didaftarkan di bawah sini!
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<PoBatch> PoBatches => Set<PoBatch>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    public DbSet<User> Users => Set<User>();
}