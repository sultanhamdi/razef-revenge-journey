# Konfirmasi Kena (Hit Confirmation)

- **Tanggal:** 2026-12-08
- **Konteks:** FP (EAS), langkah 4 audit senjata. Langkah 1–3 (shader dan ukuran, animasi per senjata, jejak ayunan) sudah selesai.
- **Status:** disetujui Sultan (2026-12-08, pendekatan B, "lanjut kerjain").

## 1. Tujuan dan alasan

Saat serangan player mengenai musuh, sekarang hanya ada percikan VFX, suara `enemyHit`, dan animasi Hit musuh. Busur dan tongkat yang kena dari jauh hampir tidak terasa, animasi Hit sering tertutup animasi serangan musuh, pukulan palu terasa seringan tinju, dan kena yang membunuh tidak dibedakan.

**Berhasil kalau:** setiap kena langsung terbaca di crosshair dan di badan musuh, kena yang membunuh terlihat berbeda, dan pukulan melee (terutama palu) terasa berat.

**Gagal walaupun "jalan" kalau:**
- hit-stop mengubah `Time.timeScale` (bentrok dengan `ModalStack`) atau menggeser waktu hantaman/cooldown berikutnya;
- kedipan musuh mematikan atau menimpa telegraph (cahaya sebelum menyerang);
- tanda di crosshair tetap terlihat saat pause atau menutupi crosshair;
- animasi tetap beku setelah musuh mati, player mati, atau scene berganti.

**Bukan bagian dari pekerjaan ini:** angka damage melayang (pendekatan C), animasi busur (langkah 5), feedback saat player terkena (sudah ada, spec 2026-12-01).

## 2. Pendekatan (dipilih Sultan: B)

| Pendekatan | Isi |
|---|---|
| A. Ringan | Tanda di crosshair + musuh berkedip |
| **B. A + hit-stop lokal** (dipilih) | A + animasi player dan musuh yang kena berhenti sebentar (melee saja), palu menambah getar kamera |
| C. B + angka damage | B + angka melayang (ditolak: layar ramai, gaya arcade) |

## 3. Desain

### 3.1 Sinyal kena (`PlayerCombat.HitLanded`)
- `AttackRequest.OnDamageDealt` dan `ProjectileSpec.OnDamageDealt` menjadi `Action<Health, float>`: target dan damage yang benar-benar masuk.
- `PlayerCombat` menaikkan event baru `HitLanded(HitInfo)`: target, damage, `Killed` (target mati karena kena ini), dan senjata saat serangan ditembakkan (panah yang masih terbang setelah ganti senjata tetap memakai senjatanya sendiri). Event lama `DamageDealt(float)` tetap ada (suara, lifesteal).

### 3.2 Tanda di crosshair (`HitMarkerView`)
- Empat garis tipis diagonal (bentuk X) di sekitar crosshair, anak dari objek crosshair, jadi ikut tersembunyi saat pause. [Asumsi]
- Kena biasa: warna krem terang (`menuOn`), hilang dalam 0,2 s. Kena yang membunuh: merah (`danger`), skala 1,4, hilang dalam 0,4 s. Memudar linear, scaled time. [Asumsi]
- Tiap garis punya tepi gelap (`Outline`, hitam 60%, ikut memudar). Ditambahkan setelah cek Play mode: tanpa tepi, tanda krem hampir hilang di atas musuh yang sedang berkedip putih.
- Kena berikutnya memulai ulang tanda. Kill tidak tertimpa kena biasa di frame yang sama.

### 3.3 Musuh berkedip
- `EnemyAttack` (yang sudah memegang emission tubuh untuk telegraph) juga berkedip putih saat `Health.Damaged` dengan damage > 0: emission putih penuh lalu memudar ke warna telegraph saat itu (aktif atau hitam) dalam 0,1 s, scaled time. [Asumsi]
- Warna = `Color.Lerp(telegraph ? Telegraph : hitam, putih, sisaKedip)`, jadi telegraph yang sedang aktif tetap terlihat setelah kedipan.
- Berlaku untuk semua sumber damage ke musuh (praktis hanya serangan player).
- Kena yang membunuh tidak berkedip: `EnemyBrain` melepas model sebagai mayat dan menghancurkan root di panggilan yang sama, jadi kedipan yang tersisa akan membuat mayat putih selamanya (ditemukan saat self-review). Tanda kill merah di crosshair yang membawa kena itu.

### 3.4 Hit-stop lokal (`HitStop`)
- Komponen di player (ditambahkan `PlayerCombat` saat Awake bila belum ada). Saat melee kena, `Animator.speed` model player dan model setiap musuh yang kena di ayunan itu menjadi 0, lalu kembali 1 setelah durasi hit-stop (scaled time). `Time.timeScale` tidak disentuh.
- Begitu game berhenti (`timeScale` 0: pause, pilihan, layar akhir), semua animator langsung dilepas. Saat pause, animator biasa toh diam; tanpa ini, layar Game Over atau kemenangan tepat setelah kena membuat animasi mati (unscaled) di baliknya beku selamanya (ditemukan saat self-review).
- Durasi per senjata, field baru `WeaponDefinition.hitStop`: Tinju 0,03 s, Pedang 0,05 s, Tombak 0,05 s, Palu 0,09 s, Busur dan Tongkat 0. [Asumsi]
- Beberapa musuh dalam satu ayunan: hit-stop tidak menumpuk, durasi = yang terpanjang.
- Hanya animasi yang berhenti. Damage, cooldown, gerak, dan jendela jejak ayunan tetap memakai waktu biasa, jadi waktu hantaman berikutnya tidak bergeser.
- Semua animator dikembalikan saat komponen dimatikan atau dihancurkan. Animator yang sudah hilang (mayat dihapus) dilewati.

### 3.5 Getar kamera palu
- Field baru `WeaponDefinition.hitShake`: Palu 0,08 m selama 0,15 s saat kena (sekali per ayunan, lewat `CameraFollow.Shake`). Senjata lain 0. [Asumsi]

## 4. Pengujian
- **EditMode:** `HitLanded` membawa target dan `Killed` (melee lewat `WeaponAttackExecutor.Execute` dengan collider nyata); `HitStop` membekukan dan mengembalikan animator, tidak menumpuk, melewati animator yang hilang; warna kedip musuh (penuh, memudar ke telegraph); data `hitStop`/`hitShake` per senjata; umur dan warna tanda crosshair; GameUI prefab punya `HitMarkerView` di bawah crosshair.
- **Play mode:** pukul training dummy/musuh dengan tiap senjata melee dan busur: tanda muncul, kill merah, musuh berkedip, animator player beku selama hit-stop lalu jalan lagi; gambar dari kamera player.
