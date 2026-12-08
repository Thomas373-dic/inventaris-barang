// Name    : 
// NIM     : 
// Project : 

using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AplikasiInventarisBarang.Controllers.Api
{
    /// <summary>REST API Transaksi dan metode pembayaran.</summary>
    [ApiController]
    [Authorize]
    public class TransaksiApiController : ControllerBase
    {
        private readonly TransaksiRepository _trx;
        private readonly BuktiService _bukti;

        public TransaksiApiController(TransaksiRepository trx, BuktiService bukti)
        {
            _trx = trx;
            _bukti = bukti;
        }

        /// <summary>GET /api/pembayaran : daftar bank / e-wallet tujuan pembayaran.</summary>
        [HttpGet("api/pembayaran")]
        public IActionResult GetPembayaran() => Ok(PembayaranConfig.Semua);

        /// <summary>GET /api/transaksi : Admin melihat semua, User hanya miliknya.</summary>
        [HttpGet("api/transaksi")]
        public IActionResult GetSemua() => Ok(_trx.GetRiwayat(User.IsAdmin() ? null : User.UserId()));

        /// <summary>GET /api/transaksi/3 : detail lengkap dengan daftar barang.</summary>
        [HttpGet("api/transaksi/{id:long}")]
        public IActionResult GetSatu(long id)
        {
            Transaksi? t = _trx.Ambil(id);
            if (t == null)
            {
                return NotFound(new { pesan = "Transaksi tidak ditemukan." });
            }
            if (!User.IsAdmin() && t.PembeliId != User.UserId())
            {
                return Forbid();
            }
            return Ok(t);
        }

        /// <summary>
        /// POST /api/transaksi (form-data): metode = "Bank BCA", items = [{"barangId":1,"jumlah":2}],
        /// bukti = file foto JPG/PNG/WEBP. Hanya akun dengan role "user".
        /// </summary>
        [HttpPost("api/transaksi")]
        [Authorize(Roles = "user")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Checkout([FromForm] CheckoutForm form)
        {
            if (PembayaranConfig.Cari(form.Metode) == null)
            {
                return BadRequest(new { pesan = "metode tidak dikenal. Lihat GET /api/pembayaran (contoh: \"Bank BCA\")." });
            }

            List<ItemReq>? permintaan;
            try
            {
                permintaan = JsonSerializer.Deserialize<List<ItemReq>>(form.Items, JsonOpsi.Web);
            }
            catch (JsonException)
            {
                return BadRequest(new { pesan = "items harus JSON, contoh: [{\"barangId\":1,\"jumlah\":2}]" });
            }
            if (permintaan == null || permintaan.Count == 0)
            {
                return BadRequest(new { pesan = "items tidak boleh kosong." });
            }

            // gabungkan barang yang sama
            var keranjang = permintaan
                .GroupBy(p => p.BarangId)
                .Select(g => new ItemKeranjang { BarangId = g.Key, Jumlah = g.Sum(x => x.Jumlah) })
                .ToList();

            string? masalah = _trx.Validasi(keranjang);
            if (masalah != null)
            {
                return Conflict(new { pesan = masalah });
            }

            var (namaFile, error) = await _bukti.SimpanAsync(form.Bukti);
            if (error != null)
            {
                return BadRequest(new { pesan = error });
            }

            try
            {
                Transaksi t = _trx.Simpan(User.UserId(), User.NamaLengkap(), keranjang, form.Metode, namaFile);
                return Created("/api/transaksi/" + t.Id, t);
            }
            catch (Exception ex)
            {
                _bukti.Hapus(namaFile);
                return Conflict(new { pesan = ex.Message });
            }
        }

        /// <summary>DELETE /api/transaksi/3 : Admin membatalkan transaksi, stok barang dikembalikan.</summary>
        [HttpDelete("api/transaksi/{id:long}")]
        [Authorize(Roles = "admin")]
        public IActionResult Batalkan(long id)
        {
            var (ditemukan, bukti) = _trx.Batalkan(id);
            if (!ditemukan)
            {
                return NotFound(new { pesan = "Transaksi tidak ditemukan." });
            }
            _bukti.Hapus(bukti);
            return NoContent();
        }

        /// <summary>GET /api/transaksi/3/bukti : foto bukti pembayaran.</summary>
        [HttpGet("api/transaksi/{id:long}/bukti")]
        public IActionResult Bukti(long id)
        {
            Transaksi? t = _trx.Ambil(id);
            if (t == null)
            {
                return NotFound(new { pesan = "Transaksi tidak ditemukan." });
            }
            if (!User.IsAdmin() && t.PembeliId != User.UserId())
            {
                return Forbid();
            }

            string? path = _bukti.Alamat(t.BuktiBayar);
            if (path == null)
            {
                return NotFound(new { pesan = "Bukti pembayaran tidak ada." });
            }
            return PhysicalFile(path, BuktiService.JenisKonten(path));
        }
    }
}
