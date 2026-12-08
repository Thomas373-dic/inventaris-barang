// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang

using MySql.Data.MySqlClient;

namespace AplikasiInventarisBarang
{
    /// <summary>Tabel users, transaksi, detail_transaksi + login, daftar, lupa password, kelola pengguna.</summary>
    public class AuthRepository
    {
        private static MySqlConnection Conn() => new MySqlConnection(DatabaseConfig.GetConnectionString());

        private static void Jalankan(MySqlConnection conn, string sql)
        {
            using var cmd = new MySqlCommand(sql, conn);
            cmd.ExecuteNonQuery();
        }

        private static bool KolomAda(MySqlConnection conn, string tabel, string kolom)
        {
            using var cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM information_schema.COLUMNS WHERE TABLE_SCHEMA = @db " +
                "AND TABLE_NAME = @t AND COLUMN_NAME = @k;", conn);
            cmd.Parameters.AddWithValue("@db", DatabaseConfig.Database);
            cmd.Parameters.AddWithValue("@t", tabel);
            cmd.Parameters.AddWithValue("@k", kolom);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        /// <summary>Membuat tabel / kolom baru HANYA jika belum ada (tidak ada DROP/DELETE).</summary>
        public void EnsureTables()
        {
            string[] sqls =
            {
                @"CREATE TABLE IF NOT EXISTS users (
                    id                  INT          NOT NULL AUTO_INCREMENT,
                    username            VARCHAR(30)  NOT NULL,
                    password_hash       VARCHAR(64)  NOT NULL,
                    nama_lengkap        VARCHAR(100) NOT NULL,
                    role                ENUM('admin','user') NOT NULL DEFAULT 'user',
                    email               VARCHAR(100) NULL,
                    pertanyaan_keamanan VARCHAR(150) NULL,
                    jawaban_hash        VARCHAR(64)  NULL,
                    login_google        TINYINT(1)   NOT NULL DEFAULT 0,
                    dibuat_pada         DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    PRIMARY KEY (id),
                    UNIQUE KEY uq_users_username (username),
                    UNIQUE KEY uq_users_email (email)
                  ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;",

                @"CREATE TABLE IF NOT EXISTS transaksi (
                    id           INT           NOT NULL AUTO_INCREMENT,
                    no_transaksi VARCHAR(30)   NOT NULL,
                    tanggal      DATETIME      NOT NULL,
                    user_id      INT           NOT NULL,
                    total        DECIMAL(15,2) NOT NULL,
                    bayar        DECIMAL(15,2) NOT NULL,
                    kembalian    DECIMAL(15,2) NOT NULL,
                    metode_bayar VARCHAR(50)   NOT NULL DEFAULT 'Tunai',
                    bukti_bayar  VARCHAR(100)  NULL,
                    PRIMARY KEY (id),
                    UNIQUE KEY uq_transaksi_no (no_transaksi),
                    CONSTRAINT fk_transaksi_user FOREIGN KEY (user_id) REFERENCES users(id)
                  ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;",

                @"CREATE TABLE IF NOT EXISTS detail_transaksi (
                    id           INT           NOT NULL AUTO_INCREMENT,
                    transaksi_id INT           NOT NULL,
                    barang_id    INT           NULL,
                    kode_barang  VARCHAR(20)   NOT NULL,
                    nama_barang  VARCHAR(100)  NOT NULL,
                    jumlah       INT           NOT NULL,
                    harga_satuan DECIMAL(15,2) NOT NULL,
                    subtotal     DECIMAL(15,2) NOT NULL,
                    PRIMARY KEY (id),
                    CONSTRAINT fk_detail_transaksi FOREIGN KEY (transaksi_id) REFERENCES transaksi(id) ON DELETE CASCADE,
                    CONSTRAINT fk_detail_barang FOREIGN KEY (barang_id) REFERENCES barang(id) ON DELETE SET NULL
                  ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;"
            };

            using var conn = Conn();
            conn.Open();
            foreach (string sql in sqls)
            {
                Jalankan(conn, sql);
            }

            // Tabel dari versi lama (aplikasi desktop): tambahkan kolom yang belum ada
            if (!KolomAda(conn, "transaksi", "metode_bayar"))
            {
                Jalankan(conn, "ALTER TABLE transaksi ADD COLUMN metode_bayar VARCHAR(50) NOT NULL DEFAULT 'Tunai' AFTER kembalian;");
            }
            if (!KolomAda(conn, "transaksi", "bukti_bayar"))
            {
                Jalankan(conn, "ALTER TABLE transaksi ADD COLUMN bukti_bayar VARCHAR(100) NULL;");
            }
            if (!KolomAda(conn, "users", "email"))
            {
                Jalankan(conn, "ALTER TABLE users ADD COLUMN email VARCHAR(100) NULL;");
                Jalankan(conn, "ALTER TABLE users ADD UNIQUE KEY uq_users_email (email);");
            }
            if (!KolomAda(conn, "users", "pertanyaan_keamanan"))
            {
                Jalankan(conn, "ALTER TABLE users ADD COLUMN pertanyaan_keamanan VARCHAR(150) NULL;");
            }
            if (!KolomAda(conn, "users", "jawaban_hash"))
            {
                Jalankan(conn, "ALTER TABLE users ADD COLUMN jawaban_hash VARCHAR(64) NULL;");
            }
            if (!KolomAda(conn, "users", "login_google"))
            {
                Jalankan(conn, "ALTER TABLE users ADD COLUMN login_google TINYINT(1) NOT NULL DEFAULT 0;");
            }
            if (!KolomAda(conn, "users", "dibuat_pada"))
            {
                Jalankan(conn, "ALTER TABLE users ADD COLUMN dibuat_pada DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP;");
            }

            // Akun awal (dilewati kalau username sudah ada)
            var akun = new[]
            {
                ("admin", "admin123", "Administrator", "admin"),
                ("user",  "user123",  "Pengguna Biasa", "user")
            };
            foreach (var (username, password, nama, role) in akun)
            {
                using var cmd = new MySqlCommand(
                    "INSERT IGNORE INTO users (username, password_hash, nama_lengkap, role) " +
                    "VALUES (@u, @p, @n, @r);", conn);
                cmd.Parameters.AddWithValue("@u", username);
                cmd.Parameters.AddWithValue("@p", Keamanan.Hash(password));
                cmd.Parameters.AddWithValue("@n", nama);
                cmd.Parameters.AddWithValue("@r", role);
                cmd.ExecuteNonQuery();
            }

            // Pertanyaan keamanan untuk akun awal (jawaban: biru) agar fitur lupa password bisa dicoba
            using (var cmd = new MySqlCommand(
                @"UPDATE users SET pertanyaan_keamanan = @q, jawaban_hash = @j
                  WHERE username IN ('admin', 'user') AND pertanyaan_keamanan IS NULL;", conn))
            {
                cmd.Parameters.AddWithValue("@q", "Warna favorit Anda?");
                cmd.Parameters.AddWithValue("@j", Keamanan.HashJawaban("biru"));
                cmd.ExecuteNonQuery();
            }
        }

        private static User MapUser(MySqlDataReader r) => new User
        {
            Id = r.GetInt32(0),
            Username = r.GetString(1),
            NamaLengkap = r.GetString(2),
            Role = r.GetString(3),
            Email = r.IsDBNull(4) ? null : r.GetString(4),
            DibuatPada = r.GetDateTime(5)
        };

        private const string KolomUser = "id, username, nama_lengkap, role, email, dibuat_pada";

        // ================== Login ==================

        public User? Login(string username, string passwordHash)
        {
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand(
                "SELECT " + KolomUser + " FROM users WHERE username = @u AND password_hash = @p LIMIT 1;", conn);
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@p", passwordHash);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? MapUser(reader) : null;
        }

        // ================== Daftar akun ==================

        public bool UsernameAda(string username)
        {
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand("SELECT COUNT(*) FROM users WHERE username = @u;", conn);
            cmd.Parameters.AddWithValue("@u", username);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        public bool EmailAda(string email, int? kecualiId = null)
        {
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand(
                "SELECT COUNT(*) FROM users WHERE email = @e AND (@x IS NULL OR id <> @x);", conn);
            cmd.Parameters.AddWithValue("@e", email);
            cmd.Parameters.AddWithValue("@x", kecualiId.HasValue ? kecualiId.Value : DBNull.Value);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        /// <summary>Daftar akun baru (role selalu 'user'). Password dan jawaban disimpan sebagai hash.</summary>
        public long Daftar(string username, string password, string nama, string email, string pertanyaan, string jawaban)
        {
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand(
                @"INSERT INTO users (username, password_hash, nama_lengkap, role, email, pertanyaan_keamanan, jawaban_hash)
                  VALUES (@u, @p, @n, 'user', @e, @q, @j);", conn);
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@p", Keamanan.Hash(password));
            cmd.Parameters.AddWithValue("@n", nama);
            cmd.Parameters.AddWithValue("@e", email);
            cmd.Parameters.AddWithValue("@q", pertanyaan);
            cmd.Parameters.AddWithValue("@j", Keamanan.HashJawaban(jawaban));
            cmd.ExecuteNonQuery();
            return cmd.LastInsertedId;
        }

        // ================== Lupa password ==================

        /// <summary>null = username tidak ada; "" = akun belum punya pertanyaan keamanan.</summary>
        public string? AmbilPertanyaan(string username)
        {
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand("SELECT pertanyaan_keamanan FROM users WHERE username = @u;", conn);
            cmd.Parameters.AddWithValue("@u", username);
            object? hasil = cmd.ExecuteScalar();
            if (hasil == null)
            {
                return null;
            }
            return hasil is DBNull ? "" : Convert.ToString(hasil) ?? "";
        }

        /// <summary>Ubah password jika jawaban keamanan benar. false = jawaban salah.</summary>
        public bool ResetDenganJawaban(string username, string jawaban, string passwordBaru)
        {
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand(
                "UPDATE users SET password_hash = @p WHERE username = @u AND jawaban_hash = @j;", conn);
            cmd.Parameters.AddWithValue("@p", Keamanan.Hash(passwordBaru));
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@j", Keamanan.HashJawaban(jawaban));
            return cmd.ExecuteNonQuery() > 0;
        }

        // ================== Khusus Admin ==================

        public List<User> GetPengguna()
        {
            var list = new List<User>();
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand("SELECT " + KolomUser + " FROM users ORDER BY id;", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(MapUser(r));
            }
            return list;
        }

        public User? GetPenggunaById(int id)
        {
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand("SELECT " + KolomUser + " FROM users WHERE id = @id;", conn);
            cmd.Parameters.AddWithValue("@id", id);
            using var r = cmd.ExecuteReader();
            return r.Read() ? MapUser(r) : null;
        }

        public int JumlahAdmin()
        {
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand("SELECT COUNT(*) FROM users WHERE role = 'admin';", conn);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public int UpdatePengguna(int id, string nama, string? email, string role)
        {
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand(
                "UPDATE users SET nama_lengkap = @n, email = @e, role = @r WHERE id = @id;", conn);
            cmd.Parameters.AddWithValue("@n", nama);
            cmd.Parameters.AddWithValue("@e", string.IsNullOrWhiteSpace(email) ? DBNull.Value : email.Trim().ToLowerInvariant());
            cmd.Parameters.AddWithValue("@r", role);
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery();
        }

        public int ResetPasswordAdmin(int id, string passwordBaru)
        {
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand("UPDATE users SET password_hash = @p WHERE id = @id;", conn);
            cmd.Parameters.AddWithValue("@p", Keamanan.Hash(passwordBaru));
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery();
        }

        /// <summary>Hapus pengguna. Melempar MySqlException (1451) jika pengguna punya riwayat transaksi.</summary>
        public int HapusPengguna(int id)
        {
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand("DELETE FROM users WHERE id = @id;", conn);
            cmd.Parameters.AddWithValue("@id", id);
            return cmd.ExecuteNonQuery();
        }
    }
}
