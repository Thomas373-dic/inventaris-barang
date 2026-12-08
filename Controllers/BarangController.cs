// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;

namespace AplikasiInventarisBarang.Controllers
{
    /// <summary>Data Barang (khusus Admin): lihat, cari, tambah, ubah, hapus.</summary>
    [Authorize(Roles = "admin")]
    public class BarangController : WebController
    {
        private readonly BarangRepository _repo;

        public BarangController(BarangRepository repo)
        {
            _repo = repo;
        }

        public IActionResult Index(string? q)
        {
            ViewBag.Q = q ?? "";
            return View(_repo.GetAll(q ?? ""));
        }

        [HttpGet]
        public IActionResult Tambah()
        {
            SiapkanForm("Tambah Barang");
            return View("Form", new Barang());
        }

        [HttpPost]
        public IActionResult Tambah(Barang b)
        {
            Rapikan(b);
            if (ModelState.IsValid && _repo.KodeExists(b.KodeBarang))
            {
                ModelState.AddModelError(nameof(b.KodeBarang), "Kode barang sudah dipakai.");
            }
            if (!ModelState.IsValid)
            {
                SiapkanForm("Tambah Barang");
                return View("Form", b);
            }

            try
            {
                _repo.Insert(b);
                TempData["Info"] = "Barang \"" + b.NamaBarang + "\" berhasil ditambahkan.";
                return RedirectToAction("Index");
            }
            catch (MySqlException ex)
            {
                ModelState.AddModelError("", "Gagal menyimpan: " + ex.Message);
                SiapkanForm("Tambah Barang");
                return View("Form", b);
            }
        }

        [HttpGet]
        public IActionResult Ubah(int id)
        {
            Barang? b = _repo.GetById(id);
            if (b == null)
            {
                return NotFound();
            }
            SiapkanForm("Ubah Barang");
            return View("Form", b);
        }

        [HttpPost]
        public IActionResult Ubah(int id, Barang b)
        {
            b.Id = id;
            Rapikan(b);
            if (ModelState.IsValid && _repo.KodeExists(b.KodeBarang, id))
            {
                ModelState.AddModelError(nameof(b.KodeBarang), "Kode barang sudah dipakai barang lain.");
            }
            if (!ModelState.IsValid)
            {
                SiapkanForm("Ubah Barang");
                return View("Form", b);
            }

            try
            {
                if (_repo.Update(b) == 0)
                {
                    return NotFound();
                }
                TempData["Info"] = "Barang \"" + b.NamaBarang + "\" berhasil diubah.";
                return RedirectToAction("Index");
            }
            catch (MySqlException ex)
            {
                ModelState.AddModelError("", "Gagal menyimpan: " + ex.Message);
                SiapkanForm("Ubah Barang");
                return View("Form", b);
            }
        }

        [HttpPost]
        public IActionResult Hapus(int id)
        {
            try
            {
                if (_repo.Delete(id) > 0)
                {
                    TempData["Info"] = "Barang dihapus.";
                }
                else
                {
                    TempData["Error"] = "Barang tidak ditemukan.";
                }
            }
            catch (MySqlException ex)
            {
                TempData["Error"] = "Gagal menghapus: " + ex.Message;
            }
            return RedirectToAction("Index");
        }

        private void SiapkanForm(string judul)
        {
            ViewBag.Judul = judul;
            ViewBag.Kategori = _repo.GetKategori();
        }

        private static void Rapikan(Barang b)
        {
            b.KodeBarang = (b.KodeBarang ?? "").Trim().ToUpperInvariant();
            b.NamaBarang = (b.NamaBarang ?? "").Trim();
            b.Kategori = (b.Kategori ?? "").Trim();
        }
    }
}
