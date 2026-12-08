// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AplikasiInventarisBarang.Controllers
{
    /// <summary>Data Pengguna (khusus Admin): lihat akun dan reset password.</summary>
    [Authorize(Roles = "admin")]
    public class PenggunaController : WebController
    {
        private readonly AuthRepository _auth;

        public PenggunaController(AuthRepository auth)
        {
            _auth = auth;
        }

        public IActionResult Index() => View(_auth.GetPengguna());

        [HttpPost]
        public IActionResult Reset(int id, string passwordBaru)
        {
            if (string.IsNullOrEmpty(passwordBaru) || passwordBaru.Length < 6)
            {
                TempData["Error"] = "Password baru minimal 6 karakter.";
                return RedirectToAction("Index");
            }

            User? u = _auth.GetPenggunaById(id);
            if (u == null)
            {
                TempData["Error"] = "Akun tidak ditemukan.";
                return RedirectToAction("Index");
            }

            _auth.ResetPasswordAdmin(id, passwordBaru);
            TempData["Info"] = "Password akun \"" + u.Username + "\" sudah direset. Berikan password baru ke pemilik akun.";
            return RedirectToAction("Index");
        }
    }
}
