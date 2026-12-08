// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang
using MySql.Data.MySqlClient;

namespace AplikasiInventarisBarang
{
    /// <summary>
    /// SATU-SATUNYA tempat konfigurasi koneksi MySQL.
    /// Ubah nilai di bawah sesuai MySQL lokal Anda.
    /// Alternatif aman: set environment variable INVENTARIS_DB_PASSWORD
    /// agar password tidak perlu ditulis di kode.
    /// </summary>
    public static class DatabaseConfig
    {
        public const string Server = "localhost";
        public const uint Port = 3306;
        public const string Database = "db_inventaris";
        public const string User = "root";

        // GANTI dengan password MySQL Anda (kosongkan "" jika root tanpa password, mis. XAMPP).
        public const string Password = "12345";

        private const string PasswordPlaceholder = "GANTI_PASSWORD_ANDA";

        public static string ResolvePassword()
        {
            string? fromEnv = Environment.GetEnvironmentVariable("INVENTARIS_DB_PASSWORD");
            return fromEnv ?? Password;
        }

        public static bool IsPasswordStillPlaceholder() => ResolvePassword() == PasswordPlaceholder;

        public static string GetConnectionString(bool includeDatabase = true)
        {
            var builder = new MySqlConnectionStringBuilder
            {
                Server = Server,
                Port = Port,
                UserID = User,
                Password = ResolvePassword(),
                CharacterSet = "utf8mb4",
                ConnectionTimeout = 8
            };

            if (includeDatabase)
            {
                builder.Database = Database;
            }

            return builder.ConnectionString;
        }
    }
}
