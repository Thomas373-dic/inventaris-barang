// Name    : 
// NIM     : 
// Project : 

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;

namespace AplikasiInventarisBarang.Controllers.Api
{
    /// <summary>
    /// REST API Pengguna (khusus Admin). Password tidak pernah ditampilkan karena disimpan sebagai hash.
    /// </summary>
    [ApiController]
    [Route("api/users")]
    [Authorize(Roles = "admin")]
    public class UsersApiController : ControllerBase
    {
        private readonly AuthRepository _auth;

        public UsersApiController(AuthRepository auth)
        {
            _auth = auth;
        }

        /// <summary>GET /api/users</summary>
        [HttpGet]
        public IActionResult GetSemua() => Ok(_auth.GetPengguna());

        /// <summary>GET /api/users/2</summary>
        [HttpGet("{id:int}")]
        public IActionResult GetSatu(int id)
        {
            User? u = _auth.GetPenggunaById(id);
            return u == null ? NotFound(new { pesan = "Pengguna tidak ditemukan." }) : Ok(u);
        }

        /// <summary>PUT /api/users/2  Body JSON: {"namaLengkap":"Budi","email":"budi@mail.com","role":"user"}</summary>
        [HttpPut("{id:int}")]
        public IActionResult Ubah(int id, [FromBody] UpdateUserReq req)
        {
            User? u = _auth.GetPenggunaById(id);
            if (u == null)
            {
                return NotFound(new { pesan = "Pengguna tidak ditemukan." });
            }

            string role = req.Role.Trim().ToLowerInvariant();
            if (role != "admin" && role != "user")
            {
                return BadRequest(new { pesan = "role harus \"admin\" atau \"user\"." });
            }
            if (u.Role == "admin" && role != "admin" && _auth.JumlahAdmin() <= 1)
            {
                return Conflict(new { pesan = "Tidak bisa menurunkan satu-satunya Admin." });
            }
            if (!string.IsNullOrWhiteSpace(req.Email) && _auth.EmailAda(req.Email.Trim().ToLowerInvariant(), id))
            {
                return Conflict(new { pesan = "Email sudah dipakai akun lain." });
            }

            _auth.UpdatePengguna(id, req.NamaLengkap.Trim(), req.Email, role);
            return Ok(_auth.GetPenggunaById(id));
        }

        /// <summary>PUT /api/users/2/password  Body JSON: {"passwordBaru":"rahasia123"}</summary>
        [HttpPut("{id:int}/password")]
        public IActionResult ResetPassword(int id, [FromBody] PasswordReq req)
        {
            if (_auth.ResetPasswordAdmin(id, req.PasswordBaru) == 0)
            {
                return NotFound(new { pesan = "Pengguna tidak ditemukan." });
            }
            return Ok(new { pesan = "Password berhasil direset." });
        }

        /// <summary>DELETE /api/users/2</summary>
        [HttpDelete("{id:int}")]
        public IActionResult Hapus(int id)
        {
            if (id == User.UserId())
            {
                return Conflict(new { pesan = "Anda tidak bisa menghapus akun Anda sendiri." });
            }

            User? u = _auth.GetPenggunaById(id);
            if (u == null)
            {
                return NotFound(new { pesan = "Pengguna tidak ditemukan." });
            }
            if (u.Role == "admin" && _auth.JumlahAdmin() <= 1)
            {
                return Conflict(new { pesan = "Tidak bisa menghapus satu-satunya Admin." });
            }

            try
            {
                _auth.HapusPengguna(id);
                return NoContent();
            }
            catch (MySqlException ex) when (ex.Number == 1451)
            {
                return Conflict(new { pesan = "Pengguna punya riwayat transaksi sehingga tidak bisa dihapus." });
            }
        }
    }
}
