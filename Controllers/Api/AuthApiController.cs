// Name    : 
// NIM     : 
// Project : 

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;

namespace AplikasiInventarisBarang.Controllers.Api
{
    /// <summary>
    /// REST API login. Setelah POST /api/auth/login berhasil, Postman otomatis menyimpan cookie
    /// sesi dan mengirimkannya pada permintaan berikutnya.
    /// </summary>
    [ApiController]
    [Route("api/auth")]
    public class AuthApiController : ControllerBase
    {
        private readonly AuthRepository _auth;

        public AuthApiController(AuthRepository auth)
        {
            _auth = auth;
        }

        /// <summary>POST /api/auth/login  Body JSON: {"username":"admin","password":"admin123"}</summary>
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginReq req)
        {
            User? u = _auth.Login(req.Username.Trim(), Keamanan.Hash(req.Password));
            if (u == null)
            {
                return Unauthorized(new { pesan = "Username atau password salah." });
            }
            await AuthHelper.MasukAsync(HttpContext, u);
            return Ok(new { pesan = "Login berhasil.", user = u });
        }

        /// <summary>POST /api/auth/logout</summary>
        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok(new { pesan = "Logout berhasil." });
        }

        /// <summary>GET /api/auth/me : data akun yang sedang login.</summary>
        [HttpGet("me")]
        [Authorize]
        public IActionResult Me()
        {
            User? u = _auth.GetPenggunaById(User.UserId());
            return u == null ? Unauthorized() : Ok(u);
        }

        /// <summary>POST /api/auth/register : daftar akun baru (role selalu "user").</summary>
        [HttpPost("register")]
        [AllowAnonymous]
        public IActionResult Register([FromBody] RegisterReq req)
        {
            string username = req.Username.Trim();
            string email = req.Email.Trim().ToLowerInvariant();

            if (!Keamanan.DaftarPertanyaan.Contains(req.PertanyaanKeamanan))
            {
                return BadRequest(new { pesan = "pertanyaanKeamanan harus salah satu dari: " + string.Join(" | ", Keamanan.DaftarPertanyaan) });
            }
            if (_auth.UsernameAda(username))
            {
                return Conflict(new { pesan = "Username sudah dipakai." });
            }
            if (_auth.EmailAda(email))
            {
                return Conflict(new { pesan = "Email sudah terdaftar." });
            }

            try
            {
                long id = _auth.Daftar(username, req.Password, req.NamaLengkap.Trim(), email, req.PertanyaanKeamanan, req.Jawaban);
                User? baru = _auth.GetPenggunaById((int)id);
                return Created("/api/users/" + id, baru);
            }
            catch (MySqlException ex)
            {
                return Conflict(new { pesan = "Gagal menyimpan: " + ex.Message });
            }
        }
    }
}
