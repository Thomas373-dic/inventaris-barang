// Umum: ikon mata di semua kolom password + konfirmasi sebelum menghapus.
(function () {
    'use strict';

    var ikonMata = function (dicoret) {
        return '<svg width="22" height="16" viewBox="0 0 20 14" aria-hidden="true">' +
            '<ellipse cx="10" cy="7" rx="8" ry="4.5" fill="none" stroke="#464646" stroke-width="1.5"/>' +
            '<circle cx="10" cy="7" r="2.5" fill="#464646"/>' +
            (dicoret ? '<path d="M2 11.5L18 2.5" stroke="#464646" stroke-width="1.5"/>' : '') +
            '</svg>';
    };

    // Tambahkan tombol mata pada setiap input password
    document.querySelectorAll('input[type=password]').forEach(function (input) {
        var bungkus = document.createElement('div');
        bungkus.className = 'pw';
        input.parentNode.insertBefore(bungkus, input);
        bungkus.appendChild(input);

        var tombol = document.createElement('button');
        tombol.type = 'button';
        tombol.className = 'eye';
        tombol.title = 'Tampilkan / sembunyikan password';
        tombol.innerHTML = ikonMata(true);       // dicoret = password tersembunyi
        tombol.addEventListener('click', function () {
            var tampil = input.type === 'password';
            input.type = tampil ? 'text' : 'password';
            tombol.innerHTML = ikonMata(!tampil);
            input.focus();
        });
        bungkus.appendChild(tombol);
    });

    // Konfirmasi hapus: <form data-konfirmasi="Pesan...">
    document.querySelectorAll('form[data-konfirmasi]').forEach(function (form) {
        form.addEventListener('submit', function (e) {
            if (!window.confirm(form.getAttribute('data-konfirmasi'))) {
                e.preventDefault();
            }
        });
    });
})();
