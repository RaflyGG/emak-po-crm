// ============================================================================
// FILE 1: MODEL (Cetakan Data)
// Tugas: Menjadi "penerjemah" bentuk 1 baris data di tabel PostgreSQL Supabase
//        menjadi objek C# yang bisa diolah di kode .NET.
// ============================================================================

using System.ComponentModel.DataAnnotations.Schema; // Library untuk label [Table] dan [Column]

namespace EmakCrm.Api.Models;

// [Table("products")] memberi tahu EF Core: "Class ini pasangannya tabel 'products' di Supabase"
// (Mirip attribute [SerializeField] di Unity, ini penanda khusus untuk mesin .NET)
[Table("products")]
public class Product
{
    // [Column("id")] -> nyocokin properti C# 'Id' ke kolom 'id' di PostgreSQL.
    // Pakai 'long' karena di PostgreSQL tipenya 'bigint'.
    [Column("id")]
    public long Id { get; set; }

    // '= string.Empty' -> nilai awal teks kosong biar C# nggak kasih warning null.
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    // Pakai 'decimal' (bukan float/double) supaya hitungan uang Rupiah tidak pernah meleset komanya.
    [Column("price")]
    public decimal Price { get; set; }

    // Penanda Soft Delete: true = masih dijual, false = dimatikan (tidak dihapus permanen).
    [Column("is_active")]
    public bool IsActive { get; set; } = true;
}