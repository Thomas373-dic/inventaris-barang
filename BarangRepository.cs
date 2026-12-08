// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang

using MySql.Data.MySqlClient;

namespace AplikasiInventarisBarang
{
    /// <summary>
    /// Semua akses database tabel barang ada di sini.
    /// Seluruh query memakai parameter (@nama) agar aman dari SQL Injection.
    /// </summary>
    public class BarangRepository
    {
        private static MySqlConnection CreateConnection(bool includeDatabase = true)
            => new MySqlConnection(DatabaseConfig.GetConnectionString(includeDatabase));

        /// <summary>Membuat database dan tabel barang HANYA jika belum ada (tidak pernah menghapus data).</summary>
        public void EnsureDatabaseAndTable()
        {
            try
            {
                using var conn = CreateConnection(includeDatabase: false);
                conn.Open();
                using var cmd = new MySqlCommand(
                    $"CREATE DATABASE IF NOT EXISTS `{DatabaseConfig.Database}` " +
                    "CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;", conn);
                cmd.ExecuteNonQuery();
            }
            catch (MySqlException ex) when (ex.Number == 1044 || ex.Number == 1227)
            {
                // Tidak punya hak membuat database: lanjutkan, mungkin sudah dibuat manual.
            }

            const string createTable = @"
                CREATE TABLE IF NOT EXISTS barang (
                    id          INT           NOT NULL AUTO_INCREMENT,
                    kode_barang VARCHAR(20)   NOT NULL,
                    nama_barang VARCHAR(100)  NOT NULL,
                    kategori    VARCHAR(50)   NOT NULL,
                    stok        INT           NOT NULL DEFAULT 0,
                    harga       DECIMAL(15,2) NOT NULL DEFAULT 0.00,
                    PRIMARY KEY (id),
                    UNIQUE KEY uq_barang_kode (kode_barang)
                ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;";

            using var conn2 = CreateConnection();
            conn2.Open();
            using var cmd2 = new MySqlCommand(createTable, conn2);
            cmd2.ExecuteNonQuery();
        }

        private static Barang Map(MySqlDataReader r) => new Barang
        {
            Id = r.GetInt32(0),
            KodeBarang = r.GetString(1),
            NamaBarang = r.GetString(2),
            Kategori = r.GetString(3),
            Stok = r.GetInt32(4),
            Harga = r.GetDecimal(5)
        };

        /// <summary>Ambil semua barang (opsional difilter kata kunci).</summary>
        public List<Barang> GetAll(string keyword = "")
        {
            keyword ??= "";
            const string sql = @"
                SELECT id, kode_barang, nama_barang, kategori, stok, harga
                FROM barang
                WHERE (@kw = '' OR kode_barang LIKE @like OR nama_barang LIKE @like OR kategori LIKE @like)
                ORDER BY id DESC;";

            string escaped = keyword
                .Replace("\\", "\\\\")
                .Replace("%", "\\%")
                .Replace("_", "\\_");

            var list = new List<Barang>();
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@kw", keyword);
            cmd.Parameters.AddWithValue("@like", "%" + escaped + "%");
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(Map(r));
            }
            return list;
        }

        public Barang? GetById(int id)
        {
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand(
                "SELECT id, kode_barang, nama_barang, kategori, stok, harga FROM barang WHERE id = @id;", conn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? Map(r) : null;
        }

        public List<string> GetKategori()
        {
            var list = new List<string>();
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand(
                "SELECT DISTINCT kategori FROM barang WHERE kategori <> '' ORDER BY kategori;", conn);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                list.Add(reader.GetString(0));
            }
            return list;
        }

        /// <summary>Cek apakah kode barang sudah dipakai (abaikan id tertentu saat edit).</summary>
        public bool KodeExists(string kode, int? excludeId = null)
        {
            const string sql = @"
                SELECT COUNT(*) FROM barang
                WHERE kode_barang = @kode AND (@excludeId IS NULL OR id <> @excludeId);";

            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@kode", kode);
            cmd.Parameters.AddWithValue("@excludeId", excludeId.HasValue ? excludeId.Value : DBNull.Value);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        public long Insert(Barang b)
        {
            const string sql = @"
                INSERT INTO barang (kode_barang, nama_barang, kategori, stok, harga)
                VALUES (@kode, @nama, @kategori, @stok, @harga);";

            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            AddParams(cmd, b);
            cmd.ExecuteNonQuery();
            return cmd.LastInsertedId;
        }

        public int Update(Barang b)
        {
            const string sql = @"
                UPDATE barang
                SET kode_barang = @kode, nama_barang = @nama, kategori = @kategori,
                    stok = @stok, harga = @harga
                WHERE id = @id;";

            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            AddParams(cmd, b);
            cmd.Parameters.AddWithValue("@id", b.Id);
            return cmd.ExecuteNonQuery();
        }

        public int UpdateStok(int id, int stok)
        {
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand("UPDATE barang SET stok = @stok WHERE id = @id;", conn);
            cmd.Parameters.AddWithValue("@stok", stok);
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery();
        }

        public int Delete(int id)
        {
            using var conn = CreateConnection();
            conn.Open();
            using var cmd = new MySqlCommand("DELETE FROM barang WHERE id = @id;", conn);
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery();
        }

        private static void AddParams(MySqlCommand cmd, Barang b)
        {
            cmd.Parameters.AddWithValue("@kode", b.KodeBarang);
            cmd.Parameters.AddWithValue("@nama", b.NamaBarang);
            cmd.Parameters.AddWithValue("@kategori", b.Kategori);
            cmd.Parameters.AddWithValue("@stok", b.Stok);
            cmd.Parameters.AddWithValue("@harga", b.Harga);
        }
    }
}
