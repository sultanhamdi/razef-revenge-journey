# Animasi Serangan per Senjata dan Timing Hantaman

- **Tanggal:** 2026-12-06
- **Konteks:** FP (EAS), langkah 2 audit senjata untuk kamera over-the-shoulder. Langkah 1 (shader VFX, partikel, ukuran senjata) sudah selesai.
- **Status:** disetujui Sultan (2026-12-06, pendekatan B, "lanjut kerjain").

## 1. Tujuan dan alasan

Dari belakang bahu, serangan terlihat salah karena dua hal.
- **Semua senjata melee berbagi satu animasi.** Tinju, pedang, tombak, dan palu memakai `Attack01` (tebasan).
- **Damage tidak menunggu animasi.** Tinju, pedang, tombak, dan panah memberi damage saat diklik, sebelum ayunannya sampai. Palu menunggu 0,35 s, tapi ayunannya sudah selesai di 0,24 s.

**Berhasil kalau:** setiap senjata punya gerakan yang cocok (tebas, tusuk, hantam lantai), dan damage, VFX, serta suaranya muncul di frame saat tangan atau senjata mencapai sasaran.

**Gagal walaupun "jalan" kalau:**
- serangan terasa lamban, karena ancang-ancang lebih lama dari angka di bawah;
- cooldown atau damage berubah dari angka GDD;
- serangan tetap kena saat player sudah mati atau sedang dodge.

**Bukan bagian dari pekerjaan ini:** VFX baru dan sudut VFX (langkah 3), konfirmasi kena (langkah 4), animasi menarik tali busur dan busur tegak (langkah 5), serta animasi serangan musuh.

## 2. Pendekatan (dipilih Sultan: B)

| Pendekatan | Untung | Rugi |
|---|---|---|
| A. Damage tetap instan, animasi dipercepat dari dekat titik hantam | Paling responsif | Ayunan terlihat terpotong, tanpa ancang-ancang |
| **B. Damage menunggu ayunan** (dipilih) | Berbobot seperti Skyrim. Hantaman, VFX, dan suara terjadi bersamaan. | Ancang-ancang pendek; musuh bisa keluar jangkauan selama itu |
| C. Campuran: ringan instan, berat menunggu | Kompromi | Rasa serangan tidak konsisten antarsenjata |

## 3. Desain

### 3.1 Ancang-ancang per senjata [Asumsi]
Field baru `WeaponDefinition.windup` (detik), yaitu jarak dari klik sampai hantaman:

| Senjata | Ancang-ancang | Animasi |
|---|---|---|
| Tinju | 0,10 s | `Attack01` (tebasan cakar) |
| Pedang | 0,12 s | `Attack01` (tebasan) |
| Tombak | 0,20 s | `Attack02Start` (tusukan) |
| Palu | 0,35 s (sama seperti sekarang, menggantikan konstanta `HammerSwingDelay`) | `Attack04` (hantam lantai) |
| Panah | 0,10 s | `Attack02Start` (lengan lurus ke depan saat melepas) |
| Tongkat | 0 (jeda cast 0,2 s dari GDD sudah menjadi ancang-ancangnya) | `Attack02Start` (tongkat menusuk ke depan, bola keluar dari ujung) |

Field baru `WeaponDefinition.attackAnimation` adalah indeks klip serangan player: 0 = `Attack01`, 1 = `Attack02Start`, 2 = `Attack04`.

### 3.2 Animasi mengikuti ancang-ancang
- Setiap klip serangan player punya titik mulai dan titik hantam (dalam waktu klip yang dinormalkan), diukur dari tangan kanan (paling jauh ke depan untuk tebas/tusuk, paling rendah untuk hantam):

  | Klip | Mulai | Hantam |
  |---|---|---|
  | `Attack01` | 0,25 | 0,53 |
  | `Attack02Start` | 0,55 | 0,90 |
  | `Attack04` | 0 | 0,48 |

  Titik mulai melewatkan bagian awal klip yang diam. Angkanya keputusan builder dan dicek secara visual.
- Transisi Any State → `AttackN` memakai `offset` = titik mulai klip itu.
- Kecepatan putar (`AttackSpeed`) = (hantam − mulai) × panjang klip ÷ ancang-ancang, dibatasi 0,5–3. Dengan begitu tangan atau senjata sampai di titik hantam tepat saat damage terjadi.
- Senjata tanpa ancang-ancang (tidak ada saat ini) memakai cara lama: klip dimuatkan ke dalam durasi serangan.
- Musuh tidak berubah.

### 3.3 Damage di titik hantam
- `PlayerCombat.TryAttack` menunda `Fire` selama `windup` (atau `CastDelay` untuk tongkat), memakai `DelayThenFire` yang sudah ada.
- Arah dihitung ulang saat hantaman (crosshair saat itu).
- Batal kalau player mati atau sedang dodge.
- Cooldown tetap dihitung sejak klik, jadi angka GDD tidak berubah.
- VFX (`PlayerWeaponVisual`) dan suara (`GameSounds`) mendengarkan `AttackExecuted`, jadi otomatis ikut ke titik hantam.

## 4. Pengujian
- **EditMode:**
  - nilai `windup` dan `attackAnimation` per senjata;
  - fungsi murni kecepatan animasi (contoh: pedang (1,0 s, 0,25→0,53, 0,12 s) = 2,33);
  - controller player punya `Attack0..2` dengan klip yang benar dan transisi `offset` sesuai titik mulai.
- **Play mode:**
  - untuk tiap senjata, damage pertama terjadi pada `windup` ±0,02 s;
  - posisi tangan di titik hantam terjadi pada `windup` ±0,04 s;
  - lembar gambar sebelum dan sesudah.
