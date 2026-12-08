// Name    : Thomas
// NIM     : 2481011
// Name    : Suardin Gea
// Nim     : 2481006
// Project : Aplikasi Iventaris Barang

using MySql.Data.MySqlClient;

namespace AplikasiInventarisBarang
{
    public class TransaksiRepository
    {
        private static MySqlConnection Conn() => new MySqlConnection(DatabaseConfig.GetConnectionString());

        /// <summary>
        /// Memeriksa isi keranjang terhadap database: barang masih ada, stok cukup, dan memperbarui
        /// nama / kode / harga sesuai data terbaru. Mengembalikan pesan kesalahan, atau null jika aman.
        /// </summary>
        public string? Validasi(List<ItemKeranjang> items)
        {
            if (items.Count == 0)
            {
                return "Keranjang masih kosong.";
            }

            using var conn = Conn();
            conn.Open();
            foreach (var it in items)
            {
                using var cmd = new MySqlCommand(
                    "SELECT kode_barang, nama_barang, stok, harga FROM barang WHERE id = @id;", conn);
                cmd.Parameters.AddWithValue("@id", it.BarangId);
                using var r = cmd.ExecuteReader();
                if (!r.Read())
                {
                    return "Barang dengan id " + it.BarangId + " sudah tidak ada.";
                }

                it.Kode = r.GetString(0);
                it.Nama = r.GetString(1);
                int stok = r.GetInt32(2);
                it.Harga = r.GetDecimal(3);

                if (it.Jumlah < 1)
                {
                    return "Jumlah barang \"" + it.Nama + "\" tidak valid.";
                }
                if (stok < it.Jumlah)
                {
                    return "Stok \"" + it.Nama + "\" tinggal " + stok + ", diminta " + it.Jumlah + ".";
                }
            }
            return null;
        }

        /// <summary>
        /// Simpan transaksi + kurangi stok dalam SATU transaksi database.
        /// Jika ada yang gagal (mis. stok kurang), semua dibatalkan (rollback).
        /// </summary>
        public Transaksi Simpan(int userId, string pembeli, List<ItemKeranjang> items, string metode, string? bukti)
        {
            decimal total = items.Sum(i => i.Subtotal);

            using var conn = Conn();
            conn.Open();
            using var tx = conn.BeginTransaction();

            foreach (var it in items)
            {
                using var cmd = new MySqlCommand(
                    "UPDATE barang SET stok = stok - @jml WHERE id = @id AND stok >= @jml;", conn, tx);
                cmd.Parameters.AddWithValue("@jml", it.Jumlah);
                cmd.Parameters.AddWithValue("@id", it.BarangId);
                if (cmd.ExecuteNonQuery() == 0)
                {
                    throw new InvalidOperationException(
                        "Stok barang \"" + it.Nama + "\" tidak cukup (atau barang sudah dihapus).");
                }
            }

            var t = new Transaksi
            {
                NoTransaksi = "TRX" + DateTime.Now.ToString("yyyyMMddHHmmssfff"),
                Tanggal = DateTime.Now,
                PembeliId = userId,
                Pembeli = pembeli,
                Total = total,
                Metode = metode,
                BuktiBayar = bukti,
                Items = items.ToList()
            };

            using (var cmd = new MySqlCommand(
                @"INSERT INTO transaksi (no_transaksi, tanggal, user_id, total, bayar, kembalian, metode_bayar, bukti_bayar)
                  VALUES (@no, @tgl, @uid, @total, @total, 0, @metode, @bukti);", conn, tx))
            {
                cmd.Parameters.AddWithValue("@no", t.NoTransaksi);
                cmd.Parameters.AddWithValue("@tgl", t.Tanggal);
                cmd.Parameters.AddWithValue("@uid", userId);
                cmd.Parameters.AddWithValue("@total", total);
                cmd.Parameters.AddWithValue("@metode", metode);
                cmd.Parameters.AddWithValue("@bukti", bukti == null ? DBNull.Value : bukti);
                cmd.ExecuteNonQuery();
                t.Id = cmd.LastInsertedId;
            }

            foreach (var it in items)
            {
                using var cmd = new MySqlCommand(
                    @"INSERT INTO detail_transaksi
                        (transaksi_id, barang_id, kode_barang, nama_barang, jumlah, harga_satuan, subtotal)
                      VALUES (@tid, @bid, @kode, @nama, @jml, @harga, @sub);", conn, tx);
                cmd.Parameters.AddWithValue("@tid", t.Id);
                cmd.Parameters.AddWithValue("@bid", it.BarangId);
                cmd.Parameters.AddWithValue("@kode", it.Kode);
                cmd.Parameters.AddWithValue("@nama", it.Nama);
                cmd.Parameters.AddWithValue("@jml", it.Jumlah);
                cmd.Parameters.AddWithValue("@harga", it.Harga);
                cmd.Parameters.AddWithValue("@sub", it.Subtotal);
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            return t;
        }

        /// <summary>Admin melihat semua transaksi (userId = null), user hanya miliknya sendiri.</summary>
        public List<Transaksi> GetRiwayat(int? userId)
        {
            const string sql = @"
                SELECT t.id, t.no_transaksi, t.tanggal, t.user_id, u.nama_lengkap, t.total, t.metode_bayar, t.bukti_bayar
                FROM transaksi t
                JOIN users u ON u.id = t.user_id
                WHERE (@semua = 1 OR t.user_id = @uid)
                ORDER BY t.id DESC;";

            var list = new List<Transaksi>();
            using var conn = Conn();
            conn.Open();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@semua", userId.HasValue ? 0 : 1);
            cmd.Parameters.AddWithValue("@uid", userId ?? 0);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(MapHeader(r));
            }
            return list;
        }

        private static Transaksi MapHeader(MySqlDataReader r) => new Transaksi
        {
            Id = r.GetInt64(0),
            NoTransaksi = r.GetString(1),
            Tanggal = r.GetDateTime(2),
            PembeliId = r.GetInt32(3),
            Pembeli = r.GetString(4),
            Total = r.GetDecimal(5),
            Metode = r.GetString(6),
            BuktiBayar = r.IsDBNull(7) ? null : r.GetString(7)
        };

        /// <summary>Ambil satu transaksi lengkap dengan detailnya.</summary>
        public Transaksi? Ambil(long id)
        {
            using var conn = Conn();
            conn.Open();

            Transaksi? t = null;
            using (var cmd = new MySqlCommand(
                @"SELECT t.id, t.no_transaksi, t.tanggal, t.user_id, u.nama_lengkap, t.total, t.metode_bayar, t.bukti_bayar
                  FROM transaksi t JOIN users u ON u.id = t.user_id WHERE t.id = @id;", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    t = MapHeader(r);
                }
            }
            if (t == null)
            {
                return null;
            }

            using (var cmd = new MySqlCommand(
                @"SELECT IFNULL(barang_id, 0), kode_barang, nama_barang, jumlah, harga_satuan
                  FROM detail_transaksi WHERE transaksi_id = @id ORDER BY id;", conn))
            {
                cmd.Parameters.AddWithValue("@id", id);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    t.Items.Add(new ItemKeranjang
                    {
                        BarangId = r.GetInt32(0),
                        Kode = r.GetString(1),
                        Nama = r.GetString(2),
                        Jumlah = r.GetInt32(3),
                        Harga = r.GetDecimal(4)
                    });
                }
            }
            return t;
        }

        /// <summary>
        /// Batalkan (hapus) transaksi dan kembalikan stok barang. Mengembalikan (ditemukan, namaFileBukti).
        /// </summary>
        public (bool Ditemukan, string? Bukti) Batalkan(long id)
        {
            using var conn = Conn();
            conn.Open();
            using var tx = conn.BeginTransaction();

            string? bukti = null;
            using (var cmd = new MySqlCommand("SELECT bukti_bayar FROM transaksi WHERE id = @id;", conn, tx))
            {
                cmd.Parameters.AddWithValue("@id", id);
                object? hasil = cmd.ExecuteScalar();
                if (hasil == null)
                {
                    return (false, null);
                }
                bukti = hasil is DBNull ? null : Convert.ToString(hasil);
            }

            using (var cmd = new MySqlCommand(
                @"UPDATE barang b JOIN detail_transaksi d ON d.barang_id = b.id
                  SET b.stok = b.stok + d.jumlah WHERE d.transaksi_id = @id;", conn, tx))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }

            using (var cmd = new MySqlCommand("DELETE FROM transaksi WHERE id = @id;", conn, tx))
            {
                cmd.Parameters.AddWithValue("@id", id);
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            return (true, bukti);
        }
    }
}
