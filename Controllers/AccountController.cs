// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AplikasiInventarisBarang.Controllers
{
    [AllowAnonymous]
    public class AccountController : WebController
    {
        private readonly AuthRepository _auth;

        public AccountController(AuthRepository auth)
        {
            _auth = auth;
        }

        // ---------------- Login / Logout ----------------

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            return View(new LoginVm { ReturnUrl = returnUrl });
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginVm vm)
        {
            if (!ModelState.IsValid)
            {
                return View(vm);
            }

            try
            {
                User? u = _auth.Login(vm.Username.Trim(), Keamanan.Hash(vm.Password));
                if (u == null)
                {
                    ModelState.AddModelError("", "Username atau password salah.");
                    vm.Password = "";
                    return View(vm);
                }

                await AuthHelper.MasukAsync(HttpContext, u);
                if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
                {
                    return Redirect(vm.ReturnUrl);
                }
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Tidak bisa terhubung ke database: " + ex.Message);
                return View(vm);
            }
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }

        public IActionResult Ditolak() => View();

        // ---------------- Buat akun ----------------

        [HttpGet]
        public IActionResult Daftar() => View(new DaftarVm { Pertanyaan = Keamanan.DaftarPertanyaan[0] });

        [HttpPost]
        public IActionResult Daftar(DaftarVm vm)
        {
            vm.Username = (vm.Username ?? "").Trim();
            vm.Email = (vm.Email ?? "").Trim().ToLowerInvariant();

            if (ModelState.IsValid)
            {
                try
                {
                    if (_auth.UsernameAda(vm.Username))
                    {
                        ModelState.AddModelError(nameof(vm.Username), "Username sudah dipakai. Pilih username lain.");
                    }
                    if (_auth.EmailAda(vm.Email))
                    {
                        ModelState.AddModelError(nameof(vm.Email), "Email ini sudah terdaftar.");
                    }
                    if (ModelState.IsValid)
                    {
                        _auth.Daftar(vm.Username, vm.Password, vm.NamaLengkap.Trim(), vm.Email, vm.Pertanyaan, vm.Jawaban);
                        TempData["Info"] = "Akun berhasil dibuat. Silakan login dengan username \"" + vm.Username + "\".";
                        return RedirectToAction("Login");
                    }
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Gagal menyimpan akun: " + ex.Message);
                }
            }

            vm.Password = "";
            vm.Konfirmasi = "";
            return View(vm);
        }

        // ---------------- Lupa password ----------------

        [HttpGet]
        public IActionResult LupaPassword() => View(new LupaVm());

        /// <summary>Langkah 1: cari akun dan tampilkan pertanyaan keamanannya.</summary>
        [HttpPost]
        public IActionResult LupaCari(LupaVm vm)
        {
            string username = (vm.Username ?? "").Trim();
            if (username.Length == 0)
            {
                ModelState.AddModelError("", "Isi username terlebih dahulu.");
                return View("LupaPassword", new LupaVm());
            }

            try
            {
                string? tanya = _auth.AmbilPertanyaan(username);
                if (tanya == null)
                {
                    ModelState.AddModelError("", "Username tidak ditemukan.");
                    return View("LupaPassword", new LupaVm { Username = username });
                }
                if (tanya == "")
                {
                    ModelState.AddModelError("", "Akun ini belum punya pertanyaan keamanan. Hubungi Admin untuk reset password.");
                    return View("LupaPassword", new LupaVm { Username = username });
                }
                return View("LupaPassword", new LupaVm { Username = username, Pertanyaan = tanya });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Kesalahan database: " + ex.Message);
                return View("LupaPassword", new LupaVm { Username = username });
            }
        }

        /// <summary>Langkah 2: jawab pertanyaan lalu buat password baru.</summary>
        [HttpPost]
        public IActionResult LupaUbah(LupaVm vm)
        {
            string username = (vm.Username ?? "").Trim();
            try
            {
                // pertanyaan diambil ulang dari database (tidak mempercayai isi formulir)
                string tanya = _auth.AmbilPertanyaan(username) ?? "";
                var ulang = new LupaVm { Username = username, Pertanyaan = tanya };

                if (tanya == "")
                {
                    ModelState.AddModelError("", "Akun tidak valid.");
                    return View("LupaPassword", new LupaVm());
                }
                if (string.IsNullOrWhiteSpace(vm.Jawaban))
                {
                    ModelState.AddModelError("", "Jawaban wajib diisi.");
                    return View("LupaPassword", ulang);
                }
                if ((vm.PasswordBaru ?? "").Length < 6)
                {
                    ModelState.AddModelError("", "Password baru minimal 6 karakter.");
                    return View("LupaPassword", ulang);
                }
                if (vm.PasswordBaru != vm.Konfirmasi)
                {
                    ModelState.AddModelError("", "Konfirmasi password tidak sama.");
                    return View("LupaPassword", ulang);
                }

                if (!_auth.ResetDenganJawaban(username, vm.Jawaban, vm.PasswordBaru!))
                {
                    ModelState.AddModelError("", "Jawaban keamanan salah.");
                    return View("LupaPassword", ulang);
                }

                TempData["Info"] = "Password berhasil diubah. Silakan login dengan password baru.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Kesalahan database: " + ex.Message);
                return View("LupaPassword", new LupaVm { Username = username });
            }
        }
    }
}
