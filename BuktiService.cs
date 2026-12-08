// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang
namespace AplikasiInventarisBarang
{
    /// <summary>
    /// Menyimpan foto bukti pembayaran di folder App_Data/bukti (di luar wwwroot, jadi tidak bisa
    /// dibuka sembarang orang; hanya lewat halaman yang dicek hak aksesnya).
    /// </summary>
    public class BuktiService
    {
        public const long MaksBytes = 5 * 1024 * 1024;
        private readonly string _folder;

        public BuktiService(IWebHostEnvironment env)
        {
            _folder = Path.Combine(env.ContentRootPath, "App_Data", "bukti");
            Directory.CreateDirectory(_folder);
        }

        public async Task<(string? Nama, string? Error)> SimpanAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0)
            {
                return (null, "Foto bukti pembayaran wajib diunggah.");
            }
            if (file.Length > MaksBytes)
            {
                return (null, "Ukuran foto maksimal 5 MB.");
            }

            // Cek isi file (bukan sekadar nama file): hanya JPG, PNG, atau WEBP
            var kepala = new byte[12];
            using (var s = file.OpenReadStream())
            {
                int terbaca = await s.ReadAsync(kepala.AsMemory(0, 12));
                if (terbaca < 12)
                {
                    return (null, "File tidak valid.");
                }
            }
            string? ekstensi = DeteksiEkstensi(kepala);
            if (ekstensi == null)
            {
                return (null, "Format foto harus JPG, PNG, atau WEBP.");
            }

            string nama = Guid.NewGuid().ToString("N") + ekstensi;
            using (var fs = File.Create(Path.Combine(_folder, nama)))
            {
                await file.CopyToAsync(fs);
            }
            return (nama, null);
        }

        private static string? DeteksiEkstensi(byte[] h)
        {
            if (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF)
            {
                return ".jpg";
            }
            if (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 &&
                h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A)
            {
                return ".png";
            }
            if (h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F' &&
                h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P')
            {
                return ".webp";
            }
            return null;
        }

        /// <summary>Path file bukti (atau null jika tidak ada).</summary>
        public string? Alamat(string? nama)
        {
            if (string.IsNullOrEmpty(nama))
            {
                return null;
            }
            string path = Path.Combine(_folder, Path.GetFileName(nama));
            return File.Exists(path) ? path : null;
        }

        public static string JenisKonten(string path)
            => Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            };

        public void Hapus(string? nama)
        {
            string? path = Alamat(nama);
            if (path != null)
            {
                File.Delete(path);
            }
        }
    }
}
