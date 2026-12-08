# VFX Senjata untuk Kamera Over-the-Shoulder

- **Tanggal:** 2026-12-08
- **Konteks:** FP (EAS), langkah 3 audit senjata. Langkah 1 (shader, ukuran) dan langkah 2 (animasi per senjata, damage di titik hantam) sudah selesai.
- **Status:** disetujui Sultan (2026-12-08, pendekatan B, "lanjut kerjain").

## 1. Tujuan dan alasan

VFX serangan dibuat untuk kamera top-down: diletakkan di sekitar badan dan menghadap ke atas. Dari belakang bahu (gambar `Temp/Captures/s3_before.png`):
- **Palu:** piringan AttackFlash selebar ruangan, lalu ledakan bintang kuning di kaki player yang menutupi setengah layar.
- **Pedang:** sabit mendatar melingkari pinggang, ditambah kipas AttackFlash di lantai.
- **Tombak:** sinar tusukan tertutup badan player.
- **Tinju:** cakar hampir tidak terlihat. Yang tampak hanya kipas AttackFlash.

**Berhasil kalau:** setiap ayunan terlihat jelas dari belakang bahu dan mengikuti gerak animasi, dan tidak ada efek yang menutupi crosshair atau sebagian besar layar.

**Gagal walaupun "jalan" kalau:**
- efek menutupi musuh atau crosshair;
- jejak muncul di saat yang salah (saat diam, saat ancang-ancang mundur, atau setelah serangan batal karena dodge);
- area serangan palu tidak lagi terbaca.

**Bukan bagian dari pekerjaan ini:** konfirmasi kena (langkah 4), busur dan tongkat (langkah 5 dan tidak bermasalah), VFX musuh.

## 2. Pendekatan (dipilih Sultan: B)

| Pendekatan | Untung | Rugi |
|---|---|---|
| A. Atur ulang VFX yang ada (putar, geser, perkecil) | Cepat | Efek berupa gambar diam, tidak mengikuti ayunan |
| **B. Jejak senjata + percikan di titik kena** (dipilih) | Selalu cocok dengan animasi dari sudut mana pun | Lebih banyak kerja; sabit vendor pedang tidak dipakai |

## 3. Desain

### 3.1 AttackFlash dihapus
`AttackFlash` (bentuk transparan 0,1 s di lantai) adalah penanda greybox. Panggilannya di `PlayerCombat.Fire`, field `flashMaterial`, kelasnya, dan materialnya dihapus.

### 3.2 Jejak senjata (`WeaponTrail`)
- Setiap model senjata melee (Tinju kedua tangan, Pedang, pedang kedua Dual Wield, Tombak, Palu) mendapat child `TrailTip` di ujungnya. Ujung dihitung dari bounds mesh senjata di ruang mesh itu sendiri (senjata diputar di tangan): ujung sumbu terpanjang yang terjauh dari pegangan.
- `TrailTip` memegang `TrailRenderer`: umur 0,2 s, lebar 0,25 m mengecil ke 0, menghadap kamera, material URP tanpa tekstur dengan alpha blend (supaya terlihat di lantai terang), warna senjata (atau warna buff terakhir, sama seperti tint VFX), alpha 0,9 → 0.
- Jejak hanya menyala selama ayunan: dari 40% ancang-ancang sampai 0,08 s setelah hantaman. Bagian awal ancang-ancang (tangan ditarik ke belakang) tidak meninggalkan jejak. [Asumsi]
- Dipicu oleh `AttackStarted`. Jejak dimatikan kalau player dodge atau mati sebelum hantaman (serangannya batal).
- Tangan kiri tinju dan pedang kedua hanya menyala untuk Tinju dan Dual Wield.
- Waktu memakai scaled time: jejak membeku saat pause.
- Palu juga mendapat jejak di kepala palu (keputusan builder: ayunan ke bawah terlihat jelas dan murah).

### 3.3 Pedang dan Tinju
Sabit `VFX_SwordSlash_Clean` dan cakar `VFX_ClawSwipe` tidak dipakai lagi (`attackVfxPrefab` kosong). Jejak dari 3.2 menggantikannya. Percikan di titik kena sudah ada (`hitVfxPrefab`, dipasang `WeaponAttackExecutor` di musuh yang terkena). Prefab VFX lama dibiarkan di project.

### 3.4 Palu
- Ledakan tanah (`CFXR2 Ground Hit`) muncul di titik kepala palu menyentuh lantai, bukan di kaki player, dengan skala tetap 0,8 (sebelumnya 2,0–4,0 mengikuti radius). [Asumsi]
- Area serangan ditunjukkan cincin tipis di lantai (`GroundRing`, LineRenderer) dengan jari-jari = radius AoE (3,5 m, atau 7 m dengan Earthquake), lebar 0,06 m, warna seperti jejak, memudar dalam 0,3 s (scaled time).

### 3.5 Tombak
Sinar tusukan muncul dari ujung tombak saat hantaman (tidak lagi dari tengah badan). Panjangnya tetap sampai batas Range: skala panjang = (Range − jarak ujung ke depan) ÷ 4,5, minimal 0,2.

## 4. Pengujian
- **EditMode:** fungsi titik ujung dari bounds, jendela nyala jejak, titik cincin; data (Pedang/Tinju tanpa `attackVfxPrefab`, Tombak/Palu tetap punya); player prefab punya material jejak URP; `AttackFlash` tidak ada lagi; skala ledakan palu ≤ 1 dan jari-jari cincin = AoE.
- **Play mode:** tiap senjata melee, jejak menyala hanya di jendelanya, dan dodge di tengah ancang-ancang mematikannya. Lembar gambar sebelum dan sesudah dari kamera player.
