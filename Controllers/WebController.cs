// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang

using Microsoft.AspNetCore.Mvc;

namespace AplikasiInventarisBarang.Controllers
{
    /// <summary>Dasar semua controller halaman web: setiap POST wajib membawa token anti-CSRF.</summary>
    [AutoValidateAntiforgeryToken]
    public abstract class WebController : Controller
    {
    }
}
