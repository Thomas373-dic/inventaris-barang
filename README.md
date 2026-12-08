# Aplikasi Inventaris Barang (ASP.NET Core MVC + REST API + MySQL)

Aplikasi web yang berjalan di **browser (localhost)**. Saat dijalankan dari Visual Studio 2022
(tombol **F5** / profil **http**), browser otomatis terbuka di **http://localhost:5080**.

## Cara menjalankan

1. Nyalakan MySQL (XAMPP / MySQL Server).
2. Buka `AplikasiInventarisBarang.csproj` di Visual Studio 2022 (Open a project or solution).
3. Buka `DatabaseConfig.cs`, ganti `Password` dengan password MySQL Anda (kosongkan `""` jika root tanpa password).
4. Tekan **F5**. NuGet (`MySql.Data`) di-restore otomatis, database `db_inventaris` dan semua tabel
   dibuat otomatis jika belum ada (data lama tidak dihapus).
5. Login:
   - Admin: `admin` / `admin123`
   - User : `user` / `user123`
   - Atau klik **Buat Akun Baru** (role selalu User).

Butuh .NET 8 SDK (sudah ikut Visual Studio 2022 versi terbaru).

## Fitur web

| Role  | Menu |
|-------|------|
| Admin | Data Barang (tambah / ubah / hapus / cari), Data Pengguna (+ reset password), Riwayat semua transaksi |
| User  | Lihat dan Beli Barang (keranjang), Pembayaran, Riwayat pembelian sendiri |

### Alur pembayaran
1. User klik **Bayar & Cetak Resi** di keranjang.
2. Pilih **Bank** atau **E-Wallet**, lalu klik **Salin Nomor** (wajib; tombol berikutnya terkunci sebelum itu).
3. Klik **Saya Sudah Bayar**, lalu **unggah foto bukti pembayaran** (JPG / PNG / WEBP, maks 5 MB; wajib).
4. Klik **Kirim Bukti & Cetak Resi**: transaksi tersimpan, stok berkurang, resi tampil dan siap dicetak.

Server ikut memeriksa: salin nomor tercatat di session, isi file dicek (bukan hanya nama file),
dan foto disimpan di `App_Data/bukti` (tidak bisa dibuka langsung lewat URL; hanya lewat halaman
yang mengecek pemiliknya atau Admin).

Ganti rekening / e-wallet tujuan di `Helpers.cs` (class `PembayaranConfig`). Isinya hanya contoh.

## REST API (Postman)

1. Jalankan aplikasi (F5).
2. Postman > Import > pilih `postman/Inventaris.postman_collection.json`.
3. Jalankan **1. Auth > POST Login Admin** dulu. Cookie sesi disimpan otomatis oleh Postman.

Base URL: `http://localhost:5080`

| Method | URL | Akses |
|--------|-----|-------|
| POST   | /api/auth/login | umum |
| POST   | /api/auth/register | umum |
| POST   | /api/auth/logout | login |
| GET    | /api/auth/me | login |
| GET    | /api/barang , /api/barang?q= , /api/barang/{id} | login |
| POST   | /api/barang | Admin |
| PUT    | /api/barang/{id} | Admin |
| PATCH  | /api/barang/{id}/stok | Admin |
| DELETE | /api/barang/{id} | Admin |
| GET    | /api/users , /api/users/{id} | Admin |
| PUT    | /api/users/{id} , /api/users/{id}/password | Admin |
| DELETE | /api/users/{id} | Admin |
| GET    | /api/pembayaran | login |
| GET    | /api/transaksi , /api/transaksi/{id} , /api/transaksi/{id}/bukti | login (User hanya miliknya) |
| POST   | /api/transaksi (form-data: metode, items, bukti) | User |
| DELETE | /api/transaksi/{id} (stok dikembalikan) | Admin |

Kode respons: 200 OK, 201 Created, 204 No Content, 400 Bad Request, 401 (belum login),
403 (bukan Admin), 404 Not Found, 409 Conflict. Pesan kesalahan berbentuk `{ "pesan": "..." }`.

Contoh body `POST /api/barang`:
```json
{ "kodeBarang": "BRG010", "namaBarang": "Keyboard Mekanik", "kategori": "Elektronik", "stok": 10, "harga": 350000 }
```

## Struktur

```
AplikasiInventarisBarang.csproj
Program.cs                     # konfigurasi web, login cookie, session, database
Models.cs                      # model data, ViewModel, request API
Helpers.cs                     # hash password, format, rekening tujuan pembayaran
BuktiService.cs                # simpan & baca foto bukti pembayaran
BarangRepository.cs / AuthRepository.cs / TransaksiRepository.cs   # akses MySQL
Controllers/                   # halaman web (Account, Home, Barang, Pengguna, Belanja, Riwayat)
Controllers/Api/               # REST API (Auth, Barang, Users, Transaksi)
Views/                         # halaman Razor
wwwroot/css, wwwroot/js        # tampilan dan JavaScript
database/db_inventaris.sql     # skrip database (opsional, aplikasi membuatnya otomatis)
postman/                       # koleksi Postman
```

## Catatan keamanan (apa adanya)

- Password disimpan sebagai hash SHA-256 (tanpa salt) agar kompatibel dengan akun versi desktop.
  Untuk aplikasi sungguhan gunakan BCrypt / ASP.NET Identity.
- Belum ada pembatasan percobaan login / jawaban keamanan.
- Pembayaran tidak diverifikasi otomatis; bukti foto hanya untuk dilihat Admin.
