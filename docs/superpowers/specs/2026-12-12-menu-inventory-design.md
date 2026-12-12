# Menu Inventory (Tab)

Tanggal: 2026-12-12. Keputusan Sultan: isi "lihat + tukar senjata", game berhenti saat menu terbuka.

## Tujuan

Player bisa membaca build-nya kapan saja: senjata di tangan, senjata cadangan, stat akhir, dan buff tiap senjata. Sebelumnya stat cadangan dan efek buff hanya terlihat sekali di kartu MathGate.

## Bukan tujuan

- Tidak ada item baru, ramuan, atau slot ketiga.
- Tidak ada membuang senjata atau buff. Pilihan MathGate tetap permanen (GDD).

## Pendekatan

1. **Lihat + tukar (dipilih).** Memakai data `PlayerBuild` yang sudah ada, tanpa mengubah balance.
2. Lihat saja: lebih cepat, tapi menu terasa pasif.
3. Item habis pakai: sistem baru di luar GDD, balance ikut berubah.

## Perilaku

- **Tab** (gamepad: tombol View/Select) membuka dan menutup. **Esc** juga menutup, tanpa membuka menu jeda.
- Tidak bisa dibuka di atas menu jeda, panel pilihan, atau layar akhir, atau saat player mati.
- Game berhenti lewat `ModalStack`, sama dengan menu lain.
- Dua kartu: DIPEGANG (kiri) dan CADANGAN (kanan).
  - Stat akhir senjata itu beserta buff-nya. Hijau = lebih baik dari senjata polos, merah = lebih buruk. Stat yang nol tidak ditampilkan.
  - Range 200 m (Panah, Tongkat) ditulis "Tak terbatas".
  - Buff: ikon, nama, jumlah tumpukan (×2), keuntungan, dan kerugian.
- Menukar: klik kartu cadangan, Enter saat kartu itu disorot, atau Q. Menu tetap terbuka dan sorotan ikut ke senjata yang baru dipegang.
- Jeda tukar 0,3 s tidak berlaku di menu, karena waktu berhenti dan jeda itu tidak akan pernah habis. Cooldown serangan tetap berjalan seperti tukar biasa.
- Cadangan kosong: kartu kanan menampilkan "Kosong" dengan penjelasan.

## Teknis

- `InventoryView` + `InventoryCardView` di GameUI, dibuat `UIBuilder`.
- `StatPreview.Sheet` (baris stat) dan `RunText.BuffStacks` (pengelompokan buff): logika murni, dites.
- Aksi baru `Player/Inventory`. `GameUI.ToggleInventory` dan `GameUI.HandleEscape` mengatur urutan menu.
