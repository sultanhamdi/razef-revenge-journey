# Feedback Hit dan Turn-in-Place

- **Tanggal:** 2026-12-01
- **Konteks:** FP (EAS), mekanik player. Nomor 1 dan 3 dari daftar perbaikan sisi player.
- **Status:** disetujui (2026-12-01). Sultan memilih pendekatan A untuk turn-in-place dan menyerahkan detail lainnya ke rekomendasi builder.

## 1. Tujuan dan alasan

1. **Feedback hit.** Dengan kamera di belakang bahu, serangan dari samping atau belakang (terutama Flanker) tidak terlihat. Player harus langsung tahu kapan ia terkena, dari mana arahnya, dan seberapa parah.
2. **Turn-in-place.** Player selalu menghadap arah kamera. Saat diam dan kamera diputar, seluruh badan ikut berputar di tempat dan kakinya meluncur.

**Berhasil kalau:**
- setiap damage > 0 memunculkan penunjuk arah yang benar, kilatan merah, dan getaran kamera singkat;
- HP rendah terasa;
- memutar kamera saat diam tidak membuat kaki meluncur: kaki diam, badan atas mengikuti, lalu kaki melangkah menyusul.

**Gagal walaupun "jalan" kalau:**
- feedback menutupi crosshair atau mengganggu bidikan;
- getaran membuat pusing;
- bidikan atau serangan berubah arah karena turn-in-place;
- feedback muncul untuk damage 0 (saat kebal).

**Bukan bagian dari pekerjaan ini:** animasi berbalik baru, angka damage di layar, opsi getaran di Pengaturan, feedback untuk musuh.

## 2. Pendekatan

**Turn-in-place**

| Pendekatan | Untung | Rugi |
|---|---|---|
| **A. Hanya visual** (dipilih Sultan) | Arah gameplay (bidikan, strafe, serangan) tidak berubah; `AimLook` sudah memutar balik tulang punggung sebesar putaran pinggul, jadi badan atas otomatis menghadap kamera | Langkah menyusul memakai animasi langkah samping yang ada, bukan animasi berbalik khusus |
| B. Badan tidak ikut kamera saat diam | Seperti Skyrim tanpa senjata | Arah strafe, tangan senjata, dan arah busur terikat ke arah badan; banyak yang harus diubah |

**Feedback hit:** hanya ada satu cara yang wajar. Overlay UI di `GameUI`, ditambah getaran pada `CameraFollow`, dipicu oleh `Health.Damaged`.

## 3. Desain

### 3.1 Feedback hit (`HitFeedbackView` di GameUI, `CameraFollow.Shake`)
- **Penunjuk arah:** belah ketupat merah (sprite `diamond` tema) di lingkaran berjari-jari ±70 px di sekitar crosshair, menunjuk ke arah sumber damage relatif terhadap arah kamera: atas = depan, bawah = belakang. Memudar dalam 0,8 detik. Ada 4 slot sekaligus, dan serangan dari arah yang hampir sama (±20°) memakai slot yang sama. Kalau sumbernya tepat di posisi player, penunjuk tidak ditampilkan.
- **Kilatan:** vignette merah (`vignetteRed`) dengan alpha sesuai besar damage, `clamp01(dealt / (MaxHP × 0,2))` × 0,6, lalu memudar dalam 0,4 detik.
- **HP rendah:** di bawah 30% HP, vignette berdenyut pelan (±1 Hz) dengan alpha dasar 0,15–0,3. Hilang saat mati, karena layar Game Over mengambil alih.
- **Getaran kamera:** amplitudo 0,05–0,15 m sesuai besar damage, selama 0,2 detik, berkurang linear. Getaran ditambahkan setelah posisi kamera dihitung, jadi tidak mengubah sphere cast dinding. Saat game di-pause, getaran ikut berhenti (memakai scaled time).
- **Hanya untuk damage > 0.** Damage 0 (kebal) tidak memunculkan apa-apa.
- Semua timer memakai scaled time, jadi feedback beku saat pause.

### 3.2 Turn-in-place (`TurnInPlace` di model player)
- Arah root player tetap mengikuti kamera (tidak berubah). Yang diputar hanya `Model` (child yang memegang Animator), dengan selisih yaw `offset` terhadap root.
- **Saat diam** (kecepatan horizontal < 0,5 m/s, di lantai, tidak dodge): arah model di dunia ditahan, jadi `offset` bertambah saat kamera berputar.
  - Kalau `|offset|` > **60°**, model melangkah menyusul dengan kecepatan **300°/s** sampai `|offset|` < 5°. Selama menyusul, kaki memainkan langkah samping ke arah putaran (MoveX ±0,6, MoveRate 0,6).
  - `|offset|` dibatasi **120°**.
- **Saat bergerak, di udara, atau dodge:** `offset` kembali ke 0 dengan cepat (720°/s), karena kaki mengikuti arah gerak.
- `AimLook` sudah memutar balik tulang punggung sebesar putaran pinggul relatif ke root, jadi dada dan senjata tetap menghadap crosshair walaupun model tertinggal.
- Teleport dan mati: `offset` direset ke 0.

## 4. Pengujian
- **EditMode:**
  - fungsi murni arah penunjuk (sudut layar dari posisi player, sumber, dan yaw kamera);
  - intensitas dari damage;
  - langkah `offset` turn-in-place (tahan saat diam, menyusul setelah 60°, batas 120°, kembali saat bergerak);
  - struktur GameUI (`HitFeedbackView` ada dan terhubung);
  - player prefab punya `TurnInPlace`.
- **Play mode:** damage dari depan, kanan, dan belakang menghasilkan penunjuk di atas, kanan, dan bawah; kamera bergetar; vignette muncul. Memutar kamera 90° saat diam: kaki menyusul dan kaki yang menapak tidak meluncur.
