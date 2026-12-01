# Loncat (Space) dan Dodge (Shift)

- **Tanggal:** 2026-11-19
- **Konteks:** Final Project (EAS), branch `fp-player-weapons`. Mekanik player dan senjata dipegang Sultan; maze trap direncanakan dan dibuat teman tim (bentuk trap belum ditentukan).
- **Status:** disetujui (2026-11-19), diimplementasikan 2026-12-01. **Perubahan 2026-12-01 atas permintaan Sultan:** double jump (1 loncatan tambahan di udara, 0,8 m) dan dodge di udara (*air dash*, 1× per loncatan, ketinggian ditahan selama dash) **ditambahkan**, menggantikan larangan "tanpa loncat ganda / tanpa dodge di udara" di bawah. Trap: hanya TrapDoor yang tidak melukai player di udara (lihat dokumen desain §1).

## 1. Tujuan dan alasan

Akan ada maze trap, jadi player perlu **loncat** untuk melewatinya. Bentuk trap belum ada gambaran dan dikerjakan teman, jadi loncat harus umum: apa pun bentuk trap nanti (petak berbahaya di lantai, lubang, penghalang rendah), trap cukup membaca apakah player sedang di udara. Space dipakai untuk loncat, jadi **dodge pindah ke Shift**. Dodge juga belum punya animasi: selama dash 20 m/s yang diputar animasi lari (dibatasi 1,6×), jadi player terlihat meluncur.

**Berhasil kalau:**
- Space membuat player loncat dengan tinggi dan jarak yang cukup untuk melompati trap selebar ±3 m saat berlari, lalu mendarat dengan animasi.
- Trap yang sudah ada (`DungeonTrap`) tidak melukai player yang sedang di udara, dan trap baru temanmu bisa memakai cara yang sama.
- Shift memicu dodge yang terlihat seperti lompatan pendek, bukan meluncur.
- Loop game (Safe Room → Level 6 → Victory/Game Over) tetap jalan, dan pemain tidak pernah jatuh menembus lantai.

**Gagal walaupun "jalan" kalau:**
- Player jatuh menembus lantai, tersangkut di udara, atau jatuh tanpa akhir.
- Loncat bisa dirantai (loncat ganda) atau dodge di udara bisa dipakai untuk memperpanjang loncatan. Itu membuat maze trap tidak ada artinya.
- Trap melukai player yang sedang melompatinya.
- Kaki meluncur atau kamera tersentak saat loncat, mendarat, atau dodge.

**Bukan bagian dari pekerjaan ini:** membuat maze atau trap baru (teman tim), damage jatuh, sprint, jongkok, animasi serangan di udara (klip `JumpAirAttack` ada tapi tidak dipakai), musuh yang bisa loncat, klip roll baru, suara loncat atau mendarat yang baru.

## 2. Pendekatan yang dipertimbangkan

**Loncat**

| Pendekatan | Untung | Rugi |
|---|---|---|
| **A. Gravitasi sungguhan + deteksi lantai** (dipilih) | Mendukung semua bentuk trap (petak, lubang, penghalang); jatuh dari tepi terasa wajar | Kuncian tinggi lantai yang sekarang diganti, jadi perlu jaring pengaman jatuh dan diuji di dungeon PCG |
| B. Lengkungan di atas tinggi lantai tetap | Paling sederhana, tidak mungkin jatuh menembus lantai | Tidak bisa dipakai untuk lubang atau naik ke penghalang; harus dibongkar kalau trap temanmu ternyata jurang |

**Animasi dodge** (tidak ada klip roll/dodge di paket mana pun)

| Pendekatan | Untung | Rugi |
|---|---|---|
| **A. Lompatan rendah dengan pose loncat wizard** (dipilih) | Kaki terangkat, jadi tidak terlihat meluncur; satu gaya dengan loncat; tanpa aset baru; angka dodge tidak berubah | Bukan roll |
| B. Roll prosedural (model diputar 360°) | Tanpa aset baru | Dalam 0,2 detik hampir tidak terbaca; model chibi berputar berisiko terlihat lucu |
| C. Klip roll dari Mixamo | Paling bagus | Aset diunduh manual; dodge harus diperpanjang ke ±0,5 detik supaya terbaca (mengubah angka desain) |

## 3. Desain

### 3.1 Tombol
- Keyboard: **Shift** (kiri dan kanan) = Dodge, **Space** = Loncat.
- Gamepad: **A** (`buttonSouth`) = Loncat (binding template yang sudah ada), **B** (`buttonEast`) = Dodge.
- Action `Player/Jump` dari template dipakai; `Player/Dodge` diganti binding-nya. `Sprint` dan `Crouch` (template, tidak dipakai) dibiarkan.
- Halaman Cara Main: baris `Space · Dodge` menjadi `Shift · Dodge`, ditambah `Space · Loncat` / `Jump` (kunci di `StringsId` dan `StringsEn`).

### 3.2 Loncat [Asumsi, angka baru]
- Tinggi puncak **1,0 m**, gravitasi **19 m/s²** (lebih tegas dari 9,81 supaya tidak terasa melayang), jadi kecepatan awal ±6,2 m/s dan waktu di udara ±0,65 s.
- Jarak lompatan pada Move Speed: 5 m/s → ±3,2 m; Palu 4 m/s → ±2,6 m; Tombak + Phalanx 2,85 m/s → ±1,85 m. **Catatan untuk pembuat trap:** trap yang wajib dilompati sebaiknya tidak lebih lebar dari ±2,5 m.
- Hanya dari lantai: tidak ada loncat ganda, tidak bisa loncat saat dodge.
- Arah di udara bisa dikendalikan penuh dengan WASD pada Move Speed, karena lebih ramah untuk maze. [Keputusan builder]
- *Coyote time* 0,1 s (masih bisa loncat sesaat setelah melangkah keluar tepi) dan *jump buffer* 0,1 s (Space yang ditekan sesaat sebelum mendarat tetap dihitung). [Keputusan builder]
- Menyerang di udara boleh (layer `UpperBody` sudah memisahkan badan atas).
- Knockback tetap bekerja di udara (horizontal).

### 3.3 Gravitasi dan lantai
- `PlayerController` memakai kecepatan vertikal dan gravitasi, menggantikan kuncian `groundY`. Lantai dideteksi dari `CharacterController.isGrounded`. Saat di lantai, ada dorongan kecil ke bawah supaya player menempel saat menuruni undakan kecil.
- **Jaring pengaman:** kalau player jatuh lebih dari **8 m** di bawah posisi aman terakhir di lantai, ia dikembalikan ke posisi itu tanpa damage, dan event `FellOut` dipanggil (teman bisa menambah damage untuk jurang). Posisi aman dicatat saat berdiri di lantai. [Keputusan builder]
- `Teleport` mereset kecepatan vertikal dan posisi aman.
- **API untuk trap:** `PlayerController.IsGrounded` (dan `IsAirborne`). `DungeonTrap` diberi satu syarat: tidak memberi damage selama player di udara. File ini milik teman, dan perubahannya hanya satu baris.

### 3.4 Dodge
- Angka tetap: 4 m dalam 0,2 s, kebal, cooldown 1 s, jarak tidak dipengaruhi Move Speed.
- Hanya dari lantai (tidak ada dodge di udara).
- Lompatan kecil: kecepatan vertikal awal yang membuat player terangkat ±0,1 m dan mendarat sekitar akhir dash, dengan pose kaki terangkat dari klip loncat wizard. Klip persisnya (`JumpUp` atau potongan `JumpStart`) dipilih saat uji visual. [Keputusan builder]

### 3.5 Animasi (player saja)
- Parameter baru: `Grounded` (bool), `VerticalSpeed` (float), `Dodging` (bool).
- State baru di layer dasar:
  - `Airborne`: blend 1D dari `VerticalSpeed`, `JumpUp` saat naik dan `JumpAir` saat turun.
  - `Land`: `JumpEnd` saat mendarat. Kalau player langsung bergerak, transisi ke `Locomotion` dibuat cepat supaya kaki tidak meluncur.
  - `Dodge`.
- Transisi:
  - `Locomotion` → `Airborne` saat tidak di lantai (termasuk jatuh dari tepi);
  - `Airborne` → `Land` saat mendarat;
  - Any State → `Dodge` saat `Dodging`;
  - `Dodge` → `Locomotion` saat selesai.
- Layer `UpperBody` (serangan, hit) dan `AimLook` tetap jalan di atasnya.
- Suara: tidak ada langkah kaki selama di udara. Saat mendarat diputar suara langkah sekali. Dodge tetap memakai suara `dash`.

## 4. Pengujian
- **EditMode:**
  - binding (Shift dan B = Dodge, Space dan A = Loncat);
  - matematika loncat (kecepatan awal dan waktu di udara dari tinggi dan gravitasi);
  - logika coyote/buffer (fungsi murni);
  - struktur animator (parameter, state, transisi);
  - teks Cara Main di kedua bahasa;
  - trap mengabaikan player di udara.
- **Uji Play mode (scripted):**
  - tinggi puncak dan lama di udara, jarak lompatan pada 5 m/s, mendarat kembali di lantai;
  - lompat melewati `DungeonTrap` tanpa damage, sedangkan berjalan melewatinya kena damage;
  - dodge: lompatan kecil tanpa kaki meluncur;
  - jaring pengaman jatuh;
  - screenshot pose loncat dan dodge.
- **Dokumen:** dokumen desain §1 (tabel tombol, dodge, loncat) dan riwayat; CLAUDE.md (input).

## 5. Diserahkan ke builder
- Klip pose dodge yang paling enak dilihat, durasi transisi animasi, dan besar dorongan ke bawah saat di lantai.
- Nama konstanta dan letaknya (konstanta di `PlayerController`, seperti angka dodge sekarang).
