// Name    : 
// NIM     : 
// Project : 

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;

namespace AplikasiInventarisBarang.Controllers.Api
{
    /// <summary>
    /// REST API Barang.
    /// GET (semua / satu), POST, PUT, PATCH (stok), DELETE.
    /// GET boleh untuk semua yang sudah login; POST/PUT/PATCH/DELETE hanya Admin.
    /// </summary>
    [ApiController]
    [Route("api/barang")]
    [Authorize]
    public class BarangApiController : ControllerBase
    {
        private readonly BarangRepository _repo;

        public BarangApiController(BarangRepository repo)
        {
            _repo = repo;
        }

        /// <summary>GET /api/barang?q=kata_kunci</summary>
        [HttpGet]
        public IActionResult GetSemua([FromQuery] string? q) => Ok(_repo.GetAll(q ?? ""));

        /// <summary>GET /api/barang/5</summary>
        [HttpGet("{id:int}", Name = "GetBarang")]
        public IActionResult GetSatu(int id)
        {
            Barang? b = _repo.GetById(id);
            return b == null ? NotFound(new { pesan = "Barang tidak ditemukan." }) : Ok(b);
        }

        /// <summary>POST /api/barang  Body JSON: {"kodeBarang":"BRG010","namaBarang":"Keyboard","kategori":"Elektronik","stok":10,"harga":150000}</summary>
        [HttpPost]
        [Authorize(Roles = "admin")]
        public IActionResult Tambah([FromBody] Barang b)
        {
            b.KodeBarang = b.KodeBarang.Trim().ToUpperInvariant();
            if (_repo.KodeExists(b.KodeBarang))
            {
                return Conflict(new { pesan = "Kode barang sudah dipakai." });
            }
            b.Id = (int)_repo.Insert(b);
            return CreatedAtRoute("GetBarang", new { id = b.Id }, b);
        }

        /// <summary>PUT /api/barang/5  Mengganti seluruh data barang.</summary>
        [HttpPut("{id:int}")]
        [Authorize(Roles = "admin")]
        public IActionResult Ubah(int id, [FromBody] Barang b)
        {
            if (_repo.GetById(id) == null)
            {
                return NotFound(new { pesan = "Barang tidak ditemukan." });
            }
            b.Id = id;
            b.KodeBarang = b.KodeBarang.Trim().ToUpperInvariant();
            if (_repo.KodeExists(b.KodeBarang, id))
            {
                return Conflict(new { pesan = "Kode barang sudah dipakai barang lain." });
            }
            _repo.Update(b);
            return Ok(b);
        }

        /// <summary>PATCH /api/barang/5/stok  Body JSON: {"stok":50}  Mengubah stok saja.</summary>
        [HttpPatch("{id:int}/stok")]
        [Authorize(Roles = "admin")]
        public IActionResult UbahStok(int id, [FromBody] StokReq req)
        {
            if (_repo.GetById(id) == null)
            {
                return NotFound(new { pesan = "Barang tidak ditemukan." });
            }
            _repo.UpdateStok(id, req.Stok);
            return Ok(_repo.GetById(id));
        }

        /// <summary>DELETE /api/barang/5</summary>
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "admin")]
        public IActionResult Hapus(int id)
        {
            try
            {
                return _repo.Delete(id) > 0
                    ? NoContent()
                    : NotFound(new { pesan = "Barang tidak ditemukan." });
            }
            catch (MySqlException ex)
            {
                return Conflict(new { pesan = "Barang tidak bisa dihapus: " + ex.Message });
            }
        }
    }
}
