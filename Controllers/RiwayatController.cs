// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AplikasiInventarisBarang.Controllers
{
    /// <summary>Riwayat transaksi, resi (bisa dicetak), dan foto bukti pembayaran.</summary>
    [Authorize]
    public class RiwayatController : WebController
    {
        private readonly TransaksiRepository _trx;
        private readonly BuktiService _bukti;

        public RiwayatController(TransaksiRepository trx, BuktiService bukti)
        {
            _trx = trx;
            _bukti = bukti;
        }

        public IActionResult Index()
        {
            // Admin melihat semua transaksi, user hanya miliknya sendiri
            return View(_trx.GetRiwayat(User.IsAdmin() ? null : User.UserId()));
        }

        public IActionResult Resi(long id, int cetak = 0)
        {
            Transaksi? t = _trx.Ambil(id);
            if (t == null)
            {
                return NotFound();
            }
            if (!User.IsAdmin() && t.PembeliId != User.UserId())
            {
                return Forbid();
            }
            ViewBag.Cetak = cetak == 1;
            return View(t);
        }

        public IActionResult Bukti(long id)
        {
            Transaksi? t = _trx.Ambil(id);
            if (t == null)
            {
                return NotFound();
            }
            if (!User.IsAdmin() && t.PembeliId != User.UserId())
            {
                return Forbid();
            }

            string? path = _bukti.Alamat(t.BuktiBayar);
            if (path == null)
            {
                return NotFound();
            }
            return PhysicalFile(path, BuktiService.JenisKonten(path));
        }
    }
}
