// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang

using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace AplikasiInventarisBarang
{
    /// <summary>Hash password / jawaban keamanan (SHA-256) dan daftar pertanyaan keamanan.</summary>
    public static class Keamanan
    {
        public static readonly string[] DaftarPertanyaan =
        {
            "Nama hewan kesayangan?",
            "Nama SD Anda?",
            "Kota kelahiran Anda?",
            "Makanan favorit Anda?",
            "Warna favorit Anda?"
        };

        public static string Hash(string teks)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(teks))).ToLowerInvariant();

        /// <summary>Jawaban tidak membedakan huruf besar/kecil dan spasi di ujung.</summary>
        public static string HashJawaban(string jawaban) => Hash(jawaban.Trim().ToLowerInvariant());
    }

    public static class Fmt
    {
        private static readonly CultureInfo Id = new CultureInfo("id-ID");
        public static string Rp(decimal v) => "Rp " + v.ToString("N0", Id);
        public static string Tgl(DateTime d) => d.ToString("dd/MM/yyyy HH:mm");
    }

    public static class UserExtensions
    {
        public static int UserId(this ClaimsPrincipal u)
            => int.TryParse(u.FindFirst(ClaimTypes.NameIdentifier)?.Value, out int id) ? id : 0;

        public static string NamaLengkap(this ClaimsPrincipal u)
            => u.FindFirst("nama")?.Value ?? u.Identity?.Name ?? "";

        public static string Peran(this ClaimsPrincipal u)
            => u.FindFirst(ClaimTypes.Role)?.Value ?? "";

        public static bool IsAdmin(this ClaimsPrincipal u) => u.IsInRole("admin");
    }

    public static class AuthHelper
    {
        public static Task MasukAsync(HttpContext ctx, User u)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, u.Id.ToString()),
                new Claim(ClaimTypes.Name, u.Username),
                new Claim("nama", u.NamaLengkap),
                new Claim(ClaimTypes.Role, u.Role)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
        }
    }

    /// <summary>Status koneksi database saat aplikasi dinyalakan (ditampilkan di halaman login).</summary>
    public static class StatusApp
    {
        public static string? ErrorDb;
    }

    /// <summary>
    /// Tujuan pembayaran. GANTI dengan rekening / nomor e-wallet milik Anda.
    /// (Nilai di bawah hanya contoh, bukan nomor asli.)
    /// </summary>
    public static class PembayaranConfig
    {
        public static readonly List<PilihanBayar> Semua = new List<PilihanBayar>
        {
            new PilihanBayar { Kelompok = "Bank",     Nama = "BCA",     AtasNama = "Thomas/Suardin", Nomor = "1234567890" },
            new PilihanBayar { Kelompok = "Bank",     Nama = "BRI",     AtasNama = "Thomas/Suardin", Nomor = "098765432101" },
            new PilihanBayar { Kelompok = "Bank",     Nama = "Mandiri", AtasNama = "Thomas/Suardin", Nomor = "1230004567890" },
            new PilihanBayar { Kelompok = "E-Wallet", Nama = "DANA",    AtasNama = "Thomas/Suardin", Nomor = "081234567890" },
            new PilihanBayar { Kelompok = "E-Wallet", Nama = "OVO",     AtasNama = "Thomas/Suardin", Nomor = "081234567890" },
            new PilihanBayar { Kelompok = "E-Wallet", Nama = "GoPay",   AtasNama = "Thomas/Suardin", Nomor = "081234567890" }
        };

        public static PilihanBayar? Cari(string label) => Semua.FirstOrDefault(p => p.Label == label);
    }
}
