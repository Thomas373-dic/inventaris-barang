// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang

using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AplikasiInventarisBarang.Controllers
{
    /// <summary>Menu "Lihat dan Beli Barang" untuk User: katalog, keranjang, pembayaran, unggah bukti.</summary>
    [Authorize(Roles = "user")]
    public class BelanjaController : WebController
    {
        private const string KunciKeranjang = "keranjang";
        private const string KunciSalin = "salin_nomor";

        private readonly BarangRepository _barang;
        private readonly TransaksiRepository _trx;
        private readonly BuktiService _bukti;

        public BelanjaController(BarangRepository barang, TransaksiRepository trx, BuktiService bukti)
        {
            _barang = barang;
            _trx = trx;
            _bukti = bukti;
        }

        // ---------------- keranjang di session ----------------

        private List<ItemKeranjang> AmbilKeranjang()
        {
            string? json = HttpContext.Session.GetString(KunciKeranjang);
            if (string.IsNullOrEmpty(json))
            {
                return new List<ItemKeranjang>();
            }
            return JsonSerializer.Deserialize<List<ItemKeranjang>>(json) ?? new List<ItemKeranjang>();
        }

        private void SimpanKeranjang(List<ItemKeranjang> k)
            => HttpContext.Session.SetString(KunciKeranjang, JsonSerializer.Serialize(k));

        // ---------------- katalog + keranjang ----------------

        public IActionResult Index(string? q)
        {
            var vm = new BelanjaVm
            {
                Q = q ?? "",
                Barang = _barang.GetAll(q ?? ""),
                Keranjang = AmbilKeranjang()
            };
            return View(vm);
        }

        [HttpPost]
        public IActionResult Tambah(int id, int jumlah)
        {
            Barang? b = _barang.GetById(id);
            if (b == null)
            {
                TempData["Error"] = "Barang tidak ditemukan.";
                return RedirectToAction("Index");
            }
            if (jumlah < 1)
            {
                TempData["Error"] = "Jumlah minimal 1.";
                return RedirectToAction("Index");
            }

            var keranjang = AmbilKeranjang();
            ItemKeranjang? ada = keranjang.FirstOrDefault(i => i.BarangId == id);
            int sudah = ada?.Jumlah ?? 0;
            if (sudah + jumlah > b.Stok)
            {
                TempData["Error"] = "Stok \"" + b.NamaBarang + "\" tidak cukup. Stok tersedia: " + b.Stok + ", sudah di keranjang: " + sudah + ".";
                return RedirectToAction("Index");
            }

            if (ada != null)
            {
                ada.Jumlah += jumlah;
            }
            else
            {
                keranjang.Add(new ItemKeranjang
                {
                    BarangId = b.Id, Kode = b.KodeBarang, Nama = b.NamaBarang, Jumlah = jumlah, Harga = b.Harga
                });
            }
            SimpanKeranjang(keranjang);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult HapusItem(int id)
        {
            var keranjang = AmbilKeranjang();
            keranjang.RemoveAll(i => i.BarangId == id);
            SimpanKeranjang(keranjang);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Kosongkan()
        {
            HttpContext.Session.Remove(KunciKeranjang);
            return RedirectToAction("Index");
        }

        // ---------------- pembayaran ----------------

        [HttpGet]
        public IActionResult Bayar()
        {
            var keranjang = AmbilKeranjang();
            string? masalah = _trx.Validasi(keranjang);
            if (masalah != null)
            {
                TempData["Error"] = masalah;
                return RedirectToAction("Index");
            }

            SimpanKeranjang(keranjang);                 // harga terbaru dari database
            HttpContext.Session.Remove(KunciSalin);     // setiap kali buka halaman bayar, wajib salin nomor lagi

            var vm = new BayarVm
            {
                Items = keranjang,
                PilihanJson = JsonSerializer.Serialize(PembayaranConfig.Semua, JsonOpsi.Web)
            };
            return View(vm);
        }

        /// <summary>Dipanggil (fetch) saat user menekan Salin Nomor. Server mencatatnya di session.</summary>
        [HttpPost]
        public IActionResult SalinNomor(string metode)
        {
            if (PembayaranConfig.Cari(metode) == null)
            {
                return BadRequest(new { pesan = "Metode pembayaran tidak dikenal." });
            }
            HttpContext.Session.SetString(KunciSalin, metode);
            return Ok(new { ok = true });
        }

        [HttpPost]
        public async Task<IActionResult> Selesai(string metode, IFormFile? bukti)
        {
            if (PembayaranConfig.Cari(metode ?? "") == null)
            {
                TempData["Error"] = "Pilih metode pembayaran terlebih dahulu.";
                return RedirectToAction("Bayar");
            }
            if (HttpContext.Session.GetString(KunciSalin) != metode)
            {
                TempData["Error"] = "Klik \"Salin Nomor\" terlebih dahulu sebelum mengirim bukti pembayaran.";
                return RedirectToAction("Bayar");
            }

            var keranjang = AmbilKeranjang();
            string? masalah = _trx.Validasi(keranjang);
            if (masalah != null)
            {
                TempData["Error"] = masalah;
                return RedirectToAction("Index");
            }

            var (namaFile, error) = await _bukti.SimpanAsync(bukti);
            if (error != null)
            {
                TempData["Error"] = error;
                return RedirectToAction("Bayar");
            }

            try
            {
                Transaksi t = _trx.Simpan(User.UserId(), User.NamaLengkap(), keranjang, metode!, namaFile);
                HttpContext.Session.Remove(KunciKeranjang);
                HttpContext.Session.Remove(KunciSalin);
                TempData["Info"] = "Bukti pembayaran terkirim. Pembelian berhasil dan stok barang sudah berkurang.";
                return RedirectToAction("Resi", "Riwayat", new { id = t.Id, cetak = 1 });
            }
            catch (Exception ex)
            {
                _bukti.Hapus(namaFile);
                TempData["Error"] = "Pembelian gagal: " + ex.Message;
                return RedirectToAction("Index");
            }
        }
    }
}
