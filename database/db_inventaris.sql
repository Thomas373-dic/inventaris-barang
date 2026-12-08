-- =====================================================================
-- db_inventaris.sql
-- Aman dijalankan berulang kali: TIDAK ada DROP/TRUNCATE/DELETE.
-- Database dan tabel hanya dibuat jika belum ada.
-- =====================================================================

CREATE DATABASE IF NOT EXISTS `db_inventaris`
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE `db_inventaris`;

CREATE TABLE IF NOT EXISTS `barang` (
  `id`          INT           NOT NULL AUTO_INCREMENT,
  `kode_barang` VARCHAR(20)   NOT NULL,
  `nama_barang` VARCHAR(100)  NOT NULL,
  `kategori`    VARCHAR(50)   NOT NULL,
  `stok`        INT           NOT NULL DEFAULT 0,
  `harga`       DECIMAL(15,2) NOT NULL DEFAULT 0.00,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_barang_kode` (`kode_barang`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ---------------------------------------------------------------------
-- (OPSIONAL) Data contoh. Aman diulang: INSERT IGNORE melewati kode
-- yang sudah ada berkat UNIQUE KEY pada kode_barang.
-- Hapus tanda komentar (--) di bawah jika ingin memakainya.
-- ---------------------------------------------------------------------
-- INSERT IGNORE INTO `barang` (`kode_barang`, `nama_barang`, `kategori`, `stok`, `harga`) VALUES
--   ('BRG001', 'Mouse Wireless',  'Elektronik', 25,  85000.00),
--   ('BRG002', 'Buku Tulis A5',   'Alat Tulis', 120, 7500.00),
--   ('BRG003', 'Kursi Kantor',    'Perabot',    10,  450000.00);


-- =====================================================================
-- TABEL TAMBAHAN (login Admin/User + pembelian + resi)
-- Semua memakai IF NOT EXISTS, jadi data lama tidak terhapus.
-- =====================================================================

CREATE TABLE IF NOT EXISTS `users` (
  `id`                  INT          NOT NULL AUTO_INCREMENT,
  `username`            VARCHAR(30)  NOT NULL,
  `password_hash`       VARCHAR(64)  NOT NULL,
  `nama_lengkap`        VARCHAR(100) NOT NULL,
  `role`                ENUM('admin','user') NOT NULL DEFAULT 'user',
  `email`               VARCHAR(100) NULL,
  `pertanyaan_keamanan` VARCHAR(150) NULL,
  `jawaban_hash`        VARCHAR(64)  NULL,
  `login_google`        TINYINT(1)   NOT NULL DEFAULT 0,
  `dibuat_pada`         DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_users_username` (`username`),
  UNIQUE KEY `uq_users_email` (`email`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `transaksi` (
  `id`           INT           NOT NULL AUTO_INCREMENT,
  `no_transaksi` VARCHAR(30)   NOT NULL,
  `tanggal`      DATETIME      NOT NULL,
  `user_id`      INT           NOT NULL,
  `total`        DECIMAL(15,2) NOT NULL,
  `bayar`        DECIMAL(15,2) NOT NULL,
  `kembalian`    DECIMAL(15,2) NOT NULL,
  `metode_bayar` VARCHAR(50)   NOT NULL DEFAULT 'Tunai',
  `bukti_bayar`  VARCHAR(100)  NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_transaksi_no` (`no_transaksi`),
  CONSTRAINT `fk_transaksi_user` FOREIGN KEY (`user_id`) REFERENCES `users`(`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Jika tabel `transaksi` sudah ada dari versi sebelumnya, aplikasi menambah kolom
-- metode_bayar otomatis. Manual (opsional):
-- ALTER TABLE `transaksi` ADD COLUMN `metode_bayar` VARCHAR(50) NOT NULL DEFAULT 'Tunai' AFTER `kembalian`;
-- ALTER TABLE `transaksi` ADD COLUMN `bukti_bayar` VARCHAR(100) NULL;   -- nama file foto bukti pembayaran

CREATE TABLE IF NOT EXISTS `detail_transaksi` (
  `id`           INT           NOT NULL AUTO_INCREMENT,
  `transaksi_id` INT           NOT NULL,
  `barang_id`    INT           NULL,
  `kode_barang`  VARCHAR(20)   NOT NULL,
  `nama_barang`  VARCHAR(100)  NOT NULL,
  `jumlah`       INT           NOT NULL,
  `harga_satuan` DECIMAL(15,2) NOT NULL,
  `subtotal`     DECIMAL(15,2) NOT NULL,
  PRIMARY KEY (`id`),
  CONSTRAINT `fk_detail_transaksi` FOREIGN KEY (`transaksi_id`) REFERENCES `transaksi`(`id`) ON DELETE CASCADE,
  CONSTRAINT `fk_detail_barang` FOREIGN KEY (`barang_id`) REFERENCES `barang`(`id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

-- Jika tabel `users` sudah ada dari versi sebelumnya, aplikasi menambah kolom baru
-- (email, pertanyaan_keamanan, jawaban_hash, login_google, dibuat_pada) otomatis saat dijalankan.
-- Akun awal (password disimpan sebagai hash SHA-256; jawaban keamanan awal: biru)
--   admin / admin123      user / user123
INSERT IGNORE INTO `users` (`username`, `password_hash`, `nama_lengkap`, `role`) VALUES
  ('admin', '240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9', 'Administrator',  'admin'),
  ('user',  'e606e38b0d8c19b24cf0ee3808183162ea7cd63ff7912dbb22b5e803286b4446', 'Pengguna Biasa', 'user');
