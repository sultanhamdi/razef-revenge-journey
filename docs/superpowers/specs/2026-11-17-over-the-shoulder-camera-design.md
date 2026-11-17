# Kamera Over-the-Shoulder (Gaya Skyrim)

- **Tanggal:** 2026-11-17
- **Konteks:** langkah pertama Final Project (EAS) Gim Cerdas. Game tetap *Razef's Revenge Journey*, tapi POV diubah dari top-down miring menjadi kamera di belakang bahu player.
- **Status:** disetujui dan sudah diimplementasikan (2026-11-17). Perbedaan dari desain ini dicatat di dokumen desain §1 (kamera bergeser ke bahu dulu baru mundur; crosshair 20 px gelap dengan inti emas 12 px; teks Cara Main "Putar kamera & bidik").

## 1. Tujuan dan alasan

Konsep FP mengubah POV supaya pertarungan terasa lebih dekat dan taktis, dan menyiapkan dungeon yang beratap (FP: "bagian atas ditutup"), di mana kamera top-down tidak lagi bisa dipakai. Kamera mengikuti gaya Skyrim: player selalu menghadap arah kamera, dan serangan mengarah ke crosshair di tengah layar.

**Berhasil kalau:**
- Semua senjata bisa dipakai dengan nyaman: senjata melee mengenai musuh di depan crosshair, dan Panah, Tongkat, Tombak bisa dibidik dengan tepat.
- Kamera tidak menembus dinding dan tidak membuat pusing (tidak bergetar, tidak tersentak).
- Menu (jeda, MathGate, layar akhir) tetap bisa dipakai dengan mouse seperti sebelumnya.
- Seluruh loop (Safe Room → Level 6 → Victory/Game Over) tetap jalan.

**Gagal walaupun "jalan" kalau:**
- Kursor terkunci saat menu terbuka, atau tetap terlihat dan bebas saat bermain.
- Kamera menembus dinding dan memperlihatkan bagian luar ruangan.
- Serangan pergi ke arah yang berbeda dari crosshair.

**Bukan bagian dari pekerjaan ini:** lock-on ke musuh, atap ruangan, layout dungeon baru, sprint/lompat, perubahan AI musuh, kamera orang pertama.

## 2. Pendekatan yang dipertimbangkan

| Pendekatan | Untung | Rugi |
|---|---|---|
| **A. Gaya Skyrim** (dipilih): player menghadap arah kamera, WASD relatif ke kamera, serangan ke crosshair | Bidikan tepat untuk 5 senjata; memakai animasi strafe wizard yang sudah ada; "di belakang player" = di luar layar, jadi backstab Flanker terasa | Terasa lebih seperti shooter daripada game soulslike |
| B. Gaya Elden Ring: player menghadap arah gerak, kamera bebas, lock-on ke musuh | Lebih terasa sebagai game aksi melee | Senjata jarak jauh sulit dibidik tanpa lock-on; perlu sistem pilih target; kerja lebih banyak |
| C. Hybrid: menghadap arah gerak, berbalik ke arah kamera saat menyerang | Bebas berjalan sambil melihat sekeliling | Arah hadap berubah-ubah, sehingga backstab Flanker sulit dibaca pemain |

**Dipilih: A** (keputusan user, 2026-11-17). Lock-on bisa ditambahkan nanti di atas A.

## 3. Desain

### 3.1 Kamera

`CameraFollow` diubah menjadi kamera orbit di belakang bahu. Nama kelas dan API yang dipakai GameManager (`target`, `zoom`, `SnapToTarget()`) tetap, supaya perubahannya kecil. *(keputusan builder)*

| Parameter | Nilai | Catatan |
|---|---|---|
| Titik pivot | posisi player + 1,6 m ke atas | kira-kira tinggi bahu wizard |
| Offset bahu | 0,6 m ke kanan | player terlihat di kiri tengah, crosshair tidak tertutup badan |
| Jarak | 4,5 m di belakang pivot | dikali `LevelRoot.cameraZoom` (Level 6 tetap 1,25×, karena naga setinggi ±4,9 m) |
| Pitch | −35° (melihat ke atas) sampai 60° (melihat ke bawah), awal 15° | |
| FOV | 60° | sama seperti sekarang |

Semua angka di atas **[Asumsi]** dan bisa disetel dari Inspector.

- **Input:** aksi `Player/Look` yang sudah ada (mouse delta, right stick gamepad) memutar yaw dan pitch. Sensitivitas diatur dari Pengaturan (3.6).
  - Pada sensitivitas 1×: mouse 0,1° per piksel; right stick 180°/detik untuk yaw dan 120°/detik untuk pitch **[Asumsi]**.
  - Sumbu Y mouse tidak dibalik: mouse ke atas berarti melihat ke atas.
- **Waktu:** kamera hanya berputar saat tidak ada modal yang terbuka (ModalStack). Saat game di-pause, kamera diam.
- **Tabrakan dengan dinding:** SphereCast (radius 0,25 m) dari pivot ke posisi kamera yang diinginkan, terhadap semua layer kecuali Player, Enemy, dan Projectile. Kalau mengenai sesuatu, kamera maju sampai 0,2 m sebelum titik tabrakan (minimal 0,6 m dari pivot). Kamera maju seketika dan mundur pelan (±0,15 s), supaya tidak tersentak dan tidak menembus dinding.
- **OcclusionFader tetap dipakai.** Dengan kamera yang menghindari dinding, fader hanya menangani prop kecil (lilin, tong) yang masih berada di antara kamera dan player.
- **Saat level dimuat** (`SnapToTarget`): yaw disamakan dengan arah hadap spawn player (menghadap utara), pitch kembali ke 15°.

### 3.2 Gerak dan arah hadap player

- Player **selalu menghadap yaw kamera**. Rotasinya langsung, tanpa jeda, karena kamera sendiri sudah dihaluskan.
- **WASD relatif ke kamera:** W = maju ke arah pandang kamera (di bidang datar), S = mundur, A/D = geser ke samping.
- **Dodge** (Space): ke arah input gerak relatif kamera. Tanpa input, dodge ke depan (sama seperti sekarang). Jarak, durasi, kebal, dan cooldown tidak berubah.
- Knockback naga tidak berubah (arahnya di dunia, bukan relatif kamera).

### 3.3 Membidik dan menyerang

- **Crosshair di tengah layar.** Setiap frame, ray dari tengah layar menentukan `AimPoint`:
  - kena collider (layer apa pun kecuali Player dan Projectile, trigger diabaikan) dalam 100 m → titik kena;
  - tidak kena apa pun → titik 100 m di sepanjang ray.
- **Arah serangan** = arah datar dari player ke `AimPoint` (y diabaikan, seperti sekarang). Karena kamera di samping bahu, arah ini dihitung dari titik kena, bukan dari arah kamera, supaya serangan tepat mengenai yang ada di bawah crosshair.
- **Kalau `AimPoint` terlalu dekat** (< 1,5 m datar dari player, misalnya kamera melihat lantai tepat di depan kaki), arah serangan = arah depan kamera di bidang datar.
- Proyektil tetap terbang datar di ketinggian 1,2 m. Tidak ada bidikan naik-turun **[Asumsi]**, karena semua musuh berdiri di lantai yang sama, dan hitbox naga cukup tinggi.
- `PlayerController.AimPoint` tetap jadi sumber arah untuk `PlayerCombat` dan `PlayerWeaponVisual`, jadi kode serangan dan VFX tidak perlu diubah.
- Aksi `Player/Aim` (posisi kursor) tidak dipakai lagi oleh player, tapi tetap ada di file input.

### 3.4 Animasi player

Controller player diubah dari blend 1D (diam → jalan → lari berdasarkan kecepatan) menjadi **blend 2D berdasarkan kecepatan lokal** (parameter baru `MoveX`, `MoveZ`):

| Arah | Klip |
|---|---|
| Diam | `Idle01` |
| Maju | `BattleRunForward` |
| Mundur | `BattleWalkBack` |
| Kiri / kanan | `BattleWalkLeft` / `BattleWalkRight` |

Kecepatan putar klip disesuaikan supaya kaki tidak terlihat meluncur (*keputusan builder*). Musuh tetap memakai blend 1D seperti sekarang. Parameter `Speed` tetap ada.

### 3.5 Kursor

- **Saat bermain:** kursor dikunci di tengah dan disembunyikan.
- **Saat modal terbuka** (jeda, MathGate / pilih senjata, Game Over, Victory): kursor dilepas dan terlihat. Begitu modal terakhir ditutup, kursor dikunci lagi.
- **Main menu:** kursor selalu bebas.
- Diatur oleh satu komponen kecil yang mendengar `ModalStack.PausedChanged`, dan dipasang di GameUI.
- **WebGL:** browser hanya mengizinkan kunci kursor setelah pemain mengklik layar. Klik pertama di game mengunci kursor. Klik itu tidak boleh dihitung sebagai serangan.

### 3.6 UI

- **Crosshair:** belah ketupat kecil emas (gaya "Lab Alkemis Malam") di tengah layar, dibuat oleh `UIBuilder`. Disembunyikan saat modal terbuka.
- **Pengaturan:** baris baru **Sensitivitas Kamera** / **Camera Sensitivity** (slider 0–100%, default 50% = sensitivitas dasar; 0% = 0,25×, 100% = 2×). Disimpan di PlayerPrefs (`razef.lookSensitivity`). Tidak ada opsi balik sumbu Y *(keputusan builder, bisa ditambah nanti)*.
- **Cara Main:** baris kontrol diperbarui di kedua bahasa. "Mouse: membidik" menjadi "Mouse: putar kamera dan membidik", dan WASD dijelaskan bergerak relatif ke kamera.
- Semua teks baru masuk `StringsId` dan `StringsEn`, tanpa em-dash.

### 3.7 AI musuh

Tidak ada kode AI yang berubah. Snapshot player memakai `transform.forward`, yang sekarang sama dengan arah kamera. Akibatnya, Flanker yang mencari posisi 90–180° dari arah hadap player sekarang mencari posisi **di luar layar**. Ini dicatat di dokumen desain sebagai efek yang disengaja.

### 3.8 Dokumentasi

`docs/razef-design.md` diperbarui: §1 (Kontrol & Kamera), §7 (catatan Flanker), §8 (crosshair, Pengaturan), §14 (Cara main), dan Riwayat. CLAUDE.md diperbarui untuk kamera dan kursor.

## 4. Batasan

- Input hanya lewat `InputSystem.actions`. Snippet RunCommand yang menyentuh tipe Input System memakai reflection.
- Domain reload mati saat masuk Play: semua static (misalnya sensitivitas kamera) di-reset di `SubsystemRegistration`.
- Pause hanya lewat ModalStack. Kursor mengikuti ModalStack, bukan `Time.timeScale`.
- Build Windows di `Builds/Windows` di-commit, jadi dibangun ulang setelah perubahan ini selesai.
- Prefab level tidak dibangun ulang (`Razef/Build/Levels` akan menimpa dekorasi tim yang ada langsung di `Level_X.prefab`).

## 5. Tes

- **Logika murni** (kelas statis tanpa MonoBehaviour):
  - arah gerak relatif kamera;
  - arah serangan dari `AimPoint` dan fallback saat terlalu dekat;
  - clamp pitch;
  - jarak kamera setelah tabrakan (maju seketika, mundur pelan, batas minimal);
  - pemetaan slider sensitivitas 0/50/100% → 0,25×/1×/2×.
- **Kursor:** buka/tutup modal → status kunci berubah, termasuk dua modal bertumpuk.
- **Prefab:**
  - HUD punya crosshair;
  - Pengaturan punya baris sensitivitas;
  - controller player punya parameter `MoveX`/`MoveZ` dan 5 klip blend;
  - kamera di scene Game memakai pengaturan baru.
- **Localization:** key baru ada di kedua tabel (tes yang sudah ada).
- **Pengecekan Play:** Safe Room → Level 1 (melee dan Panah) → Level 6. Ambil screenshot dari sudut kamera baru, dan dengan kamera menempel ke dinding.

## 6. Diserahkan ke builder

- Struktur kelas baru (misalnya `CameraMath`, `CursorLock`) dan pembagian file.
- Kehalusan gerak kamera (nilai smoothing), selama tidak bergetar.
- Thresholds blend tree dan kecepatan klip strafe.
- Posisi dan ukuran tepat crosshair.
