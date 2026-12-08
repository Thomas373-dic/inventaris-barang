// Halaman pembayaran:
//  1) User wajib klik "Salin Nomor"  -> tombol "Saya Sudah Bayar" baru aktif
//  2) Klik "Saya Sudah Bayar"        -> muncul kolom unggah foto bukti
//  3) Pilih foto                     -> tombol "Kirim Bukti & Cetak Resi" aktif
// Server tetap memeriksa semuanya lagi (salin nomor tercatat di session, foto dicek isinya).
(function () {
    'use strict';

    var data = JSON.parse(document.getElementById('dataBayar').textContent);
    var form = document.getElementById('formBukti');
    var radios = form.querySelectorAll('input[name=kelompok]');
    var pilihan = document.getElementById('pilihan');
    var atasNama = document.getElementById('atasNama');
    var nomor = document.getElementById('nomor');
    var lblNomor = document.getElementById('lblNomor');
    var metode = document.getElementById('metode');
    var btnSalin = document.getElementById('btnSalin');
    var btnSudah = document.getElementById('btnSudah');
    var infoSalin = document.getElementById('infoSalin');
    var stepBukti = document.getElementById('stepBukti');
    var inputBukti = document.getElementById('bukti');
    var preview = document.getElementById('preview');
    var btnKirim = document.getElementById('btnKirim');
    var token = form.querySelector('input[name=__RequestVerificationToken]');

    var sudahSalin = false;

    function kelompokAktif() {
        return form.querySelector('input[name=kelompok]:checked').value;
    }

    function pilihanSaatIni() {
        var kelompok = kelompokAktif();
        var daftar = data.filter(function (p) { return p.kelompok === kelompok; });
        return daftar[pilihan.selectedIndex] || daftar[0];
    }

    // Setiap kali metode berubah, user wajib salin nomor lagi
    function reset() {
        sudahSalin = false;
        btnSudah.disabled = true;
        stepBukti.classList.add('hidden');
        btnKirim.disabled = true;
        inputBukti.value = '';
        preview.classList.add('hidden');
        infoSalin.innerHTML = 'Klik <b>Salin Nomor</b> terlebih dahulu, lalu tempel nomornya di aplikasi bank / e-wallet Anda.';
        infoSalin.style.color = '';
    }

    function tampilkan() {
        var p = pilihanSaatIni();
        atasNama.value = p.atasNama;
        nomor.value = p.nomor;
        metode.value = p.label;
        lblNomor.textContent = kelompokAktif() === 'Bank' ? 'No. rekening' : 'No. e-wallet';
        reset();
    }

    function isiPilihan() {
        var kelompok = kelompokAktif();
        pilihan.innerHTML = '';
        data.filter(function (p) { return p.kelompok === kelompok; }).forEach(function (p) {
            var opt = document.createElement('option');
            opt.textContent = p.nama;
            pilihan.appendChild(opt);
        });
        tampilkan();
    }

    function salinKeClipboard(teks) {
        if (navigator.clipboard && window.isSecureContext) {
            return navigator.clipboard.writeText(teks);
        }
        return new Promise(function (ok, gagal) {
            var area = document.createElement('textarea');
            area.value = teks;
            area.style.position = 'fixed';
            area.style.opacity = '0';
            document.body.appendChild(area);
            area.select();
            var berhasil = false;
            try { berhasil = document.execCommand('copy'); } catch (e) { berhasil = false; }
            document.body.removeChild(area);
            berhasil ? ok() : gagal(new Error('Salin gagal'));
        });
    }

    btnSalin.addEventListener('click', function () {
        salinKeClipboard(nomor.value).then(function () {
            // catat di server bahwa nomor sudah disalin untuk metode ini
            return fetch('/Belanja/SalinNomor', {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded',
                    'RequestVerificationToken': token ? token.value : ''
                },
                body: 'metode=' + encodeURIComponent(metode.value),
                credentials: 'same-origin'
            });
        }).then(function (res) {
            if (!res.ok) { throw new Error('Server menolak'); }
            sudahSalin = true;
            btnSudah.disabled = false;
            infoSalin.textContent = 'Nomor berhasil disalin. Lakukan pembayaran, lalu klik "Saya Sudah Bayar".';
            infoSalin.style.color = '#15803d';
        }).catch(function () {
            sudahSalin = false;
            btnSudah.disabled = true;
            infoSalin.textContent = 'Nomor gagal disalin. Salin manual lalu tekan tombol Salin Nomor lagi.';
            infoSalin.style.color = '#b91c1c';
        });
    });

    btnSudah.addEventListener('click', function () {
        if (!sudahSalin) { return; }
        stepBukti.classList.remove('hidden');
        stepBukti.scrollIntoView({ behavior: 'smooth', block: 'center' });
    });

    inputBukti.addEventListener('change', function () {
        var file = inputBukti.files && inputBukti.files[0];
        if (!file) {
            btnKirim.disabled = true;
            preview.classList.add('hidden');
            return;
        }
        if (!/^image\/(jpeg|png|webp)$/.test(file.type) || file.size > 5 * 1024 * 1024) {
            alert('Foto harus JPG, PNG, atau WEBP dan maksimal 5 MB.');
            inputBukti.value = '';
            btnKirim.disabled = true;
            preview.classList.add('hidden');
            return;
        }
        preview.src = URL.createObjectURL(file);
        preview.classList.remove('hidden');
        btnKirim.disabled = false;
    });

    form.addEventListener('submit', function (e) {
        if (!sudahSalin || !inputBukti.files || !inputBukti.files[0]) {
            e.preventDefault();
        }
    });

    radios.forEach(function (r) { r.addEventListener('change', isiPilihan); });
    pilihan.addEventListener('change', tampilkan);
    isiPilihan();
})();
