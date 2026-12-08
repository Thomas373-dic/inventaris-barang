// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang

using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace AplikasiInventarisBarang
{
    // ===================== Model data =====================

    public class Barang
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kode barang wajib diisi.")]
        [StringLength(20, ErrorMessage = "Kode barang maksimal 20 karakter.")]
        public string KodeBarang { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nama barang wajib diisi.")]
        [StringLength(100, ErrorMessage = "Nama barang maksimal 100 karakter.")]
        public string NamaBarang { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kategori wajib diisi.")]
        [StringLength(50, ErrorMessage = "Kategori maksimal 50 karakter.")]
        public string Kategori { get; set; } = string.Empty;

        [Range(0, int.MaxValue, ErrorMessage = "Stok tidak boleh negatif.")]
        public int Stok { get; set; }

        [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "Harga tidak valid.")]
        public decimal Harga { get; set; }
    }

    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string NamaLengkap { get; set; } = "";
        public string? Email { get; set; }
        public string Role { get; set; } = "";
        public DateTime DibuatPada { get; set; }
    }

    public class ItemKeranjang
    {
        public int BarangId { get; set; }
        public string Kode { get; set; } = "";
        public string Nama { get; set; } = "";
        public int Jumlah { get; set; }
        public decimal Harga { get; set; }
        public decimal Subtotal => Jumlah * Harga;
    }

    public class Transaksi
    {
        public long Id { get; set; }
        public string NoTransaksi { get; set; } = "";
        public DateTime Tanggal { get; set; }
        public int PembeliId { get; set; }
        public string Pembeli { get; set; } = "";
        public decimal Total { get; set; }
        public string Metode { get; set; } = "";
        public string? BuktiBayar { get; set; }
        public List<ItemKeranjang> Items { get; set; } = new List<ItemKeranjang>();
    }

    public class PilihanBayar
    {
        public string Kelompok { get; set; } = "";   // "Bank" atau "E-Wallet"
        public string Nama { get; set; } = "";
        public string AtasNama { get; set; } = "";
        public string Nomor { get; set; } = "";
        public string Label => Kelompok + " " + Nama;
    }

    // ===================== ViewModel halaman web =====================

    public class LoginVm
    {
        [Required(ErrorMessage = "Username wajib diisi.")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Password wajib diisi.")]
        public string Password { get; set; } = "";

        public string? ReturnUrl { get; set; }
    }

    public class DaftarVm
    {
        [Required(ErrorMessage = "Nama lengkap wajib diisi.")]
        [StringLength(100)]
        public string NamaLengkap { get; set; } = "";

        [Required(ErrorMessage = "Username wajib diisi.")]
        [RegularExpression(@"^[A-Za-z0-9_.]{4,30}$", ErrorMessage = "Username 4-30 karakter: huruf, angka, titik, underscore.")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Email wajib diisi.")]
        [EmailAddress(ErrorMessage = "Format email tidak valid.")]
        [StringLength(100)]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Password wajib diisi.")]
        [MinLength(6, ErrorMessage = "Password minimal 6 karakter.")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Ulangi password wajib diisi.")]
        [Compare(nameof(Password), ErrorMessage = "Konfirmasi password tidak sama.")]
        public string Konfirmasi { get; set; } = "";

        [Required(ErrorMessage = "Pilih pertanyaan keamanan.")]
        public string Pertanyaan { get; set; } = "";

        [Required(ErrorMessage = "Jawaban wajib diisi.")]
        public string Jawaban { get; set; } = "";
    }

    public class LupaVm
    {
        public string Username { get; set; } = "";
        public string Pertanyaan { get; set; } = "";
        public string Jawaban { get; set; } = "";
        public string PasswordBaru { get; set; } = "";
        public string Konfirmasi { get; set; } = "";
    }

    public class BelanjaVm
    {
        public List<Barang> Barang { get; set; } = new List<Barang>();
        public List<ItemKeranjang> Keranjang { get; set; } = new List<ItemKeranjang>();
        public string Q { get; set; } = "";
        public decimal Total => Keranjang.Sum(i => i.Subtotal);
    }

    public class BayarVm
    {
        public List<ItemKeranjang> Items { get; set; } = new List<ItemKeranjang>();
        public decimal Total => Items.Sum(i => i.Subtotal);
        public string PilihanJson { get; set; } = "[]";
    }

    // ===================== Request API =====================

    public class LoginReq
    {
        [Required] public string Username { get; set; } = "";
        [Required] public string Password { get; set; } = "";
    }

    public class RegisterReq
    {
        [Required, StringLength(100)] public string NamaLengkap { get; set; } = "";
        [Required, RegularExpression(@"^[A-Za-z0-9_.]{4,30}$")] public string Username { get; set; } = "";
        [Required, EmailAddress, StringLength(100)] public string Email { get; set; } = "";
        [Required, MinLength(6)] public string Password { get; set; } = "";
        [Required] public string PertanyaanKeamanan { get; set; } = "";
        [Required] public string Jawaban { get; set; } = "";
    }

    public class StokReq
    {
        [Range(0, int.MaxValue)] public int Stok { get; set; }
    }

    public class UpdateUserReq
    {
        [Required, StringLength(100)] public string NamaLengkap { get; set; } = "";
        [EmailAddress, StringLength(100)] public string? Email { get; set; }
        [Required] public string Role { get; set; } = "user";
    }

    public class PasswordReq
    {
        [Required, MinLength(6)] public string PasswordBaru { get; set; } = "";
    }

    public class ItemReq
    {
        public int BarangId { get; set; }
        public int Jumlah { get; set; }
    }

    public class CheckoutForm
    {
        [Required] public string Metode { get; set; } = "";
        /// <summary>JSON, contoh: [{"barangId":1,"jumlah":2}]</summary>
        [Required] public string Items { get; set; } = "";
        public IFormFile? Bukti { get; set; }
    }

    public static class JsonOpsi
    {
        public static readonly JsonSerializerOptions Web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    }
}
