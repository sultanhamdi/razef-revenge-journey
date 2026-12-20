# Razef's Revenge Journey — Dokumen Desain Prototype

Dokumen ini mencatat **semua keputusan desain dan detail implementasi** prototype. Sumber utamanya adalah [GDD](gdd-razef-revenge-journey.md). Judul di GDD ("Isaac's Equation: Dungeon Gate") hanya judul sementara. Semua yang **tidak ada di GDD** dan diputuskan saat diskusi ditandai **[Asumsi]**.

- **Status:** prototype selesai — game dimulai dari `Assets/_Game/Scenes/MainMenu.unity`, lalu full loop di `Game.unity` (lihat §14 Cara main & debug, §15 Cara build & tes). UI sudah memakai gaya final "Lab Alkemis Malam" (§8).
- **Engine:** Unity 6000.6.10f1 (seluruh tim, sejak 2026-12-01), URP, Input System baru
- **Target:** PC (Windows) dan WebGL
- **Scope prototype:** full loop (Safe Room + 5 level, 5 senjata + tangan kosong, 15 buff, 3 tipe musuh, MathGate, AI Debug Mode). Karakter memakai model beranimasi (§17), dan level dihias art dungeon. Tidak ada primitive yang terlihat (§10).

---

## 1. Kontrol & Kamera

| Input | Aksi |
|---|---|
| WASD | Bergerak relatif kamera (W = ke arah pandang kamera, A/D = geser ke samping, S = mundur) |
| Mouse | Memutar kamera dan membidik (serangan mengarah ke crosshair di tengah layar) |
| Klik kanan (tahan, gamepad LT) | Panah dan Tongkat: mode bidik, kamera zoom ke bahu. Pedang, Tombak, Palu, Tinju: **block** [2026-12-11] |
| Klik kiri | Menyerang. Panah dan Palu: **tahan untuk mengisi tenaga, lepas untuk menyerang** [2026-12-12]. Pedang dan Tinju: klik beruntun = kombo 3 hit. Tombak: klik saat dodge = terjangan (§4) |
| Shift (gamepad B) | **Dodge/dash** [Asumsi] |
| Space (gamepad A) | **Loncat** [Asumsi] |
| E | Interaksi dengan Altar |
| Q (gamepad RB) | **Tukar senjata** dengan senjata cadangan [2026-12-09] |
| 1–4 / klik | Memilih kartu di panel MathGate (←/→ + Enter juga bisa, ↓ ke tombol Tetap Tangan Kosong) |
| F1 | Toggle AI Debug Mode |
| Tab (gamepad View) | Inventory: lihat dua slot senjata dan menukarnya. Tab atau Esc menutup |
| Esc | Jeda (pause). Di sub-halaman pause: kembali ke halaman utama pause |
| W/S, panah, Enter, mouse | Navigasi semua menu (main menu, pause, layar akhir) |

- **Dodge** [Asumsi]: dash sejauh 4 unit dalam 0,2 detik. Player kebal selama dash (i-frame). Cooldown 1 detik. Jarak dash tidak dipengaruhi Move Speed. Sejak 2026-12-01 tombolnya **Shift** (dulu Space). Di lantai, player terangkat ±0,1 m dengan pose kaki terangkat (`JumpUp` wizard) lalu mendarat tepat saat dash selesai, jadi kakinya tidak lagi terlihat meluncur ([spec](superpowers/specs/2026-11-19-loncat-dan-dodge-design.md)). **Dodge di udara (air dash)** [Asumsi]: sekali per loncatan, dash 4 m yang sama dengan ketinggian ditahan selama 0,2 detik, lalu jatuh lagi. Cooldown 1 detik dipakai bersama.
- **Loncat** [Asumsi, ide tim untuk maze trap]: Space. Tinggi puncak 1,0 m, gravitasi 19 m/s², ±0,65 detik di udara, jadi saat berlari 5 m/s lompatannya ±3,2 m (Palu ±2,6 m; Tombak + Phalanx ±1,85 m). Tidak bisa loncat saat dodge. **Double jump** [Asumsi]: satu loncatan tambahan di udara setinggi 0,8 m (kecepatan naik diatur ulang), jadi tinggi maksimum ±1,8 m. Melangkah keluar tepi lalu menekan Space setelah coyote time memakai loncatan udara ini. Semua kesempatan (loncat udara, air dash) pulih saat mendarat. Arah di udara bisa dikendalikan penuh. *Coyote time* dan *jump buffer* 0,1 detik. Menyerang di udara boleh.
  - Sejak loncat, player memakai **gravitasi sungguhan** dan berdiri di collider apa pun di bawahnya (dulu dikunci di tinggi lantai). Kepala yang menabrak atap langsung menghentikan naiknya. Jatuh lebih dari 8 m di bawah posisi aman terakhir mengembalikan player ke posisi itu tanpa damage (event `FellOut`).
  - **Untuk pembuat trap:** `PlayerController.IsGrounded`/`IsAirborne`/`AirTime` dan event `Jumped`/`Landed`. `DungeonTrap.Hits(kind, grounded)`: hanya **TrapDoor** (jebakan lantai) yang tidak melukai player di udara. Spikes, Swing, Spear, dan Blade menyerang setinggi badan, jadi loncat tidak menghindarinya. Player yang masih di udara bisa tetap kena kalau mendarat di dalam TrapDoor yang masih aktif. Jarak terjauh di udara kini ±10 m (loncat, double jump, lalu air dash 4 m), tinggi ±1,8 m. Trigger TrapDoor selebar 2,8 m. `AirTime` berisi lama di udara yang sebenarnya (detik).
- **Feedback saat terkena serangan** (2026-12-01, [spec](superpowers/specs/2026-12-01-feedback-hit-dan-turn-in-place-design.md)) [Asumsi]:
  - Belah ketupat merah di lingkaran 70 px sekitar crosshair menunjuk arah datangnya serangan relatif ke kamera (atas = depan, bawah = belakang), lalu memudar dalam 0,8 detik. Ada 4 slot, dan serangan dari arah yang hampir sama (±20°) memakai slot yang sama.
  - Tepi layar berkilat merah (`vignetteRed`, alpha = min(1, damage ÷ 20% HP maks) × 0,6, memudar dalam 0,4 detik), dan kamera bergetar 0,05–0,15 m selama 0,2 detik.
  - Di bawah 30% HP, tepi layar berdenyut merah pelan (1 Hz).
  - Hanya untuk damage > 0, jadi tidak muncul saat kebal. Semuanya membeku saat pause.
- **Turn-in-place** (2026-12-01): saat diam, memutar kamera tidak lagi memutar kaki di lantai. Arah gameplay (bidikan, strafe, serangan) tetap mengikuti kamera. Hanya model yang tertinggal (maks 120°), sementara `AimLook` memutar dada ke arah crosshair. Lewat 60°, kaki melangkah ke samping menyusul dengan kecepatan 300°/detik. Begitu bergerak, di udara, atau dodge, model langsung lurus lagi.
- **Bahasa:** Indonesia (default) atau English, dipilih di baris pertama **Pengaturan** (main menu maupun pause). Semua teks pemain ikut berganti saat itu juga, termasuk nama senjata, buff, musuh, dan label stat. Pilihan disimpan di PlayerPrefs (`razef.language`).
- **Kamera (sejak FP/EAS, 2026-11-17): over-the-shoulder gaya Skyrim** ([spec](superpowers/specs/2026-11-17-over-the-shoulder-camera-design.md)). Sebelumnya top-down miring 55°.
  - Kamera berada di belakang bahu kanan player: pivot 1,9 m di atas kaki, geser 0,9 m ke kanan, 4,5 m ke belakang (dikali `LevelRoot.cameraZoom`, jadi Level 6 1,25×). Pitch −35° sampai 60°, awal 15°, FOV 60° **[Asumsi]**.
  - Mouse memutar kamera (0,1° per piksel pada sensitivitas 1×), right stick gamepad 180°/detik (yaw) dan 120°/detik (pitch). Sensitivitas diatur di Pengaturan.
  - Posisi 0,9 m/1,9 m (sebelumnya 0,6 m/1,6 m) dipilih supaya crosshair berada di samping kepala, tidak tertutup bahu kanan dan busur yang dipegang tangan kanan (2026-11-19).
  - **Mode bidik (tahan klik kanan, atau LT di gamepad), hanya dengan Panah atau Tongkat:** kamera mendekat ke bahu (jarak 2,2 m, geser 1,0 m) dan zoom (FOV 60° → 45°), peralihan halus 0,12 detik masuk/keluar. Sensitivitas mouse 0,7× selama membidik. Kecepatan gerak tidak berubah. Mode bidik lepas saat menu terbuka atau player mati. Semua angka **[Asumsi]**, bisa disetel dari Inspector (`CameraFollow`).
  - **Player selalu menghadap arah kamera.** Gerak WASD relatif ke kamera, dengan animasi lari ke 8 arah (blend 2D `MoveX`/`MoveZ`, lihat §17 "Animasi lari player").
  - **Membidik:** ray dari tengah layar (crosshair) mencari collider dalam 100 m. Serangan mengarah datar dari player ke titik itu, jadi tetap tepat walaupun kamera ada di samping bahu. Kalau titiknya lebih dekat dari 1,5 m (misalnya melihat lantai di depan kaki), serangan mengarah ke depan kamera.
  - **Proyektil player (Panah, Tongkat) terbang dalam 3D** dari titik keluarnya (tangan/busur atau ujung tongkat) **lurus ke titik crosshair**, jadi bidikan naik-turun ikut dan proyektil tidak lagi terbang sejajar badan. Kalau titik crosshair lebih dekat dari 1 m atau berada di belakang tangan (melihat lantai di kaki), proyektil terbang searah pandangan kamera. Homing mengejar dada musuh dalam 3D. Belum ada gravitasi (panah tidak melengkung). Proyektil musuh tetap datar.
  - **Tabrakan dengan dinding (diperbarui 2026-12-12):** kamera selalu di bahu kanan dan tidak pernah pindah bahu. Di dekat dinding, bahunya bergeser ke arah player, lalu kamera maju di garis lurus dari player ke posisi kamera (SphereCast radius 0,25 m, berhenti 0,2 m sebelum dinding). Gerak maju dibatasi 20 m/s, jadi halangan mendadak (sudut, pilar) tidak lagi memotong gambar. Setelah halangan hilang, kamera menunggu 0,3 detik, lalu mundur pelan (±0,28 detik), supaya tidak maju-mundur terus saat menyusuri dinding.
  - Hanya dinding dan rintangan tetap (layer **Obstacle**) yang mendorong kamera. Musuh dan perabot yang bisa didorong (punya Rigidbody) diabaikan; `OcclusionFader` menyembunyikan perabot yang menghalangi pandangan dan musuh yang berdiri tepat di depan lensa (1 m). Kamera tidak pernah turun lebih rendah dari 0,3 m di atas kaki player, supaya tidak masuk ke bawah lantai saat melihat ke atas.
  - Catatan: titik spawn setiap level hanya 2–3 m dari dinding selatan, jadi di awal level kamera agak dekat ke player. Akan dibenahi saat dungeon FP dirombak.
  - **Kursor:** terkunci dan tersembunyi saat bermain; bebas saat menu jeda, MathGate, atau layar akhir terbuka (`CursorLock`, mengikuti `ModalStack`). Main menu selalu bebas. Di WebGL, klik pertama hanya mengunci kursor dan tidak ikut menyerang.
  - Kamera hanya berputar saat tidak ada menu terbuka.

---

## 2. Alur Game

```
Safe Room ──(pintu, boleh tanpa memilih senjata)──► Level 1 ──► MathGate ──► Level 2 ──► … ──► Level 5 ──► MathGate ──► Level 6 (boss) ──► Victory
                                                     ▲ HP 0 di mana saja ──► Game Over
```

1. **Safe Room**: Altar menawarkan **3 senjata acak** dari 5. Player menekan E untuk memilih. **Pintu sudah terbuka sejak awal**, jadi player boleh langsung masuk ke Level 1 tanpa memilih dan bermain dengan **Tinju**.
2. **Masuk level**: prefab level dimuat, player dipindah ke titik spawn, NavMesh di-bake, musuh dimunculkan, dan **pintu terkunci**.
3. **Semua musuh mati**: player **di-heal 30% dari Max HP** [Asumsi] (tidak melebihi Max HP), dan **Altar Grimoire** muncul di tengah ruangan.
4. **E di Altar**: game di-pause (`Time.timeScale = 0`) dan panel MathGate tampil. Pilihan player permanen. Setelah memilih, pintu terbuka.
5. **Masuk pintu**: lanjut ke level berikutnya (kembali ke langkah 2).
6. **Level 5 selesai**: MathGate terakhir, dengan Threat "1 Boss". **Level 6** berisi boss naga (§18) [Tambahan, keputusan tim]. **Level 6 selesai**: Victory. Level 1–5 tetap persis sesuai GDD.
7. **HP 0**: Game Over.

HP **terbawa** antar level. Pemulihan HP hanya dari heal 30% per level dan Lifesteal.

---

## 3. Player & Sistem Stat

**Stat dasar** (GDD): HP 100, Damage 10, Move Speed 5,0, Defense 0%.

### 3.1 Aturan perhitungan
- **Damage final** = Dmg senjata yang dipegang. **Base Damage 10 adalah damage Tinju** (tangan kosong).
- **Multiplier** (×0,7, ×2,5, …) dikalikan berurutan, termasuk kalau buff yang sama diambil dua kali (Heavy Blade dua kali = Damage ×1,7×1,7).
- **Defense** dijumlahkan dalam **poin persen** [Asumsi], lalu dibatasi antara **−100% dan 75%**. Contoh: Pedang +10%, lalu Dual Wield −40%, hasilnya −30%.
- **Damage yang diterima** = damage × (1 − Defense). Defense negatif berarti menerima damage lebih besar (Defense −30% → damage ×1,3).
- **Move Speed** = 5,0 × (1 + modifier Move senjata) × multiplier buff.
- **Attack Speed** di GDD adalah *jeda antar serangan* (detik). Jadi ×0,5 = dua kali lebih cepat, ×1,6 = lebih lambat.
- Kalau **Max HP turun** (Bloodthirsty), HP saat ini dipotong supaya tidak melebihi Max HP baru.
- **Lifesteal** = persentase damage yang diberikan dikembalikan sebagai HP. Nilainya dijumlahkan kalau diambil berkali-kali.

### 3.2 Tangan kosong (Tinju) [Asumsi, ide tim]

| | Range | Jeda | Move | Def | Dmg |
|---|---|---|---|---|---|
| Tinju | 1,5 (busur 90°) | 0,4 s | +0% | +0% | 10 |

- Tinju tidak punya buff.
- Selama tangan kosong, MathGate menawarkan **4 senjata acak** ditambah tombol **"Tetap Tangan Kosong"**.
- Setelah memegang senjata, player tidak bisa kembali ke tangan kosong.
- Kalau player menang tanpa pernah memegang senjata, layar Victory menampilkan **"Razef Bare-Hand Run!"**.

---

## 4. Senjata

| Senjata | Range | Jeda | Move | Def | Dmg | Cara menyerang |
|---|---|---|---|---|---|---|
| **Pedang** | 2,5 | 0,5 s | +0% | +10% | 15 | Mengenai semua musuh dalam busur 90° di depan |
| **Panah** | Tak terbatas [Tambahan] | 0,6 s [Tambahan] (GDD 0,3) | +15% | −15% | 18 [Tambahan] (GDD 12), tarikan penuh 36 | Proyektil cepat (35 m/s [Tambahan]) yang terbang sampai mengenai musuh atau dinding |
| **Tombak** | 4,5 | 0,8 s | −5% | +0% | 18 | Menembus semua musuh dalam satu garis (lebar 1 unit [Asumsi]) |
| **Palu** | 3,5 (360°) | 1,5 s | −20% | +20% | 30 | Mengenai semua musuh di sekeliling, dengan knockback (gaya 8 [Asumsi]) |
| **Tongkat** | Tak terbatas [Tambahan] | 1,0 s | +0% | +0% | 25 | Jeda cast 0,2 s, lalu proyektil lambat (12 m/s [Tambahan]) yang meledak dengan radius 2,5 [Asumsi] saat mengenai musuh atau dinding |

Range Palu adalah radius area 360°. Radius ini yang diperbesar oleh buff Earthquake.

**Range Panah dan Tongkat tak terbatas [Tambahan] (2026-12-11, keputusan Sultan).** GDD memberi Range 15 dan 12. Dengan kamera over-the-shoulder, batas itu terasa seperti tembakan yang hilang di udara, jadi kedua proyektil kini terbang sampai mengenai musuh atau dinding. Keduanya dibedakan lewat kecepatan: panah 35 m/s (cepat dan presisi), bola api tongkat 12 m/s (lambat, bisa dihindari, tapi meledak area). Secara teknis Range keduanya `WeaponDefinition.UnlimitedRange` = 200 m, hanya supaya tembakan ke langit tetap hilang. Lantai juga menghentikan proyektil: selain musuh dan dinding (layer Obstacle), proyektil berhenti di permukaan layer Default yang menghadap ke atas (`Projectile.IsGround`, kemiringan di bawah ±53°). Bola api tongkat meledak di titik itu. Sisi tegak prop di layer Default tetap ditembus seperti sebelumnya. Karena kerugian "Range" tidak berarti lagi, kerugian Spread Shot dan Mana Shield dipindah ke Damage dengan angka yang sama (§5.2).

**Tarik busur, block, kombo, tukar senjata (2026-12-11, keputusan Sultan, [spec](superpowers/specs/2026-12-11-tarik-busur-block-kombo-tukar-design.md)).**

- **Tarik busur (Panah).**
  - Tahan klik kiri untuk menarik tali, penuh dalam 0,6 s [Asumsi]. Lepas untuk menembak; panah langsung terbang, tanpa ancang-ancang lagi.
  - Damage = Damage × lerp(1; 2; tarikan) dan kecepatan = 35 × lerp(0,5; 1; tarikan) [Asumsi]. Klik cepat = **18**, tarikan penuh = **36** (keputusan Sultan, 2026-12-12; sebelumnya tarikan penuh = 12 sesuai GDD). Semua buff tetap berlaku.
  - Jeda 0,6 s (GDD 0,3 s) dihitung sejak panah dilepas. Menahan tombol melewati jeda langsung menarik panah berikutnya.
  - DPS klik cepat dan tarikan penuh sama-sama ±30. Dengan jeda 0,3 s, spam klik 18 akan mencapai 60 DPS, tiga kali senjata lain; karena itu jedanya dinaikkan. Tarikan penuh tetap lebih baik untuk menembak dari jauh: panahnya dua kali lebih cepat dan damage-nya masuk sekaligus.
  - Tarikan batal tanpa tembakan saat dodge, tukar senjata, mati, atau membuka pause/MathGate.
  - Tanda di layar: cincin di sekeliling crosshair mengisi searah jarum jam selama tali ditarik (warna kuningan). Saat penuh, cincin berubah emas terang dan membesar sebentar (×1,3 → ×1 dalam 0,15 s) [Asumsi]. Cincin hilang begitu panah dilepas atau tarikan batal (`DrawRing`, `HUDView.UpdateDrawRing`).
  - Untuk AI, jangkauan player dengan Panah atau Tongkat dihitung 15 m (`ComputedStats.ProjectileThreatReach`), supaya Vanguard Bait & Punish tidak berjalan 200 m menjauh.
- **Kombo pedang.**
  - Tebas kanan → tebas kiri → tusukan. Klik berikutnya harus paling lambat 0,6 s setelah jeda serangan habis [Asumsi], kalau terlambat mulai lagi dari hit 1.
  - Hit 1–2 persis GDD (15 damage, busur 90°, jeda 0,5 s).
  - Hit 3: damage ×1,5, knockback 3, ancang-ancang 0,18 s, hit-stop ×1,5 [Asumsi]. Bentuk kenanya tetap busur 90°.
  - Kombo mulai dari awal setelah dodge, tukar senjata, ganti senjata di altar, mati, atau serangan batal.
- **Block (Pedang, Tombak, Palu, Tinju).** Tahan klik kanan / LT. Selama block: tidak bisa menyerang dan jalan ×0,5 [Asumsi]. Dodge menurunkan block.
  - Pukulan dari depan (±60°) [Asumsi] dikurangi 70% [Asumsi], lalu defense berlaku pada sisanya. Ini berlaku untuk melee, proyektil, dan serangan naga.
  - Damage area (kolam api, jebakan) dan backstab Flanker tidak bisa di-block.
  - **Stamina:**
    - Maks 100. Block yang berhasil memakan damage mentah ×1,5 (Vanguard 15 → 22,5) [Asumsi].
    - Isi ulang 25/s setelah 1 s tanpa block yang kena, tidak saat block, dan penuh lagi setiap masuk level [Asumsi].
    - Stamina hanya untuk block; dodge dan serangan tidak memakainya.
  - **Guard break:** kalau stamina tidak cukup, pukulan itu masuk penuh, stamina 0, dan block terkunci 1,5 s [Asumsi].
  - Animasi `DefendStart`/`DefendMaintain`/`DefendHit` (pack Wizard) di layer `UpperBody`. Ada percikan VFX hit senjata dan suara logam (`metalPot`); guard break berbunyi `metalLatch`.
  - Musuh belum bereaksi terhadap block.
- **Tukar senjata (Q / RB).** Senjata baru membesar dari 0 dengan pantulan kecil (1,1 → 1) dalam 0,3 s (`SwapPop`), baris senjata dan cadangan di HUD berkilat putih, dan suara `drawKnife`.

**Ciri khas senjata (2026-12-12, keputusan Sultan, [spec](superpowers/specs/2026-12-12-ciri-khas-senjata-design.md)).** Setiap senjata kini punya satu teknik sendiri, ditulis satu baris di kartu Inventory. Semua angka di bawah [Asumsi].

- **Palu: hantaman bertenaga.** Tahan klik untuk mengangkat palu, penuh dalam 0,8 s (cincin yang sama dengan busur), lepas untuk menghantam dengan ancang-ancang biasa 0,35 s.
  - Klik cepat = hantaman GDD. Penuh: damage ×1,6 (48), radius ×1,3 (4,55 m), knockback ×1,5, hit-stop dan guncangan ×1,5.
  - Knockback dikali dari nilai palunya, jadi dengan Lightweight Alloy tetap 0.
  - DPS hampir sama (20 → ±21). Keuntungannya satu hantaman besar yang lebih luas, bukan damage total.
  - Batal tanpa serangan saat dodge, block, tukar senjata, mati, atau pause.
- **Tombak: terjangan.** Klik **saat dodge** atau paling lambat 0,2 s sesudahnya: player melesat 2,5 m ke arah bidikan sambil menusuk.
  - Damage ×1,5 (27), ancang-ancang 0,16 s, knockback 3, hit-stop ×1,5. Jeda serangan biasa tetap berlaku.
  - Terjangan tidak kebal; hanya dodge-nya yang kebal.
  - Tombol yang sudah ditahan sejak sebelum dodge tetap menghasilkan tusukan biasa.
- **Tongkat: lingkaran ledakan.** Selama membidik (klik kanan), lingkaran di lantai menunjukkan tempat dan radius ledakan bola api. Hijau = kosong, emas = ada musuh di dalamnya. Lingkaran hilang kalau bola api tidak akan mengenai apa pun atau meledak terlalu tinggi dari lantai.
- **Tinju: pukulan beruntun.** Dua pukulan cepat (jeda 0,3 s), lalu pukulan ketiga yang lebih berat (jeda 0,6 s, knockback 2) dan membuat musuh **limbung** 0,5 s.
  - Musuh yang limbung berhenti, badannya goyah, serangannya batal, dan token serangannya dilepas untuk temannya. Sesudahnya kebal limbung 2 s, jadi tidak bisa dikunci terus. Naga tidak bisa limbung.
  - Tiga jeda itu tetap berjumlah 3 × 0,4 s, jadi DPS tetap 25 seperti GDD.
- **Pedang** sudah punya kombo 3 hit, **Panah** tarikan busur (di atas).

**Ancang-ancang serangan [Asumsi] (2026-12-06, [spec](superpowers/specs/2026-12-06-animasi-serangan-per-senjata-design.md)).** Damage, VFX, dan suara tidak lagi muncul saat klik, tapi saat tangan atau senjata sampai di sasaran (`WeaponDefinition.windup`): Tinju 0,10 s, Pedang 0,12 s, Tombak 0,20 s, Palu 0,35 s, Panah 0,10 s. Tongkat memakai jeda cast 0,2 s dari GDD sebagai ancang-ancangnya. Jeda serangan tetap dihitung sejak klik, jadi angka GDD tidak berubah. Arah serangan diambil dari crosshair saat hantaman. Serangan batal kalau player mati saat hantaman atau melakukan dodge kapan saja selama ancang-ancang (juga dodge yang sudah selesai sebelum hantaman). Saat game di-pause, hantaman ikut menunggu. Ancang-ancang selalu lebih pendek dari jeda serangan, juga dengan buff Dual Wield (0,25 s) dan Lightning Thrust (0,24 s).

---

## 5. MathGate

### 5.1 Isi pilihan
| Situasi | Opsi yang ditawarkan |
|---|---|
| Safe Room | 3 senjata acak dari 5 + tombol "Tetap Tangan Kosong" (membuka Altar tidak lagi memaksa player mengambil senjata) |
| MathGate, memegang senjata | **2 senjata lain** (acak, bukan senjata saat ini) + **2 buff** acak milik senjata saat ini |
| MathGate, tangan kosong | 4 senjata acak + tombol "Tetap Tangan Kosong" |

- **Dua slot senjata** (2026-12-09, [spec](superpowers/specs/2026-12-09-tumpukan-buff-dan-slot-senjata-design.md), keputusan Sultan). Sebelumnya ganti senjata = semua buff senjata lama hilang.
  - Player punya slot **pegang** dan slot **cadangan**, dan tiap slot menyimpan senjata beserta buff-nya sendiri.
  - Memilih senjata baru saat memegang senjata: senjata yang dipegang (dengan buffnya) pindah ke cadangan, senjata baru dipegang tanpa buff. Kalau cadangan sudah terisi, cadangan lama dibuang beserta buffnya. Tinju tidak pernah disimpan.
  - MathGate tidak pernah menawarkan senjata yang dipegang atau yang di cadangan. Buff yang ditawarkan selalu untuk senjata yang dipegang.
  - **Q (gamepad RB)** menukar senjata dipegang ↔ cadangan, langsung:
    - serangan yang sedang ancang-ancang batal;
    - jeda serangan tetap berjalan;
    - jeda antar-tukar 0,3 s [Asumsi];
    - tidak bisa saat mati atau pause;
    - persentase HP dijaga, misalnya 50/100 → 35/70 dengan Bloodthirsty [Asumsi];
    - AI musuh langsung membaca stat senjata baru.
- Buff yang **berupa efek khusus** (Spread Shot, Homing Missile, Lightweight Alloy) **tidak ditawarkan lagi** kalau sudah dimiliki, karena mengambilnya lagi hanya menambah penalti. Buff berbasis angka boleh muncul dan ditumpuk lagi, **tapi melemah** (2026-12-09, keputusan Sultan): ambil ke-k bekerja dengan kekuatan 0,5^(k−1), yaitu 100%, 50%, 25%, dan seterusnya. Modifier tambah (Defense, Lifesteal, jeda cast) dikali kekuatan itu, misalnya Defense −50 → −25 → −12,5. Modifier kali dipangkatkan, misalnya ×2,2 → ×1,48 → ×1,22. Penalti ikut melemah, jadi ulangan tetap pertukaran yang adil. Total sebuah buff tidak pernah melebihi efek pertamanya dua kali (×2,2 paling banyak ×4,84). Contoh: Berserker Smash ×5 dulu membuat damage Palu 1.546, sekarang ±138. Pengambilan pertama tetap persis angka GDD. Kartu buff ulangan bertuliskan `BUFF · PEDANG · TUMPUKAN 2 (50%)`. Setiap senjata hanya punya maksimal 1 buff efek khusus, jadi selalu tersisa minimal 2 buff untuk ditawarkan.

### 5.2 Daftar buff (GDD §3.2)

| Senjata | Buff | Keuntungan | Trade-off |
|---|---|---|---|
| Pedang | Bloodthirsty | Lifesteal +5% | Max HP ×0,7 |
| Pedang | Dual Wield | Jeda serangan ×0,5 | Defense −40 poin |
| Pedang | Heavy Blade | Damage ×1,7 | Move ×0,75 |
| Panah | Spread Shot | 3 proyektil (sebaran 30° [Asumsi]) | Damage ×0,5 (GDD: Range ×0,5) |
| Panah | Sniper String | Damage ×2,5 | Jeda serangan ×1,6 |
| Panah | Agility Draw | Move ×1,3 | Damage ×0,7 |
| Tombak | Phalanx Stance | Defense +60 poin | Move ×0,6 |
| Tombak | Long Reach | Range ×1,75 | Jeda serangan ×1,3 |
| Tombak | Lightning Thrust | Jeda serangan ×0,3 | Damage ×0,6 |
| Palu | Earthquake | Radius AoE ×2,0 | Damage ×0,6 |
| Palu | Berserker Smash | Damage ×2,2 | Defense −50 poin |
| Palu | Lightweight Alloy | Penalti Move −20% Palu dihapus (Move kembali normal) [Interpretasi "+1.0 (Normal)"] | Knockback = 0 |
| Tongkat | Overcharge | Damage ×2,0 | Jeda cast +1,0 s |
| Tongkat | Mana Shield | Defense +50 poin | Damage ×0,6 (GDD: Range ×0,6) |
| Tongkat | Homing Missile | Proyektil mengejar target dalam sudut 45° | Damage ×0,6 |

### 5.3 Threat Estimation
Panel menampilkan komposisi musuh level berikutnya **persis** sesuai tabel level. Formatnya mengikuti GDD §7.1, ditambah rincian per tipe:
`Threat Level: 4 Melee, 1 Ranged (2 Vanguard, 2 Flanker, 1 Shooter)`
Vanguard dan Flanker dihitung sebagai Melee, Shooter sebagai Ranged.

Di panel, angka yang sama tampil sebagai baris bergaya: **ANCAMAN BERIKUTNYA** (abu) · **4 MELEE 1 RANGED** (merah karat) · **2 VANGUARD · 2 FLANKER · 1 SHOOTER**. Angkanya diambil dari `ThreatEstimate.Summarize` (hitungan yang sama dengan format GDD di atas, yang tetap dipakai untuk log).

### 5.4 Tampilan kartu
Semua isi kartu **rata tengah**, dari atas ke bawah: angka romawi I–IV (hijau), huruf pertama nama di dalam belah ketupat, nama (Cinzel), jenis (`SENJATA BARU` atau `BUFF · <SENJATA>`), keuntungan, trade-off (**merah karat**), garis pemisah, lalu **stat yang berubah satu per baris**: `Label lama → baru`, hijau kalau membaik dan merah kalau memburuk.

- Kartu senjata: keuntungannya "Ganti senjata · Pedang disimpan" ("Ambil senjata ini" kalau tangan kosong). Trade-off "Cadangan Panah dibuang" hanya muncul kalau slot cadangan terisi (2026-12-09).
- Kartu yang di-hover atau dipilih keyboard naik 6 px, garis dalamnya hijau, dan ada glow lembut.
- Safe Room berjudul **PILIH SENJATA** / CHOOSE YOUR WEAPON (3 kartu + tombol "Tetap Tangan Kosong"); MathGate berjudul **MATHGATE** (4 kartu + baris ancaman).
- Di bawah judul ada **narasi petualangan** (dua baris, miring) [Asumsi, dipilih user]:
  - Safe Room: "Tiga senjata menunggu tuannya di lab ini. Pilih dengan bijak, karena jalan di depan tak memberi kesempatan kedua." (EN: "Three weapons await their master in this lab. Choose wisely, for the road ahead offers no second chances.")
  - Altar Grimoire: "Grimoire terbuka untukmu. Setiap kekuatan menuntut harga, dan pilihanmu tak bisa ditarik kembali." (EN: "The Grimoire opens for you. Every power demands a price, and your choice cannot be undone.")

---

## 6. Level

Semua level berada di **satu scene `Game`**. Setiap level adalah **prefab terpisah** yang dimuat dan dibongkar oleh `LevelManager`, lalu NavMesh di-bake saat runtime.

| Level | Rintangan (GDD) | Musuh |
|---|---|---|
| Safe Room | Kosong, ada Altar senjata | — |
| 1 — The Basics | Sedikit, ruangan relatif terbuka | 3 Vanguard |
| 2 — Introduction to Ranged | Beberapa pilar di tengah | 2 Vanguard, 1 Shooter |
| 3 — Tactical Cover | Banyak dinding sekat | 1 Vanguard, 3 Shooter |
| 4 — The Ambush | Labirin simetris sederhana | 2 Vanguard, 1 Shooter, 2 Flanker |
| 5 — The Final Swarm | Penuh lorong dan pilar | 2 Vanguard **Elite**, 2 Shooter, 1 Flanker |

- Maksimal 5 musuh per level (dijaga oleh unit test).
- Ukuran ruangan sekitar 26 × 20 unit [Asumsi]. Player masuk dari sisi selatan, pintu keluar ada di sisi utara.
- Setiap prefab level berisi: titik spawn player, titik spawn musuh, **CoverPoint** (dekat rintangan, untuk Shooter), titik Altar, pintu, dan rute patrol.

---

## 7. Musuh

### 7.1 Stat [Asumsi, angka awal untuk balancing]

| Musuh | HP | Damage | Speed | Range serang | FOV | Jarak pandang | Jeda serang | Ancang-ancang |
|---|---|---|---|---|---|---|---|---|
| Vanguard | 60 | 15 (melee) | 3,5 | 2 | 110° | 12 | 1,5 s | 0,4 s |
| Vanguard Elite (Lv 5) | 120 | 20 (melee) | 3,5 | 2 | 110° | 12 | 1,5 s | 0,4 s |
| Shooter | 40 | 10 (proyektil, kecepatan 12) | 4 | 12 | 90° | 18 | 1,2 s | — |
| Flanker | 30 | 12 (melee cepat) | 6 | 1,5 | 140° | 12 | 1,0 s | 0,2 s |

- Semua angka disimpan di ScriptableObject `Data/Enemies/*`, jadi bisa diubah dari Inspector.
- Selama ancang-ancang, masing-masing musuh menampilkan **telegraph VFX spesifik** sesuai senjatanya (tinju menyala + trail & shockwave untuk Vanguard/Elite, ujung tongkat bercahaya + proyektil keluar dari ujung tongkat untuk Shooter, kilatan ujung pedang + tebasan untuk Flanker, serta cakar/mulut/sayap menyala + `AreaTelegraph` lantai untuk Dragon) sehingga serangannya mudah dibaca dan di-dodge tanpa mengubah seluruh badan menjadi putih polos. Kilatan putih singkat `0,1 s` tetap dipakai khusus untuk konfirmasi hit saat musuh terkena serangan player.

### 7.2 Modul AI (sama untuk semua tipe)

| Modul | Tugas |
|---|---|
| **Perception** | Cone FOV dan `Physics.Raycast` dari mata musuh ke player untuk Line of Sight. Dinding, pilar, dan cover menghalangi pandangan. Musuh yang terkena serangan langsung sadar dan menoleh ke player. |
| **Memory** | Menyimpan `LastKnownPosition` dan waktu terakhir melihat player. Kalau Line of Sight putus, musuh masuk state **Search** menuju posisi itu. Setelah 8 detik tanpa melihat player, musuh lupa dan kembali **Patrol**. |
| **Motor** | Pembungkus `NavMeshAgent` (gerak, berhenti, mencari titik NavMesh terdekat). |
| **UtilityBrain** | Setiap 0,2 detik menghitung skor 0–1 untuk setiap aksi, lalu memilih skor tertinggi. Aksi yang sedang aktif mendapat **bonus +0,1 (histeresis)** supaya state tidak berganti-ganti terus. |
| **FSM** | Setiap aksi adalah state (`Enter`, `Tick`, `Exit`). State yang aktif ditampilkan di Debug Mode. |

**"Sadar akan player"** artinya musuh sedang punya Line of Sight sendiri, **atau** menerima laporan posisi player dari `EnemySquad` dalam 0,5 detik terakhir. Selain itu, musuh hanya punya "ingatan" (`LastKnownPosition`), yang memicu Search.

**Snapshot player** yang dibaca semua musuh: Defense, HP%, Damage, melee/ranged, Range, dan sisa cooldown serangan. Karena itu setiap pilihan di MathGate langsung mengubah perilaku musuh.

### 7.3 Skor utility per tipe

Bentuk rumus di bawah ini tetap. Konstantanya bisa disetel di data musuh.

**Vanguard** (Patrol, Chase, Attack, Search)
- `Aggression = 0,5 + bonusDefenseRendah − penaltiDamageTinggi`
  - `bonusDefenseRendah = clamp01((0,1 − DefPlayer) / 0,6) × 0,5` → Def +10% bonusnya 0, Def −50% bonusnya +0,5
  - `penaltiDamageTinggi = clamp01((DmgPlayer − 15) / 30) × 0,3`
- `Patrol = 0,15`
- `Search = 0,5` kalau punya ingatan (sendiri atau dari laporan squad) tapi tidak melihat player. Berlaku sama untuk ketiga tipe musuh.
- `Chase = 0,4 + 0,4 × Aggression` kalau sadar akan player
- `Attack = 0,9` kalau dalam range, punya Line of Sight, dan memegang token serangan
- **Jarak aman** (hanya berlaku kalau senjata player **melee**; melawan Panah atau Tongkat, Vanguard selalu mendekat karena menahan diri di jarak 12+ tidak masuk akal):
  - Kalau `Aggression < 0,5`, Chase berhenti di jarak *Range player + 0,5* dan baru maju saat serangan player sedang cooldown. Debug menampilkannya sebagai `CHASE (HOLD)`.
  - Kalau Aggression tinggi (misalnya player memakai Berserker Smash), jarak aman diabaikan dan Vanguard langsung menyerbu.
  - Contoh angka: Palu biasa → 0,35 (HOLD); Palu + Berserker Smash → 0,53 (menyerbu); Pedang biasa → 0,50 (menyerbu); Pedang + Heavy Blade → 0,40 (HOLD).
  - *Catatan:* semula batasnya 0,6, tapi dengan angka itu Palu + Berserker Smash tetap HOLD, padahal GDD memakai Berserker Smash sebagai contoh "mengabaikan jarak aman". Karena itu batasnya diturunkan ke 0,5.

**Shooter** (Patrol, Shoot, Take Cover, Flee, Search)
- `Shoot = 0,7 × (0,5 + 0,5 × HP%Sendiri)` kalau punya Line of Sight dan jarak ≤ 12. Jarak idealnya 8–12.
- `TakeCover = max(HPRendah, MeleeMendekat)` kalau ada cover yang valid:
  - `HPRendah = 1 − HP%Sendiri` (hanya berlaku saat HP < 50%)
  - `MeleeMendekat = 0,85` kalau player memakai senjata melee, jarak < 8, dan player sedang mendekat
  - Setelah sekitar 2,5 detik aman di cover, skor ini turun, sehingga Shooter "mengintip" keluar untuk menembak lagi.
- `Flee = 0,95` kalau player lebih dekat dari 4. Shooter mundur 6 unit lewat NavMesh **sambil tetap menghadap player** (kiting), supaya Line of Sight tidak putus dan ia bisa langsung menembak lagi setelah aman. Saat Shoot dan player lebih dekat dari 8, Shooter juga mundur ke jarak ±10.
  - Kalau terpojok (semua arah kabur di luar NavMesh), Flee diblokir selama 1,5 detik. Shooter lalu menembak dari tempatnya, bukan diam membeku.
- Peek (mengintip): setelah 2,5 detik di cover, skor Take Cover dikali 0,5 sampai 2 detik setelah keluar dari cover. Shooter keluar mencari Line of Sight, menembak, lalu kembali ke cover.
- **Pemilihan cover:** dari semua CoverPoint, ambil yang **raycast dari player ke titik itu terhalang**, belum dipesan Shooter lain, dan jalur NavMesh-nya paling pendek.

**Flanker** (Flank Position, Backstab, Patrol, Search)
- `FlankPosition = 0,6` kalau sadar akan player. Targetnya adalah titik NavMesh di radius 3–4 dari player, di sudut 90–180° dari arah hadap player (samping/belakang). Titik ini dihitung ulang setiap 0,5 detik, jadi Flanker tidak pernah mendekat lurus.
  - Sejak kamera over-the-shoulder, arah hadap player = arah kamera. Jadi Flanker sekarang mencari posisi **di luar layar**, dan backstab benar-benar datang dari arah yang tidak terlihat pemain. Kode AI tidak diubah.
- `Backstab = 0,95` kalau jarak ≤ 1,5, berada di samping/belakang player (≥ 90° dari arah hadap), dan cooldown siap. Damage-nya **×1,5** [Asumsi]. Setelah menyerang, Flanker mundur ke sudut flank baru (*hit-and-run*).
- Begitu sudah berada di belakang player dan serangannya siap, Flanker mendekat sampai jarak 1 unit dari belakang. Tanpa langkah ini ia hanya berdiri di cincin flank (3,5) dan tidak pernah masuk jarak backstab 1,5.
- Kalau titik flank tidak ada di NavMesh, Flanker mencoba sudut 90°, lalu radius 2,5, lalu titik 2 unit di sisinya. Kalau semua gagal, ia berhenti dan mencoba lagi setiap 0,5 detik, karena posisi player berubah dan biasanya titik baru segera ditemukan.

### 7.4 Koordinasi kelompok (`EnemySquad`, satu per level)
- **Berbagi info:** kalau satu musuh melihat player, `LastKnownPosition` dibagikan ke semua musuh.
- **Slot flank:** Flanker diberi sisi yang berbeda (kiri/kanan) supaya player terjepit.
- **Token serangan:** maksimal **2 musuh melee** (Vanguard + Flanker) menyerang bersamaan. Sisanya **mengepung di cincin berjarak 3** dari player. Yang memegang token mendekat sampai 60% dari range serangnya.
- **Reservasi cover:** dua Shooter tidak memakai cover yang sama.
- Kalau player mati, semua musuh berhenti "sadar" dan kembali patroli.
- **Ritme serangan [Asumsi]:** setelah pemegang token selesai menyerang, token baru tertutup selama *token gap* (diatur DDA, 0,35–1 detik). Musuh menyerang bergiliran, tidak menumpuk di frame yang sama.

### 7.5 Peningkatan combat & Dynamic Difficulty Adjustment [Asumsi, Tambahan]
Peningkatan perilaku (konstanta di `UtilityTuning`):
- **Shooter:** setiap tembakan diawali *telegraph* 0,3 detik (ujung tongkat menyala es sambil mengayunkan tongkat maju), lalu menembak dari ujung tongkat menuju **posisi prediksi** player: `posisi + kecepatan × waktu tempuh peluru × aimLead` (`AimMath.Lead`). Bergerak menyamping tidak lagi otomatis menghindari semua peluru, tapi tetap bisa di-dodge karena ada telegraph dan aimLead < 1.
- **Flanker:** kalau sudah berputar `flankPatience` = 3 detik tanpa berhasil ke belakang, ia boleh menyerang dari samping (×1, label `STRIKE`). Backstab dari belakang tetap ×1,5. Setelah menyerang ia **mundur** `retreatSeconds` = 1,2 detik ke titik flank lebar (label `FLANK (RETREAT)`): hit-and-run sungguhan.
- **Vanguard:** saat menunggu token di cincin, ia **bergeser memutar** 30° setiap ±1,2 detik (arah acak, berbalik kalau terhalang), bukan diam. Musuh jadi tersebar dan terus bergerak.

**DDA (`DifficultyDirector`, setting di `GameConfig.difficulty`):**
- Nilai *level* di rentang −1 (mudah) … 0 (angka GDD asli) … +1 (sulit). Mulai 0 setiap run baru.
- Diukur per combat room: **HP yang hilang** (target 35% Max HP) dan **waktu clear** (target 60 detik). Saat room clear: `Δ = 1,2 × (0,35 − hpHilang) + 0,15 × clamp((60 − detik)/60)`, dibatasi ±0,35 per room.
- Level baru hanya dipakai musuh **room berikutnya**, tidak pernah di tengah pertarungan.
- Efek pada level ±1: damage ×(1 ± 0,05), cooldown serangan ×(1 ∓ 0,1), windup ×(1 ∓ 0,2), aimLead Shooter 0,3 → 0,9, token gap 1,0 → 0,35 detik.
- **DDA terutama mengatur kecerdasan, bukan damage:** level juga menentukan *skill* squad (0–1, lihat §7.6). Skill tinggi: tactician lebih sering memilih taktik terkoordinasi, musuh masuk pertarungan lebih cepat, Flanker lebih sering feint. Skill rendah: squad lebih sering memakai Press biasa. (Rentang damage dikecilkan dari ±15% ke ±5% setelah playtest: musuh terasa "cuma menang damage".)
- **Tidak diubah:** jumlah dan komposisi musuh per level (angka GDD) dan HP musuh. Boss naga belum terpengaruh DDA.
- Terlihat di F1 Debug Mode: baris `DDA +0.12 · dmg x1.02 · lead 0.64` di billboard tiap musuh.
- Kenapa bukan Reinforcement Learning: Utility AI + FSM tetap bisa dijelaskan dan ditampilkan di Debug Mode (syarat GDD), sedangkan RL butuh training mahal dan hasilnya black box.

### 7.6 Squad Tactician: strategi tim [Asumsi, Tambahan]
Masalah dari playtest: setiap musuh berpikir sendiri, jadi semuanya sampai ke keputusan yang sama ("kejar") dan berbondong-bondong. Solusinya satu lapisan Utility AI di **level squad** (`EnemySquad` + `TacticPlanner`, konstanta di `GameConfig.squad`). Setiap 0,4 detik ia memilih satu **taktik** untuk tim, membagi **peran**, dan memberi tiap musuh **slot posisi**. Skor utility individu membaca peran itu.

**Taktik** (dipilih dengan skor; dipertahankan minimal 3 detik, diganti hanya kalau lawannya unggul ≥ 0,1):
| Taktik | Syarat | Skor |
|---|---|---|
| Press | selalu | 0,3 |
| Pincer | ada Vanguard + Flanker (atau ≥ 2 melee: 0,55) | 0,7 × koordinasi |
| Suppress & Advance | ada Shooter + melee | (0,6, +0,15 lawan player ranged) × koordinasi |
| Bait & Punish | player melee dan ≥ 2 melee | (0,45 + 0,35 × ancaman damage player) × koordinasi |
| Regroup | squad tinggal ≤ 40% (dari ≥ 3, sisa ≥ 2) | 0,9, maksimal 4 detik, lalu cooldown 12 detik |

Koordinasi = lerp(0,4; 1,15; skill DDA). Skill 0 membuat Pincer (0,28) kalah dari Press.

**Peran:** maksimal **2 melee aktif** sekaligus. *Anchor* = Vanguard terdekat (menekan dari depan). *Pincer* = Flanker (atau melee kedua). Shooter selalu *Support*. Sisanya *Reserve* (menunggu di cincin radius 6 dan hanya bertarung kalau player mendatanginya). Saat Regroup, semua melee menjadi *Regroup*. Anggota yang sudah aktif mempertahankan perannya (sticky), supaya peran tidak bertukar tiap detik.

**Slot posisi** (diukur dari arah player → Anchor): Pincer di 150° (seberang Anchor, sisi tempat ia sudah berada; Pincer kedua di sisi lain). Support di ±70°, radius 9. Reserve bergantian kiri-kanan di ±100° (−25° per pasangan), radius 6. Regroup ke titik kumpul di belakang Shooter, 5 unit menjauh dari player. Dengan slot ini musuh tersebar mengelilingi player, tidak bergumpal.

**Masuk bertahap:** saat squad pertama kali melihat player, anggota dilepas satu per satu, terdekat dulu, berjeda 0,8 detik × lerp(1,5; 0,5; skill). Sebelum giliran, laporan squad diabaikan (penglihatan sendiri dan kena damage tetap berlaku).

**Membaca player** (`PlayerSnapshot`): arah serangan terakhir, sisa cooldown serangan, dan sisa cooldown dodge. *Opening* = player baru menyerang atau baru dodge. *Targeted* = ayunan player mengarah ke musuh itu (kerucut 50°, ≤ 6 unit).
- **Vanguard:** Reserve dan Regroup pakai state baru `REPOSITION` (label RESERVE/REGROUP), bukan Chase. Pincer berputar ke slot seberang Anchor dulu (label PINCER). Saat Bait & Punish, Anchor menari di luar jangkauan player (label BAIT) dan anggota aktif hanya menyerang saat ada opening atau saat player sibuk menyerang musuh lain.
- **Flanker:** serangan hanya saat ada celah: di belakang player, player sibuk dengan musuh lain, atau player baru menyerang/dodge yang tidak mengarah padanya. Kalau patience habis tanpa celah, ia **feint** dulu: menerjang 0,5 detik sambil menyala seperti serangan asli (peluang 0,8 × skill), lalu mundur. Dodge player terpancing, dan cooldown dodge itu menjadi celah serangan sungguhan. Pada taktik selain Press ia menuju slot Pincer.
- **Shooter:** saat Suppress & Advance menembak kipas 3 peluru (±12°, masing-masing 60% damage, label SUPPRESS). Kalau kehilangan LOS, ia pindah ke slot Support (`REPOSITION`), bukan ke posisi terakhir.

**Terbaca tanpa F1:** cincin tipis di kaki tiap musuh (`EnemyIntentCue`) berwarna sesuai peran: Anchor merah, Pincer ungu, Support kuning, Reserve abu-abu, Regroup biru. Cincin berdenyut membesar saat peran berganti dan saat musuh mulai sadar. Di F1 billboard ada baris `Squad: Pincer · Role: Anchor`.

---

## 8. UI

Gaya **"Lab Alkemis Malam"**: panel kaca gelap berbingkai kuningan dengan stud ◆ di kiri-kanan, aksen hijau ramuan, font **Cinzel** (judul, nama, angka) dan **Cormorant Garamond** (menu, teks, epitaf). Desain lengkap, palet, dan mockup ada di [spec UI](superpowers/specs/2026-10-14-ui-overhaul-design.md).

- **Main Menu** (scene `MainMenu`, build index 0): judul RAZEF'S / REVENGE, sub-judul "◆ JOURNEY ◆" (dua belah ketupat hijau), menu **Mulai · Cara Main · Pengaturan · Kredit · Keluar**. Di kanan ada siluet alkemis bertudung dengan botol ramuan menyala, kabut di bawah, dan partikel cahaya yang naik pelan. Mulai memudar ke hitam (0,25 detik) lalu memuat `Game`. Pojok kiri bawah hanya menampilkan versi game (`v` + Application.version, misalnya `v0.1.0`).
- **Halaman bersama** (dipakai main menu dan pause):
  - **Cara Main:** tiga kolom: tabel kontrol (baris kartu berbunyi "Pilih kartu"; sejak 2026-12-15 juga Q tukar senjata, klik kiri "tahan: isi tenaga", klik kanan "Bidik / Block"), **teknik senjata** (nama + satu baris teknik tiap senjata, teks yang sama dengan kartu Inventory), lalu alur game dan legenda F1 (format `Kuning: FOV …`).
  - **Mulai menampilkan Cara Main dulu** (2026-12-15, keputusan Sultan: setiap kali). Halaman yang sama, dengan **Kembali** dan **Mulai** berdampingan; Mulai sudah terpilih, jadi Enter langsung memulai run. Dibuka dari menu Cara Main atau dari Jeda, hanya ada Kembali.
  - **Pengaturan:** **Bahasa** (Indonesia/English, baris pertama), Layar (Jendela/Layar Penuh), Resolusi, Kualitas Grafis (pemilih ‹ ›), Volume Utama/Musik/Efek (slider 0–100%, lihat §16), **Sensitivitas Kamera** (slider 0–100%, default 50% = 1×; 0% = 0,25×, 100% = 2×; `razef.lookSensitivity`), AI Debug (F1) saat mulai. Setiap perubahan langsung diterapkan dan disimpan di PlayerPrefs (`razef.*`). Layar penuh dan Resolusi disembunyikan di WebGL. Resolusi tersimpan yang tidak tersedia lagi (misalnya pindah monitor) diganti resolusi saat ini.
  - **Kredit:** nama dan NRP anggota tim (Sultan Hamdi Jailani Daulay 5054241013, Ferri Adi Prasetya 5054241019, Wijdan Razefi Al Hawwari 5054241044). Sub-judul: "ETS Gim Cerdas · Razef's Revenge Journey". Baris lisensi font tidak ditampilkan lagi (lisensi OFL tetap ada di `Art/Fonts`).
- **Crosshair:** belah ketupat emas kecil di atas belah ketupat gelap, tepat di tengah layar. Disembunyikan saat menu terbuka.
- **HUD:** panel kiri atas berisi bar HP (bingkai kuningan, isi merah, teks `HP` dan angka), bar dodge hijau tipis, bar stamina kuning tipis (sejak 2026-12-11; hanya muncul saat block atau mengisi ulang, hilang 1 s setelah penuh), senjata (belah ketupat berwarna senjata + nama), daftar buff, dan sejak 2026-12-09 baris `Q · Cadangan: Panah (+2 buff)` kalau ada senjata cadangan. Panel kanan atas berisi `LEVEL n / 5` dan `MUSUH · n` (hanya saat combat).
- **Panel pilihan** (Safe Room dan MathGate): lihat §5.4.
- **Jeda** (Esc): **Lanjutkan · Cara Main · Pengaturan · Ulang Run · Menu Utama · Keluar**, ditambah baris status `Level N / 5 · Senjata + buff… · mm:ss` dan petunjuk "ESC · KEMBALI". Esc di sub-halaman kembali ke halaman utama pause; Esc di halaman utama melanjutkan game. Keluar disembunyikan di WebGL.
- **Game Over:** vignette merah, judul besar dengan glow merah, satu epitaf acak (misalnya "Ramuan terakhir pun tak cukup, Razef."), tabel **Level / Waktu / Kill / Build**, dan tombol **Coba Lagi** / **Menu Utama**.
- **Victory "Fajar Emas"** [dipilih user, [spec](superpowers/specs/2026-10-17-ui-revisions-design.md) §5]:
  - Lapisan dari belakang: vignette emas, **sinar cahaya** (24 berkas) yang berputar pelan (360° per 40 detik), glow lembut di belakang judul, dan 30 partikel emas yang naik.
  - Di depannya: lambang daun salam (laurel) + belah ketupat, judul **VICTORY** (Cinzel 900, gradasi emas atas-bawah, kilau yang menyapu huruf setiap 3,2 detik), pita "RAZEF BARE-HAND RUN!" (hanya kalau syaratnya terpenuhi), epitaf, plakat 3 kolom **Level / Waktu / Kill**, baris build, dan tombol **Coba Lagi** / **Menu Utama** (tepi emas).
  - Animasi masuk 2,6 detik (waktu unscaled): lambang muncul, judul "dicap" dari skala 1,9 → 1 dengan sedikit pantulan, lalu pita, epitaf, plakat, build, dan tombol naik satu per satu. Angka Waktu dan Kill menghitung naik dari 0.
  - Enter atau klik selama animasi hanya **melewati** animasi, tombol baru bisa dipilih setelah animasi selesai. Enter yang masih ditahan dari serangan terakhir tidak ikut melewati.
- **Bahasa & aturan teks:**
  - Semua teks pemain lewat `Razef.Localization.Loc` dengan dua tabel (`StringsId`, `StringsEn`). Label statis memakai komponen `LocalizedText`; view yang menulis teks dinamis (HUD, panel pilihan, pause, layar akhir, Pengaturan) memperbarui teksnya saat event `Loc.Changed`.
  - Teks ID untuk data game sama persis dengan field di asset (dicek tes), jadi asset tetap jadi sumber angka dan nama ID.
  - Angka desimal mengikuti bahasa: koma untuk Indonesia (`0,8 s`), titik untuk English (`0.8 s`).
  - **Tidak ada em-dash (—)** di teks in-game. Penggantinya titik tengah (·), titik dua, atau belah ketupat. Tes memeriksa kedua tabel, semua prefab UI, dan scene MainMenu.
- **Inventory** (Tab, 2026-12-12, [spec](superpowers/specs/2026-12-12-menu-inventory-design.md), keputusan Sultan): game berhenti, lalu dua kartu tampil berdampingan, **Dipegang** dan **Cadangan**.
  - Tiap kartu: ikon, nama, stat akhir, dan buff (jumlah tumpukan, keuntungan, kerugian). Stat hijau = lebih baik dari senjata polos, merah = lebih buruk. Range Panah dan Tongkat ditulis "Tak terbatas".
  - Klik kartu cadangan, Enter, atau Q untuk memegangnya. Aturannya sama dengan tukar biasa (cooldown serangan tetap, persentase HP dijaga), hanya jeda antar-tukar 0,3 s tidak berlaku karena waktu berhenti.
  - Tidak ada membuang senjata atau buff: pilihan MathGate tetap permanen.
  - Tab tidak bekerja di atas menu jeda, panel pilihan, atau layar akhir, atau saat player mati.
- **Satu pengatur pause (ModalStack):** pause menu, inventory, panel pilihan, dan layar akhir membuka dan menutup lewat satu tempat, dan game baru berjalan lagi setelah **semua** modal tertutup. Pause tidak bisa dibuka di atas panel pilihan atau layar akhir, dan Esc diabaikan di sana. Selama game di-pause, Altar mengabaikan tombol E, dan tombol 1–4 hanya bekerja kalau panel pilihan ada di paling atas.
- Pindah scene lewat `SceneFlow`, yang selalu mengembalikan `timeScale` ke 1. Jadi "Menu Utama" dari game yang di-pause tidak membuat menu membeku.
- **Catatan teknis:**
  - Semua sprite UI (panel 9-slice, garis, belah ketupat, gradien, kabut, vignette, partikel) dibangkitkan dari kode oleh `UIArtBuilder`. Siluet digambar sebagai SVG (`Art/Source/alchemist.svg`) lalu dirender ke PNG.
  - Project memakai color space **Linear**, jadi overlay transparan dikompensasi supaya terlihat seperti mockup: glow memakai 40% alpha mockup, dan overlay gelap memakai `1 − (1 − a)^2,2`.
  - Navigasi menu memakai action `UI/Navigate`, `UI/Submit`, dan `UI/Cancel`. Semua animasi memakai waktu unscaled.

---

## 9. AI Debug Mode (F1)

Visualisasi digambar dengan **LineRenderer**, supaya tampil juga di build Windows dan WebGL, bukan hanya di Editor:
- garis luar **cone FOV** setiap musuh,
- **garis merah** dari mata musuh ke player saat Line of Sight aktif,
- **jalur NavMesh** musuh (`agent.path.corners`),
- penanda CoverPoint: **hijau** kalau tersembunyi dari player, **merah** kalau terekspos.

**Teks melayang** di atas kepala musuh yang selalu menghadap kamera:
```
State: TAKE COVER
Target: Last Known Pos
Flee 0.90 · Cover 0.75 · Shoot 0.20
```
`Target` bisa berisi Player, Last Known Pos, Cover, Flank Point, Patrol, atau None. Di Scene view, cone FOV juga digambar sebagai Gizmo saat musuh dipilih, dan cover point selalu tampil sebagai lingkaran kecil.

Status F1 sengaja **tetap menyala setelah tombol Ulang** (supaya presentasi tidak perlu menekan F1 lagi), tetapi selalu mati di awal setiap sesi Play.

---

## 10. Visual: pengganti greybox

Tidak ada lagi primitive Unity yang **terlihat** di game (syarat GDD §6, dicek oleh `FinalArtTests`). Kotak greybox tetap ada sebagai pembawa collider (renderer-nya mati). Penanda cover F1 juga masih bola, tapi hanya muncul saat debug.

| Objek | Tampilan |
|---|---|
| Player dan musuh | model beranimasi (§17) |
| Lantai, dinding, rintangan | dressing level (§11) |
| **Pintu** | slab batu `Wall_A` (DungeonModularPack) yang mengisi lengkungan dan turun ke lantai saat terbuka (`Vector3.Lerp`). Collider kotak di baliknya tetap menahan player |
| **Altar Grimoire** | mimbar kayu dengan buku sihir terbuka (Blue Olive), dua candelabra, dan partikel emas yang naik (GDD §6.4) |
| **Proyektil** | bola partikel bercahaya dengan trail dan lampu kecil. Lich menembak bola biru; bola sihir Tongkat ungu |

**Material prop.** Material Blue Olive (dudukan dan buku) tampil **pink**: varian shader `_SPECULAR_SETUP`-nya gagal. Altar dan semua dressing memakai salinan URP metallic di `Art/Materials/Props/` (`CharacterBuilder.PropMaterial`). Tes memastikan tidak ada level yang memakai material Blue Olive asli.

**Kamera.** Objek yang menghalangi pandangan kamera ke player, misalnya dinding selatan atau pilar, hanya menampilkan bayangannya selama menghalangi (`OcclusionFader`, dipasang di kamera oleh GameManager).

**HUD.** Panel kiri atas menampilkan **ikon senjata** saat ini (GDD §7.1; ikon dari tim). Belah ketupat berwarna hanya muncul untuk senjata tanpa ikon.

---|---|
| Pintu | Lempengan abu-abu (terbuka dengan geser `Vector3.Lerp`) |
| Altar Grimoire | Silinder emas dengan partikel |
| Proyektil musuh (Shooter) | Bola kuning kecil. Proyektil player sudah memakai panah dan bola sihir. |

Ketiganya harus diganti sebelum rilis final (aturan GDD: tidak boleh ada primitive).

---|---|
| Player | Kapsul biru dengan "hidung" penunjuk arah |
| Vanguard / Elite | Kapsul merah besar / merah tua, lebih besar (skala 1,3) |
| Shooter | Kapsul kuning |
| Flanker | Kapsul ungu kecil |
| Rintangan / cover | Kotak cokelat |
| Pintu | Lempengan abu-abu (terbuka dengan geser `Vector3.Lerp`) |
| Altar Grimoire | Silinder emas dengan partikel |
| Proyektil | Bola kecil (kuning untuk musuh, biru untuk player) |

Aturan GDD "tidak boleh ada primitive di rilis final" berlaku untuk fase aset, bukan prototype ini.

---

### Objek 3D buatan sendiri [Tambahan] (2026-12-20)

Dibuat dari nol di Blender lewat MCP (MCP for Blender), tanpa aset toko atau generator AI, untuk syarat mata kuliah Pemodelan 3D (minimal 5 objek). Sumber: `ArtSource/Blender/razef-props.blend`. Model: `Assets/_Game/Art/Models/*.fbx`. Menu `Razef/Build/Handmade Props` membuat material URP dan prefab di `Prefabs/Props/`, lalu mengisi `DungeonTheme`.

| Objek | Di game |
|---|---|
| **Bola armilari** (2,08 m; 8.892 segitiga) | Satu di Safe Room, serong di samping Altar dan tidak segaris dengan titik mulai. Tiga cincin berputar di porosnya masing-masing (`ArmillarySpin`, 14, 22, dan 34 derajat per detik), berhenti saat pause. Medali `+ − × ÷` mengacu ke MathGate. |
| **Gugus kristal mana** (3 ukuran: 1,38 m, 0,87 m, 0,50 m) | Menempel di dinding koridor, sekitar satu per 5 petak koridor (minimal 3 yang dicoba), tidak di dekat jebakan. Dua yang besar memancarkan cahaya ungu. |

Penempatannya di `DungeonGenerator.BuildHandmadeProps`, sebelum dekorasi lain, dengan acakan sendiri dari seed yang sama. Objeknya padat dan ada di layer Obstacle.

## 11. Struktur Project

```
Assets/_Game/
  Scripts/  Core (GameManager, GameFlow, LevelManager, Layers, CameraFollow)
            Stats (senjata, buff, kalkulator stat) · Progression (PlayerBuild, MathGate, preview)
            Player · Combat (Health, serangan, proyektil) · AI (+ Utility/, States/)
            Levels (LevelRoot, Door, Altar, CoverPoint) · DebugTools (F1, AISandbox)
            Localization (Loc, tabel StringsId/StringsEn, LocalizedText)
            UI (view in-game, MainMenuUI, UiTheme, VictoryReveal) + UI/Model (logika murni: kursor menu, page stack,
               GameSettings, teks) + UI/Kit (MenuList, baris menu, PageHost, MoteField, SceneFlow) + UI/Pages
  Editor/   Builders/ (pembangkit data, prefab, level, art UI, halaman, UI, scene) · TestRunnerBridge · DevTools
  Data/     Weapons · Buffs · Enemies · Levels · GameConfig · UiTheme   (ScriptableObject)
  Art/      Fonts (Cinzel, Cormorant Garamond + lisensi OFL) · UI (PNG hasil generator) · Source (SVG siluet)
  Prefabs/  Player · Enemies · Projectiles · Levels · UI (GameUI, MainMenuUI, Pages/) · Debug
  Scenes/   MainMenu.unity (menu) · Game.unity (game) · AISandbox.unity (uji AI) · Sandbox.unity (uji gerak/senjata)
  Tests/    EditMode
```
- Ada tiga assembly: `Razef.Runtime`, `Razef.Editor`, dan `Razef.Tests.EditMode`.
- Logika inti (perhitungan stat, generator opsi MathGate, skor utility, alur game, matematika flank/cover) ditulis sebagai **class C# biasa**, bukan MonoBehaviour, supaya bisa di-unit-test.
- Input memakai `InputSystem_Actions`, ditambah action **Aim** (posisi mouse), **Dodge** (Shift; Space sampai 2026-12-01), **Jump** (Space, action template), **ToggleDebug** (F1), dan **Pause** (Esc). Interact (E) diubah dari "tahan" menjadi "tekan".
- Semua prefab, level, UI, dan scene **dibangkitkan dari kode** lewat menu `Razef/Build/*`. Kalau prefab yang dibangkitkan diedit manual lalu builder dijalankan lagi, hasil edit itu tertimpa (builder memakai mode overwrite).
- **Pengecualian: art level.** Dekorasi tiap level (lantai dan dinding dungeon, pilar, obor, meja alkimia, rak, lilin) disimpan di `Prefabs/Levels/Dressing/Level_N_Dressing.prefab`, dan **diedit manual di prefab itu**. Builder tidak pernah menulis folder `Dressing/`. Builder hanya menempelkan dressing ke level sebagai anak `Dressing`, lalu menyembunyikan tampilan kotak greybox.
  - Collider greybox (lantai, dinding, rintangan) **tetap ada**, tapi tidak terlihat. Dinding dan rintangan harus tetap di layer **Obstacle**, karena garis pandang musuh, peluru, serangan melee, dan cover hanya tertahan oleh layer itu. Collider di dressing (layer Default) hanya menghalangi gerak.
  - Untuk menghias level: buka prefab `Level_N_Dressing`, edit, simpan. Tidak perlu menyentuh `Level_N.prefab`.
- **Domain reload dimatikan** saat masuk Play Mode (setting project). Karena itu variabel static (contohnya status F1) di-reset manual lewat `RuntimeInitializeOnLoadMethod`.
- Layer: 6 Player, 7 Enemy, 8 Obstacle, 9 Projectile.
- Cover point dibuat otomatis 1,2 unit dari setiap sisi rintangan yang panjangnya ≥ 1,2, dengan jarak antar titik minimal 0,8.

---

## 12. Testing

- **Unit test EditMode (NUnit):**
  - perhitungan stat untuk **ke-15 buff** sesuai angka GDD,
  - rumus Defense/damage dan batasnya,
  - generator opsi MathGate (termasuk kasus tangan kosong dan buff efek khusus yang sudah dimiliki),
  - data level (komposisi sesuai GDD, maksimal 5 musuh),
  - fungsi skor utility (misalnya: Aggression Vanguard naik saat Defense player rendah, skor Take Cover Shooter naik saat player melee mendekat).
  - alur game (termasuk kasus player mati di frame yang sama dengan musuh terakhir → tetap Game Over), dan reset status F1 antar sesi Play.
  - UI: tema warna sesuai spec, kursor menu (berputar, melewati baris tersembunyi/disabled), page stack, GameSettings (default, clamp volume, simpan → muat, nilai tidak valid, resolusi tidak tersedia), data kredit dan epitaf, format teks (status pause, kartu, baris ancaman), prefab dan scene (urutan menu, kartu rata tengah, layering Esc di pause, panel Safe Room vs MathGate).
  - bahasa: fallback kunci, format angka ID/EN, tabel ID = field asset, kedua tabel punya kunci yang sama, tidak ada em-dash di tabel/prefab/scene, ganti bahasa memperbarui Pengaturan, panel pilihan, HUD, dan pause, serta animasi Victory (urutan, lewati, tombol non-aktif sampai selesai, hitung naik).
  - senjata (dari tim): model, VFX serangan, proyektil, dan VFX kena terpasang di setiap senjata.
  - prefab level: collider ruangan tetap di layer Obstacle, dan dressing tertempel serta greybox tersembunyi di keenam level.
  - audio: pilihan variasi tidak berulang, hitungan langkah kaki, crossfade, isi AudioLibrary lengkap (termasuk satu suara per senjata), setting import, slider Musik/Efek, dan suara menu.
  - karakter: tidak ada primitive di player dan musuh, model beranimasi dengan material URP dan emission, controller lengkap, telegraph di model, Elite lebih merah, senjata di tulang tangan, kecepatan animasi serangan, dan corpse.
  - boss: skor utility naga (pilihan serangan menurut build player), area serangan kerucut/lingkaran, cooldown per serangan, fase 2 sekali, data naga dan Level 6, Threat "1 Boss", bar boss di HUD, alur 6 level, dan collider dressing yang bisa dibaca NavMesh.
  - art final: tidak ada primitive terlihat di level dan proyektil, Altar berupa mimbar Grimoire, pintu berupa slab batu, tidak ada material Blue Olive asli, ikon senjata di HUD, setiap senjata punya ikon, dan quality Mobile (dipakai WebGL) tanpa shadow lampu utama.
  - ukuran: naga menjaga jarak dan tetap bisa dikena Tinju, musuh biasa tetap memakai toleransi 0,4, dan arena Level 6 (greybox, dressing, pintu, kamera) diperbesar bersama.
  - kamera over-the-shoulder (FP): gerak relatif kamera, arah serangan dari crosshair (termasuk fallback saat terlalu dekat dan titik tidak valid), batas pitch, jarak kamera saat terhalang dinding, nilai bawaan rig kamera, pemetaan slider sensitivitas, kursor terkunci/bebas mengikuti menu, crosshair di HUD, blend 2D player 8 arah yang kakinya membawa badan 5 m/s dan `MoveRate` mengikuti kecepatan (musuh tetap 1D), dan baris Sensitivitas Kamera di Pengaturan.
  - Totalnya **422 tes**, semuanya lulus.
- **Main-tes di Editor:** Play Mode lewat Unity MCP. Setiap perilaku AI (patrol, chase/hold, token, search, cover, peek, flee, flank, backstab), seluruh loop sampai Victory/Game Over, Restart, UI, dan F1 sudah dicek, dan screenshot-nya ada di `Temp/Captures/`.

---

## 13. Di luar scope prototype

Model karakter dan animasinya (pilihan tim sudah dicatat di [daftar aset](razef-asset-list.md) §1), dan VFX polish. Audio sudah terpasang (§16).

**Level 6 (boss naga)** sudah diimplementasikan, lihat §18.

---

## 14. Cara main & debug

1. Tekan Play di Editor: scene apa pun yang terbuka, game selalu mulai dari Main Menu (seperti build). Pilih **Mulai**, baca Cara Main, lalu **Mulai** lagi. Untuk tes cepat langsung di `Game.unity`, matikan centang **Razef/Play From Main Menu** (tersimpan per komputer).
2. Di Safe Room, dekati Altar emas dan tekan **E** untuk memilih senjata awal. Atau langsung masuk pintu utara untuk main **tangan kosong**.
3. Putar kamera dengan mouse, arahkan crosshair ke musuh, dan klik kiri untuk menyerang. Bunuh semua musuh. Pintu terkunci sampai ruangan bersih. Setelah bersih, HP bertambah 30% dan Altar muncul.
4. Tekan **E** di Altar, lalu pilih kartu dengan **1–4**, klik, atau ←/→ + Enter. Masuk pintu untuk lanjut ke level berikutnya.
5. **Esc** membuka Jeda: Lanjutkan, Cara Main, Pengaturan, Ulang Run, Menu Utama, Keluar.

**Legenda F1 (AI Debug Mode)**

| Tampilan | Arti |
|---|---|
| Garis kuning (kipas) | Cone FOV musuh: sudut dan jarak pandang |
| Garis merah | Line of Sight aktif: musuh sedang melihat player |
| Garis cyan | Jalur NavMesh yang sedang ditempuh musuh |
| Teks di atas kepala | `State`, `Target`, dan 3 skor utility tertinggi |
| Bola hijau / merah di lantai | Cover point tersembunyi dari player / terekspos |

F1 juga bisa dipakai saat game di-pause (Esc), jadi isi "pikiran" AI bisa dibaca dengan tenang.

**Scene uji:** `AISandbox.unity` memuat satu level tanpa alur game (ubah `levelNumber` di komponen AISandbox). `Sandbox.unity` dipakai untuk mencoba gerak dan senjata.

---

## 15. Cara build & tes

- **Membangun ulang konten:** menu **Razef → Build → Data Assets / Prefabs / Levels / UI Art / UI Pages / UI / Game Scene / Main Menu Scene**. Urutannya sama seperti daftar ini kalau semuanya mau dibangun dari nol. Builder prefab bekerja di scene sementara, jadi scene yang sedang dibuka tidak ikut berubah.
- **Menjalankan tes:**
  - Menu **Razef → Run EditMode Tests** (hasilnya ditulis ke `Temp/razef-test-results.txt`), atau
  - Window → General → Test Runner → EditMode → Run All.
  - Simpan scene dulu: kalau ada scene yang belum disimpan, runner menolak jalan supaya Unity tidak tertahan oleh dialog "Scene(s) Have Been Modified".
- **Build:** File → Build Profiles. Daftar scene: `MainMenu.unity` (index 0) lalu `Game.unity` (index 1). Hasil build disimpan di `Builds/`.
- **Build Windows ikut di-commit:** `Builds/Windows` masuk repo lewat Git LFS, jadi siapa pun yang pull bisa langsung main dengan membuka `Builds/Windows/RazefRevengeJourney.exe` (perlu Git LFS terpasang sebelum clone/pull). Folder `*_BackUpThisFolder_ButDontShipItWithYourGame` (simbol debug) dan build WebGL tetap diabaikan. Setiap build ulang menambah isi LFS, jadi commit build hanya saat ada versi yang siap dimainkan.
- **WebGL tanpa shadow:** WebGL memakai quality **Mobile** (`Mobile_RPAsset`). Shadow lampu utama di aset itu **dimatikan**: kalau menyala, setiap objek 3D gagal digambar di browser (`GL_INVALID_OPERATION: Mismatch between texture format and sampler type`), dan scene game tampil hitam (hanya HUD dan partikel yang terlihat). Build Windows (quality PC) tetap memakai shadow. Dijaga oleh tes `WebGlQuality_HasNoMainLightShadows`.
- **Menjalankan build WebGL:** build memakai kompresi Brotli, jadi harus dibuka lewat server HTTP yang mengirim header `Content-Encoding: br` untuk file `.br`. Membuka `index.html` langsung dari folder tidak bisa.

---

## 16. Audio

File ada di `Assets/_Game/Audio/`: `Music/`, `Ambience/`, dan `SFX/Kenney RPG/` (berikut lisensi CC0-nya).

**Musik** (slider **Musik**). Pergantian lagu memakai crossfade 1,2 detik, dan musik tetap berlanjut saat pindah scene.

| Saat | Lagu |
|---|---|
| Main menu | *Spooky Dungeon* (Memoraphile), volume 0,7 |
| Safe Room dan semua level | `dungeon_ambient_1` (ambience dungeon), volume 0,8. Tidak diulang dari awal saat Ulang Run |
| Victory | *Spooky Dungeon* |
| Game Over | musik memudar ke senyap |

**Efek** (slider **Efek**). Semua dari Kenney RPG Audio. Setiap suara punya beberapa variasi yang tidak diputar dua kali berturut-turut, dengan pitch sedikit acak [Asumsi].

| Kejadian | Suara |
|---|---|
| Langkah kaki (setiap 1,6 unit berjalan, tidak saat dash) | `footstep00–09` |
| Dash | `cloth1–4` |
| Serangan: Tinju, Pedang, Tombak, Busur | `handleSmallLeather`, `drawKnife`, `knifeSlice`, `clothBelt` |
| Palu (sejak 2026-12-15) | `light_impact`, mulai dari awal dentumannya (detik 0,25) dan diputar **0,05 s sebelum pukulan mendarat** (`GameSounds.HammerLead`), karena buffer audio Unity (1024 × 4 sampel) menunda bunyi beberapa puluh milidetik. Kalau serangan batal (dodge, mati, ganti senjata), suaranya ikut batal. Dengan Earthquake atau Berserker Smash: `heavy_impact`, diputar saat ayunan mulai, karena dentumannya datang 0,34 s kemudian, pas dengan windup palu 0,35 s |
| Tongkat (sejak 2026-12-15) | `light charge` (atau `overcharge` dengan buff Overcharge) saat mulai cast, dipercepat supaya puncaknya pas saat bola api keluar; `boom` saat bola api meledak |
| Serangan player mengenai musuh | `chop` |
| Musuh mati | `bookPlace1–3` |
| Player terluka | `dropLeather` |
| Pintu keluar terbuka (setelah memilih di Altar) | `metalLatch` |
| Masuk pintu ke ruangan berikutnya | `doorOpen_1–2` |
| Altar Grimoire membuka panel pilihan | `bookOpen` |
| Geser dan ambil kartu | `bookFlip1–3`, `bookClose` |
| Pindah dan pilih menu (keyboard maupun mouse) | `metalClick`, `beltHandle1–2` |

**Volume Utama** mengatur semuanya lewat `AudioListener.volume`.

**Catatan teknis:**
- Pembagian suara disimpan di `Assets/_Game/Resources/AudioLibrary.asset`, dan bisa diganti di Inspector. Menu `Razef/Build/Audio` mengatur setting import dan **hanya mengisi slot yang kosong**, jadi suara yang diganti manual tidak tertimpa.
- Musik dan ambience di-stream (Vorbis), supaya WAV 6 MB tidak dimuat penuh ke memori. Efek dimuat di awal (mono, Vorbis).
- Semua suara 2D, karena kamera selalu dekat di belakang bahu pemain dan ruangannya kecil.
- Audio tetap berjalan saat game di-pause.

---

## 17. Karakter

Model dan animasi dibuat oleh `CharacterBuilder` (dipanggil `Razef/Build/Prefabs`). File paket vendor tidak diubah, kecuali flag loop pada beberapa klip goblin.

| Karakter | Model | Material | Catatan |
|---|---|---|---|
| Player | Battle Wizard Poly Art | tekstur Standard, dijadikan URP | Senjata dipasang di tulang tangan kanan/kiri |
| Vanguard | Golem (Kevin Iglesias, *Humanoid Giant*) | URP bawaan paket | Tinggi model 1,15× hitbox, supaya terasa sebagai tank |
| Vanguard Elite | Golem yang sama | tint merah | |
| Shooter | Mini Legion Lich | tekstur **HP** (`freeUV.png`) | Tinggi model 0,85× hitbox: tudung dan bahunya membuat Lich terlihat besar, jadi dikecilkan supaya sedikit lebih pendek dari golem |
| Flanker | Goblin | URP bawaan paket | Membawa pedang dan perisai |
| Naga (Level 6) | TerrorBringer merah | tekstur HP | Tinggi model 1,75× hitbox (hitbox 5 m), lihat §18 |

**Ukuran yang terlihat** (diukur dari samping, pose idle): Goblin ±1,7 m < Player ±2,1 m < Lich ±2,3 m < Golem ±2,5 m < Golem Elite ±2,8 m < Naga ±4,9 m. Pengecekan visualnya: `DevTools.CaptureCharacterLineup()` menaruh semua karakter berjajar dan menyimpan screenshot di `Temp/Captures/`.

**Animasi.** Satu Animator Controller per karakter, di `Art/Animators/`:
- `Locomotion`: musuh memakai blend idle → jalan → lari berdasarkan kecepatan NavMeshAgent. Player memakai blend 2D 8 arah (di bawah).
- `Attack`: dipicu saat serangan dimulai. Untuk musuh, kecepatannya disesuaikan supaya klip selesai dalam durasi serangan (0,5×–3×). Player punya tiga klip serangan, dipilih per senjata (`WeaponDefinition.attackAnimation`): `Attack01` tebasan (Tinju, Pedang), `Attack02Start` tusukan (Tombak, Panah, Tongkat), dan `Attack04` hantam lantai (Palu) (2026-12-06). Setiap klip punya titik mulai dan titik hantam (waktu klip yang dinormalkan, diukur dari tangan kanan): `Attack01` 0,25 → 0,53, `Attack02Start` 0,55 → 0,90, `Attack04` 0 → 0,48. Transisi ke klip mulai dari titik mulai (`offset`), dan `AttackSpeed` = (hantam − mulai) × panjang klip ÷ ancang-ancang (0,5×–3×), jadi tangan sampai di titik hantam tepat saat damage terjadi. Diukur di Play mode: damage pada ancang-ancang ±0,01 s; tangan pedang/tinju paling depan 0,02 s setelahnya, tusukan tombak penuh dari 0,14 s sampai 0,22 s, dan palu di titik terendah dari 0,34 s sampai 0,44 s.
- `Hit`: saat terkena damage.
- Khusus player, loncat dan dodge di layer dasar: `Airborne` (blend `JumpUp` saat naik dan `JumpAir` saat turun, dari parameter `VerticalSpeed`), `Land` (`JumpEnd`, dilewati cepat kalau player langsung berlari), dan `Dodge` (pose `JumpUp`). Pose loncat baru muncul setelah 0,1 detik di udara atau saat naik, jadi melangkah di sambungan lantai tidak memunculkannya (`CharacterAnimator.ShowAirborne`). Suara langkah tidak diputar selama di udara, dan sekali saat mendarat.
- Khusus player, `Attack` dan `Hit` diputar di layer kedua `UpperBody` (mask Humanoid: badan, kepala, lengan, jari; kaki tidak). Jadi kaki tetap lari saat player menyerang atau terkena hit sambil bergerak. Layer ini diam di state kosong `Empty`, sehingga layer dasar terlihat. `Die` tetap seluruh badan, dan saat mati layer atas langsung kembali ke `Empty`.
- `Die`: saat mati.

Golem tidak punya animasi mati, jadi memakai `die` milik Lich (retarget Humanoid).

**Animasi lari player (anti *foot sliding*, 2026-11-19).** Player selalu menghadap kamera, jadi ia juga lari mundur dan menyamping. Paket wizard hanya punya *jalan* ke samping/mundur (kaki bergerak 0,4–0,75 m/s), padahal player bergerak 5 m/s, jadi kakinya meluncur seperti di atas es (terukur di game: kaki yang menapak bergeser 4,5 m/s saat ke kiri/kanan dan 3,9 m/s saat mundur). Sekarang:
- 8 arah: depan = `BattleRunForward` wizard; mundur = klip yang sama diputar terbalik; kiri/kanan dan diagonal depan = lari *Humanoid Giant* (Kevin Iglesias, paket golem) yang di-retarget ke wizard; diagonal belakang = lari diagonal depan yang diputar terbalik.
- `CharacterBuilder` mengukur kecepatan kaki tiap klip (`FootSpeed`: kaki yang menapak bergeser ke belakang secepat badan maju), lalu menaruh klip pada arah geraknya dan mengatur `timeScale` supaya semua klip membawa badan tepat 5 m/s (Move Speed dasar).
- Parameter `MoveRate` = kecepatan sebenarnya ÷ 5, dibatasi 0,5–1,6, mengatur kecepatan putar seluruh state. Jadi kaki tetap pas saat Move berubah karena senjata atau buff (misalnya Palu 4 m/s → 0,8×; Panah + Agility Draw 7,5 m/s → 1,5×). Saat diam, idle diputar 1×.
- Kecepatan diambil dari gerak CharacterController yang sebenarnya, jadi saat player mendorong dinding animasinya diam (tidak lari di tempat).
- Hasil ukur di game (8 arah, 5 m/s): kaki yang menapak bergeser 0,06–0,5 m/s, sebelumnya 3,2–5,1 m/s.
- Lari samping si raksasa memutar pinggul ±68° ke arah lari (*crossover run*). `AimLook` (di model player) memutar balik tulang punggung sebesar putaran pinggul itu setelah Animator berjalan (`LateUpdate`), jadi dada dan busur tetap menghadap crosshair sementara kaki lari ke samping. Yang dibatalkan hanya putaran pinggul, jadi gerakan badan saat mengayun tetap utuh. Badan juga sedikit condong mengikuti pitch kamera (35%, maks 20°). Look-at IK bawaan Humanoid tidak cukup karena batas otot tulang punggung hanya sekitar 40°.
- Hasil ukur arah bahu terhadap kamera: strafe kanan/kiri 60°/−46° → −10°/17° (rata-rata satu langkah); saat menembak sambil strafe 27–37° → −2° sampai −12°. Saat game di-pause, putarannya tidak menumpuk.
- Kaki saat menembak sambil strafe: sebelumnya meluncur ±10 m/s (animasi serangan menimpa kaki), sekarang 0,01–0,11 m/s.

**Mati.** AI, collider, dan hitbox musuh langsung hilang seperti sebelumnya, jadi hitungan kill dan pintu tidak berubah. Modelnya dilepas sebagai *corpse* yang memainkan animasi mati selama 1,8 detik, lalu hilang. Waktunya dihitung dengan waktu unscaled, supaya tetap berjalan saat layar Victory atau Game Over mem-pause game [Asumsi].

**Telegraph.** Material karakter memakai emission. Selama ancang-ancang serangan melee, `EnemyAttack` menyalakan emission putih di semua renderer model.

**Senjata player.** Mount senjata dipasang di tulang tangan, dengan rotasi yang mengikuti arah badan saat pose idle. Karena itu, offset dan rotasi pegangan senjata dari tim tetap bisa dipakai. Ukuran senjata di tangan diatur oleh `holdScale` di aset senjata. Busur memakai 1,0 (panjang ±1,56 m, sedikit lebih pendek dari karakter ±2 m). Sebelumnya 1,8 membuat busur setinggi 2,8 m, lebih tinggi dari wizard (2026-11-19). Sejak kamera over-the-shoulder, tongkat memakai 0,95 (±1,8 m, kira-kira setinggi bahu) dan tombak 1,12 (±2,2 m, sedikit di atas kepala). Sebelumnya keduanya 1,9 (±3,6 m dan ±3,7 m, disetel untuk kamera top-down) (2026-12-06). Pedang memakai 1,1 (±1,17 m). Sebelumnya 2,0 (±2,1 m), sehingga ujungnya menembus lantai saat menebas dan jejak ayunannya tersembunyi (2026-12-08). Ayunan prosedural `PlayerWeaponVisual` dimatikan (`proceduralMotion = false`) untuk attack tunggal saat animasi skeletal tersedia, namun saat buff `dual_wield` aktif pada pedang, pedang kedua di off-hand diayunkan secara prosedural dalam gerakan tebasan silang (cross-slash) sinkron dengan tangan utama. **VFX untuk kamera bahu (2026-12-08, [spec](superpowers/specs/2026-12-08-vfx-senjata-kamera-bahu-design.md)).** Efek lama dibuat untuk kamera top-down. Dari belakang bahu, sabit pedang melingkari pinggang, ledakan palu menutupi setengah layar, dan bentuk transparan `AttackFlash` di lantai menghalangi pandangan. Sekarang `AttackFlash` dihapus. Senjata melee (Tinju di kedua tangan, Pedang, pedang kedua Dual Wield, Tombak, Palu) mendapat jejak ayunan (`WeaponTrail`, `TrailRenderer` di ujung senjata). Ujung senjata dihitung dari bounds mesh di ruang mesh itu sendiri: ujung sumbu terpanjang yang terjauh dari pegangan. Jejak menyala dari 40% ancang-ancang sampai 0,08 s setelah hantaman [Asumsi], dan langsung padam kalau player dodge atau mati sebelum hantaman (serangan batal). Jejaknya selebar 0,25 m, berumur 0,2 s, dan memakai material tanpa tekstur (`M_VFX_Trail`, alpha blend). Warnanya warna senjata dengan kecerahan penuh dan saturasi minimal 0,45 (`TrailTint`), atau warna buff terakhir. Sabit `VFX_SwordSlash_Clean` dan cakar `VFX_ClawSwipe` tidak dipakai lagi (prefabnya dibiarkan di project). Percikan di titik kena tetap dari `hitVfxPrefab`. Batasannya: tebasan pedang (`Attack01`) adalah tebasan vertikal tepat di depan dada, jadi dari kamera tepat di belakang sebagian besar jejaknya tertutup badan. Jejak terlihat jelas saat kamera agak ke samping. Sejak langkah 5 pedang menebas menyamping (lihat pose prosedural di bawah). Untuk senjata tongkat sihir (MagicProjectile), titik asal serangan dan visual effect dihitung dari posisi ujung tongkat (berdasarkan kalkulasi shape mesh tongkat dan tubuh player) dengan efek cast charge glint saat casting delay dan magic muzzle burst saat projectile meluncur. Untuk senjata palu (Radial), ancang-ancangnya 0,35 detik (`windup`, dulu konstanta `HammerSwingDelay`) dan animasinya `Attack04` (hantam lantai): event `AttackStarted` memicu animasi saat klik kiri ditekan, dan damage beserta efek hantaman tanah (`CFXR2 Ground Hit`) dieksekusi saat palu membentur tanah di t = 0,35 detik. Sejak 2026-12-08, efek hantaman tanah muncul di titik kepala palu menyentuh lantai dengan skala tetap 0,8 (sebelumnya 2,0 dan 4,0 di kaki player, menutupi setengah layar). Area serangan ditunjukkan cincin tipis di lantai (`GroundRing`) dengan jari-jari = radius AoE (3,5 m, atau 7 m dengan Earthquake), yang memudar dalam 0,3 s. Untuk senjata tombak (Pierce), visual effect memakai aset `Slash Effects FREE` karya Matthew Guz yang dibangun menjadi `VFX_SpearThrust_Clean`. Material paket itu memakai shader Built-in `Particles/Standard Unlit` yang tidak dirender URP, sehingga sejak 2026-12-06 `VFXBuilder.UrpParticleCopy` membuat salinan URP (`Art/Materials/VFX/URP_*.mat`, tekstur, warna, dan blend sama) dan file vendor tidak diubah. Efeknya: efek menggunakan berkas laser ribbon 3D lurus memanjang ke arah depan (+Z) dengan lebar sempit (0,35 m) tepat di dalam batas lebar pierce 1,0 m dan jangkauan 4,5 m dasar. Sejak 2026-12-08 sinar tusukan muncul dari ujung tombak saat hantaman, jadi tidak tertutup badan, dan panjangnya tetap berakhir di batas Range (skala = (Range − jarak ujung) ÷ 4,5). Di ujung jangkauan tusukan diletakkan partikel percikan tajam (`Hit`), gelombang kejut cincin (`Shockwave`), dan kilau bintang ujung tombak (`Tip_Star`), serta letupan energi pelepasan (`Muzzle_Flash`) di dekat posisi player. Panjang efek diskalakan secara dinamis proporsional terhadap `Range` (misalnya memanjang hingga 7,875 m saat buff `long_reach` aktif dengan warna aura ungu). **Pose busur dan tebasan pedang prosedural (2026-12-08, [spec](superpowers/specs/2026-12-08-pose-busur-dan-tebasan-pedang-design.md)).** Project tidak punya animasi memanah atau tebasan menyamping, dan tidak ada waktu mencari aset, jadi lengan digerakkan dengan kode: `ArmPose` di model player, IK dua tulang setelah `AimLook` dan `TurnInPlace`. Waktunya berjalan sesuai kecepatan Animator, jadi ikut beku saat hit-stop. Saat player mati, pose lepas dalam 0,2 s. Saat diam atau jalan, busur ada di pegangan lama di tangan kanan dan ikut gerak tangan. Saat membidik, menarik tali, dan selama 0,6 s setelah menembak, busur pindah ke tangan kiri (`heldInLeftHand`, hanya busur) dan berdiri tegak. Saat busur naik, badan berputar 60° seperti kuda-kuda pemanah, lengan kiri hampir lurus ke crosshair, dan busur dimiringkan 45°. Tali busur (`LineRenderer`) ditarik tangan kanan sampai depan bahu kanan, dan ada anak panah di tali selama tali tertarik. Saat lepas, tali langsung lurus, lalu ditarik lagi 0,12 s kemudian kalau masih membidik. Anak panah keluar dari ujung anak panah di busur menuju titik crosshair. Pedang menebas menyamping: tangan ditarik ke kanan (+100°), menyapu ke depan tepat saat hantaman, lalu terus ke kiri sampai −80°. Badan ikut berputar 30% dari sudut tangan, jadi jejak ayunan terlihat dari belakang. Tombak diluruskan ke arah bidik selama tusukan, karena klip tusukan mengarahkan bilahnya ke lantai, jadi VFX tusukan keluar dari ujung setinggi dada. Dodge membatalkan tarikan tali, tebasan, dan pelurusan tombak. Batasannya: dari tepat di belakang bahu, pegangan dan ujung bawah busur tetap tertutup badan. Yang terlihat hanya ujung atas busur dan talinya di kanan tudung.

**Konfirmasi kena (2026-12-08, [spec](superpowers/specs/2026-12-08-konfirmasi-kena-design.md)).** Sebelumnya kena hanya ditandai percikan, suara, dan animasi Hit musuh, sehingga tembakan jarak jauh hampir tidak terasa dan pukulan palu terasa seringan tinju. Sekarang setiap kena yang memberi damage menaikkan `PlayerCombat.HitLanded` (target, damage, apakah membunuh, dan senjata saat serangan ditembakkan). (1) **Tanda di crosshair** (`HitMarkerView`, anak crosshair sehingga ikut tersembunyi saat pause): empat garis diagonal berbentuk X dengan tepi gelap. Kena biasa berwarna krem dan hilang dalam 0,2 s; kena yang membunuh berwarna merah, 1,4× lebih besar, dan hilang dalam 0,4 s. Kena biasa di frame yang sama tidak menimpa tanda kill [Asumsi]. (2) **Musuh berkedip putih** 0,1 s saat menerima damage. Kedipan memakai emission yang sama dengan telegraph (`EnemyAttack.GlowColor`) dan memudar ke warna telegraph saat itu, jadi telegraph yang aktif tidak hilang [Asumsi]. Kena yang membunuh tidak berkedip, karena mayat dilepas dan komponennya dihancurkan saat itu juga, sehingga mayat akan tetap putih. (3) **Hit-stop lokal** (`HitStop`): saat ayunan melee kena, animasi player dan musuh yang kena berhenti sebentar (`WeaponDefinition.hitStop`: Tinju 0,03 s, Pedang dan Tombak 0,05 s, Palu 0,09 s, senjata jarak jauh 0) [Asumsi]. `Time.timeScale` tidak disentuh karena dimiliki `ModalStack` (pause, pilihan, layar akhir); damage, cooldown, gerak, dan jejak ayunan tetap berjalan, jadi waktu hantaman berikutnya tidak bergeser. Beberapa musuh dalam satu ayunan tidak menumpuk durasinya. Begitu game berhenti (pause, pilihan, layar akhir), semua animator langsung dilepas, supaya animasi mati di balik layar Game Over atau kemenangan tidak beku. (4) **Palu menggetarkan kamera** 0,08 m selama 0,15 s sekali per ayunan yang kena (`hitShake`) [Asumsi].

---

## 18. Level 6: boss naga [Tambahan]

Level tambahan setelah Level 5 (keputusan tim 2026-10-20). Tidak ada di GDD, jadi **semua angka di bawah [Asumsi]**, disetel untuk build akhir player. Angka bisa diubah di `Data/Enemies/Enemy_Dragon.asset` (bagian `boss` dan `tuning`).

**Alur.** Setelah Level 5 ada MathGate terakhir dengan Threat "1 Boss". Boss dihitung terpisah, bukan sebagai Melee. Level 6 hanya berisi naga, dan Victory muncul saat naga mati. HUD menampilkan `LEVEL n / 6`, ditambah **bar HP boss** di bawah tengah layar selama pertarungan.

**Naga.** Model TerrorBringer merah (FourEvilDragonsHP, tekstur HP):
- tinggi ±4,9 m (lebih dari 2× player). Hitbox kapsul setinggi 5 m dengan radius 1,25 m (`scale` 2,5);
- HP 700, kecepatan 3;
- pandangan 360° sejauh 60 m (selalu tahu posisi player, kecuali terhalang);
- knockback dari senjata player hanya 15%;
- **serangan melee player diukur sampai permukaan badannya**: jangkauan senjata ditambah radius badan (1,25 m), bukan toleransi 0,4 m seperti musuh lain. Tanpa ini, Tinju hampir tidak bisa mengenai naga, karena hitbox naga menahan player sebelum cukup dekat ke pusatnya. Aturan ini hanya berlaku untuk badan berradius lebih dari 1 m, jadi Level 1–5 tidak berubah.

**Serangan.** Setiap serangan menampilkan garis telegraph merah di lantai (kerucut atau lingkaran) dan cahaya putih di badan selama windup. Arah serangan dikunci saat windup dimulai, jadi player bisa menghindar dengan keluar dari area atau dodge (kebal). Damage tertahan oleh pilar (layer Obstacle).

| Serangan | Damage | Area | Windup | Cooldown | Lainnya |
|---|---|---|---|---|---|
| Cakar | 22 | kerucut 120°, 4,5 m | 0,5 s | 1,6 s | |
| Napas api | 18 | kerucut 60°, 10 m | 0,9 s | 4 s | VFX api dari mulut naga |
| Hentakan sayap | 10 | lingkaran 6 m | 0,6 s | 5 s | knockback 12 (±3 m) |

Jangkauan diukur dari pusat naga. Saat naga diperbesar, jangkauannya ikut naik (sebelumnya 3,5 / 8 / 4,5 m), supaya serangan tetap keluar dari badannya. Naga mendekat sampai 70% jangkauan cakar (3,15 m dari pusat), jadi tidak berdiri menembus player.

**Fase 2** (HP < 50%, sekali):
- naga mengaum 1,6 detik;
- windup ×0,8 dan cooldown ×0,7;
- napas api meninggalkan **3 genangan api** di sepanjang kerucutnya: radius 1,2 m, 8 damage/detik, 4 detik.

**AI: Utility AI + FSM** (`DragonScorer`, state `BossChaseState` dan `BossStrikeState`). Naga membaca stat player saat ini:

| Aksi | Skor |
|---|---|
| Chase | 0,4 kalau sadar |
| Cakar | 0,8 + 0,15 × (1 − HP player). Makin agresif kalau player lemah |
| Napas api | 0,7, +0,2 kalau player **ranged**, +0,1 kalau player di luar jangkauan cakar |
| Hentakan sayap | 0,55 + 0,35 × ancaman melee. Ancaman melee = 0 untuk player ranged; untuk player melee naik dari 0 di damage 15 sampai 1 di damage 35 |

Jadi build melee yang memukul keras akan didorong menjauh, build ranged diserang dengan napas api, dan player yang HP-nya rendah dikejar dengan cakar. Setiap serangan punya cooldown sendiri. Skor hanya dihitung kalau serangan siap dan player dalam jangkauan.

**F1** menampilkan state naga (CHASE, CLAW, FIRE BREATH, WING GUST, ditambah "(ENRAGED)" di fase 2), target, dan 3 skor utility tertinggi, sama seperti musuh lain.

**Arena.** Ruangan terbuka dengan 4 pilar (`Level_6`). Pilar dipakai untuk berlindung dari napas api. Dekorasinya ada di `Prefabs/Levels/Dressing/Level_6_Dressing.prefab`, bertema Inferno World (lihat §11 tentang dressing).
- **Ukurannya 1,5× ruangan lain: 39 × 30 m, dinding 4,5 m.** `LevelPrefabBuilder` memberi Level 6 `Scale = 1,5`. Greybox (lantai, dinding, pilar 2,4 m), pintu, dan dressing diperbesar bersama, jadi collider dan art tetap pas. Posisi spawn player, spawn naga, patrol, dan Altar ikut bergeser keluar. Ukuran karakter, Altar, dan jarak cover point tetap.
- Dressing disimpan dalam ukuran ruangan standar dan baru diperbesar saat dipasang di level. Kalau tim mengedit `Level_6_Dressing`, pakai koordinat ruangan biasa (x −13..13, z −10..10). Jangkauan lampu ikut dikali 1,5, karena range lampu tidak ikut skala transform.
- Kamera mundur 1,25× di Level 6 (`LevelRoot.cameraZoom`), supaya naga dan arena terlihat. Level lain tetap 1×.

**Efek:** napas api dan genangan api dibuat `BossBuilder` (`Razef/Build/Boss`) dengan material partikel Additive sendiri (`M_VFX_Fire`). Hentakan sayap memakai `CFXR2 Ground Hit`. Corpse musuh dibersihkan saat level di-unload.

**Animasi naga:** jalan dan lari, `Claw Attack` (cakar), `Flame Attack` (napas), `Defend` (hentakan sayap), `Scream` (auman fase 2), `Get Hit`, dan `Die`.

---

## Riwayat perubahan

- **2026-10-13**: desain awal disetujui (full loop, satu scene + level prefab, tangan kosong/Tinju, Debug Mode berbasis LineRenderer).
- **2026-10-13**: prototype selesai. Perubahan selama implementasi:
  - Batas HOLD Vanguard diturunkan 0,6 → 0,5, agar sesuai contoh Berserker Smash di GDD.
  - Search kini berlaku setiap kali Line of Sight putus, termasuk saat musuh sadar lewat squad.
  - Shooter melakukan kiting saat Flee.
  - Vanguard yang tidak memegang token mengepung di jarak 3.
  - Flanker mendekat dari belakang begitu serangannya siap.
  - Serangan melee mendapat toleransi 0,4 unit (jangkauan dihitung sampai badan target, bukan pusatnya).
- **2026-10-14**: perbaikan dari code review:
  - Pause menu dan panel pilihan tidak bisa lagi saling "membuka waktu" (ModalStack).
  - "Level bersih" diselesaikan di akhir frame, sehingga kalau player mati di frame yang sama dengan musuh terakhir, hasilnya selalu Game Over (tanpa heal dan tanpa Victory).
  - Shooter yang terpojok menembak alih-alih membeku.
  - Serangan melee, Palu, dan ledakan Tongkat **terhalang dinding/cover**, supaya cover Shooter berarti.
  - Safe Room punya tombol "Tetap Tangan Kosong".
  - Ray aim bernilai NaN diabaikan.
  - Patrol meminta path ulang kalau path-nya hilang.
  - Total tes: 181.
  - Run In Background dinyalakan.
- **2026-10-14**: UI overhaul "Lab Alkemis Malam" ([spec](superpowers/specs/2026-10-14-ui-overhaul-design.md)):
  - Scene baru **MainMenu** (Mulai, Cara Main, Pengaturan, Kredit, Keluar) dengan siluet alkemis, kabut, dan partikel cahaya.
  - **Jeda** baru (Lanjutkan, Cara Main, Pengaturan, Ulang Run, Menu Utama, Keluar) dengan baris status run.
  - Panel MathGate / Safe Room didesain ulang: semua isi kartu rata tengah, stat berubah satu per baris, dan navigasi keyboard.
  - Game Over / Victory baru dengan epitaf acak, tabel run, dan tombol Coba Lagi / Menu Utama.
  - Pengaturan tersimpan (PlayerPrefs): layar, resolusi, kualitas, tiga volume, dan F1 saat mulai.
  - HUD baru dan halaman Kredit.
  - Perbaikan dari review akhir:
    - Tombol gerak (WASD) yang masih ditahan saat menu terbuka tidak lagi menggeser pilihan.
    - Enter tidak lagi ikut menyerang (binding Enter dihapus dari Attack). Serang hanya dengan klik kiri.
    - Kursor mouse yang diam di tengah layar tidak lagi "mencuri" pilihan default saat pause atau panel terbuka. Hanya gerakan mouse yang dihitung sebagai hover.
    - Resolusi tersimpan yang tidak tersedia lagi kini juga ditampilkan sebagai resolusi saat ini.
    - Empat kartu MathGate menyempit (minimal 300 px) agar muat di layar 4:3 dan 5:4.
    - Jarak huruf judul kini rata. Kerning TMP mengabaikan letter-spacing, jadi teks yang di-spasi tidak memakai kerning.
  - Build Windows dan WebGL berhasil.
  - Total tes: 243.
- **2026-10-17**: revisi UI ([spec](superpowers/specs/2026-10-17-ui-revisions-design.md)):
  - Opsi **bahasa Inggris** di Pengaturan. Semua teks pemain diterjemahkan, termasuk nama senjata, buff, musuh, dan label stat.
  - Main menu: tulisan "ETS Gim Cerdas" dihapus dari footer, tinggal versi game. Sub-judul menjadi "◆ JOURNEY ◆".
  - Semua em-dash di teks in-game diganti.
  - Cara Main: "Pilih kartu MathGate" menjadi "Pilih kartu".
  - Kredit: baris lisensi font dihapus.
  - Narasi petualangan di layar pilih senjata Safe Room dan Altar Grimoire.
  - Layar Victory baru "Fajar Emas" (sinar berputar, laurel, judul emas berkilau, plakat, animasi masuk yang bisa dilewati).
  - Build Windows dan WebGL berhasil.
  - Perbaikan dari review akhir: klik yang melewati animasi Victory tidak lagi ikut menekan tombol di bawah kursor (tombol hanya bereaksi pada klik yang ditekan saat tombol sudah aktif).
  - Total tes: 278.
- **2026-10-18**: art level dipisah dari builder.
  - Tim menambahkan art dungeon (DungeonModularPack, Multistory Dungeons 2, Blue Olive Studio), model senjata (PurePoly), dan VFX (Cartoon FX Remaster, Free Slash VFX).
  - Dekorasi level dipindah ke `Prefabs/Levels/Dressing/`, yang tidak pernah ditulis builder. Jadi `Razef/Build/Levels` tidak lagi menimpa hasil hiasan. Posisi semua objek dekorasi sama persis seperti sebelum dipindah.
  - Dinding ruangan kembali ada sebagai collider tak terlihat di layer Obstacle. Sebelumnya panah dan bola sihir menembus dinding luar, karena dinding dungeon pengganti ada di layer Default.
  - Total tes: 294.
- **2026-10-18**: audio.
  - Musik main menu dan Victory (*Spooky Dungeon*), ambience dungeon di dalam game, dan efek dari Kenney RPG Audio untuk senjata, gerak, pintu, Altar, kartu, dan menu (§16).
  - Slider Musik dan Efek kini benar-benar mengatur volume (sebelumnya hanya Volume Utama yang berfungsi).
  - Total tes: 301.
- **2026-10-20**: model karakter (§17).
  - Player: wizard. Vanguard dan Elite: golem (Elite merah). Shooter: Lich. Flanker: goblin.
  - Animasi jalan, serang, kena, dan mati. Musuh meninggalkan corpse yang beranimasi mati.
  - Telegraph serangan memakai emission di model, menggantikan kedipan kapsul.
  - Senjata dipegang di tangan wizard.
  - Total tes: 321.
- **2026-10-20**: Level 6, boss naga (§18).
  - MathGate terakhir setelah Level 5, dan Victory dipindah ke setelah boss kalah.
  - Naga: Utility AI + FSM dengan cakar, napas api, dan hentakan sayap. Ada telegraph di lantai dan fase 2 dengan genangan api.
  - Bar HP boss di HUD. Arena bertema Inferno World dengan 4 pilar untuk berlindung.
  - Player bisa terkena knockback.
  - Total tes: 348.
- **2026-10-20**: sisa greybox diganti (§10).
  - Altar Grimoire (mimbar, buku terbuka, candelabra), pintu slab batu, dan proyektil bola partikel.
  - Ikon senjata di HUD.
  - Objek yang menghalangi pandangan kamera ke player tidak dirender (hanya bayangannya).
  - Material Blue Olive yang pink diganti salinan URP metallic.
  - Total tes: 375.
- **2026-10-20**: perbaikan build WebGL.
  - Scene game di WebGL tampil hitam karena shadow lampu utama di quality Mobile. Shadow itu dimatikan khusus untuk quality Mobile (§15), dan build Windows tidak berubah.
  - Build WebGL dicek di browser: main menu, Safe Room, panel pilih senjata, dan Level 1 dengan golem tampil normal tanpa error di console.
  - Total tes: 376.
- **2026-10-20**: build Windows ikut di-commit lewat Git LFS (§15), supaya repo yang di-pull langsung bisa dimainkan.
- **2026-10-20**: ukuran karakter dan arena boss.
  - Shooter (Lich) dikecilkan (0,85× hitbox), jadi sekarang sedikit lebih pendek dari golem.
  - Naga diperbesar ±2,2× (±4,9 m, hitbox 5 m). Jangkauan serangannya naik: cakar 4,5 m, napas api 10 m, hentakan sayap 6 m. VFX napas api juga keluar dari mulut yang lebih tinggi.
  - Arena Level 6 diperluas 1,5× (39 × 30 m), dan kamera di Level 6 mundur 1,25×.
  - Serangan melee player ke badan besar (naga) diukur sampai permukaan badannya.
  - Total tes: 378.
- **2026-10-21**: perbaikan setelah dekorasi level baru dari tim.
  - Mesh prop Inferno yang dipakai collider kini Read/Write, supaya NavMesh di build sama dengan di Editor (sebelumnya musuh bisa menembus prop itu di build).
  - Lilin Blue Olive di dressing memakai salinan URP, supaya tidak tampil pink.
  - Collider di prop Altar dihapus di semua level (Altar dipakai lewat jarak, sama seperti sebelumnya).
  - Menara, sumur, kolom besar, dan batu besar di Level 6 dipindah ke layer Obstacle, jadi bisa dipakai berlindung dari napas api dan menahan proyektil.
  - Catatan: dekorasi baru ada langsung di `Level_X.prefab`, bukan di prefab Dressing. Jangan jalankan `Razef/Build/Levels` sebelum dekorasi itu dipindah ke Dressing, karena builder menimpa file level.
  - Total tes: 386.
- **2026-11-17**: mulai Final Project (EAS), branch `fp-eas`. Kamera over-the-shoulder gaya Skyrim ([spec](superpowers/specs/2026-11-17-over-the-shoulder-camera-design.md)):
  - Kamera orbit di belakang bahu kanan yang maju saat terhalang dinding, menggantikan kamera top-down.
  - Player selalu menghadap arah kamera, bergerak relatif kamera, dan menyerang ke crosshair di tengah layar. Animasi jalan mundur dan ke samping untuk player.
  - Kursor terkunci saat bermain dan bebas saat menu terbuka. Crosshair di HUD.
  - Slider Sensitivitas Kamera di Pengaturan. Teks Cara Main diperbarui. Baris keterangan "Musik dan efek belum terdengar" di Pengaturan dihapus (audio sudah ada).
  - Perbaikan dari review akhir:
    - Ray crosshair dimulai dari kedalaman player, jadi prop atau musuh di antara kamera dan player tidak membuat serangan terbang ke belakang.
    - Ujung lorong pintu ditutup collider tak terlihat (layer Obstacle, `CorridorCap`), jadi kamera tidak keluar level saat pintu terbuka.
    - WebGL: hanya klik yang meminta kunci kursor yang ditahan, jadi serangan tidak terblokir kalau browser lambat mengunci.
  - Total tes: 422.
- **2026-11-19**: mekanik senjata ranged (branch `fp-player-weapons`): panah dan bola sihir terbang ke titik crosshair dalam 3D, bukan sejajar badan. Total tes: 439.
- **2026-11-19**: kamera digeser ke 0,9 m/1,9 m supaya crosshair tidak tertutup bahu dan busur, dan mode bidik dengan klik kanan (zoom ke bahu, FOV 45°) untuk Panah dan Tongkat. Total tes: 448.
- **2026-11-19**: busur di tangan dikecilkan (`holdScale` 1,8 → 1,0, panjang 2,8 m → ±1,56 m) supaya tidak lebih tinggi dari karakter. Tes baru menjaga panjangnya 1,3–1,8 m. Total tes: 449.
- **2026-11-19**: animasi lari player tidak lagi meluncur (*foot sliding*): 8 arah lari (lari samping dari paket Humanoid Giant, mundur = lari depan diputar terbalik), klip diatur dari kecepatan kakinya, dan `MoveRate` mengikuti kecepatan sebenarnya. Total tes: 459.
- **2026-11-19**: serangan dan hit player diputar di layer `UpperBody` (kaki tetap lari saat menyerang sambil bergerak), dan `AimLook` memutar balik tulang punggung supaya dada dan busur menghadap crosshair saat strafe. Total tes: 464.
- **2026-12-01**: upgrade Unity ke 6000.6.10f1. Versi ini tidak lagi mendukung *Material Location: External* pada import FBX, dan 316 model vendor masih memakainya (peringatan kuning "MaterialLocation.External is obsolete"). Menu `Razef/Fix/Embed Legacy FBX Materials` (`FbxMaterialLocationFixer`) memindahkannya ke material embedded dan me-remap ke file `.mat` yang sama, jadi tampilan tidak berubah. Tes `ImportSettingsTests` menjaga supaya tidak muncul lagi.
- **2026-12-01**: loncat (Space) dan dodge pindah ke Shift ([spec](superpowers/specs/2026-11-19-loncat-dan-dodge-design.md)). Gravitasi sungguhan, animasi loncat/mendarat/dodge, trap TrapDoor tidak melukai player di udara, halaman Cara Main diperbarui. Setelah review: double jump (0,8 m) dan air dash (1× per loncatan) ditambahkan atas permintaan, dan `AirTime` diperbaiki (sebelumnya tak hingga selama loncatan). Total tes: 484.
- **2026-12-01**: feedback saat terkena serangan (penunjuk arah, kilatan merah, getaran kamera, denyut HP rendah) dan turn-in-place visual ([spec](superpowers/specs/2026-12-01-feedback-hit-dan-turn-in-place-design.md)). Total tes: 496.
- **2026-12-01**: merapikan temuan kecil review. Mati atau menang di udara langsung turun ke lantai. Dodge di lantai tidak lagi membunyikan langkah tambahan atau berkedip ke pose loncat. Langkah kaki tidak hilang di sambungan lantai. Kamera langsung pindah setelah jaring pengaman jatuh. Langkah tempel ke lantai minimal 0,01 m (fps sangat tinggi). Model tidak melenceng lebih dari 120° saat mouse disentak sambil berlari, dan membeku saat mati. Damage area (kolam api naga, trap) hanya berkilat, tanpa penunjuk arah dan getaran (`DamageInfo.FromArea`). Penunjuk arah langsung terlihat penuh. Total tes: 501.
- **2026-12-06**: audit visual senjata untuk kamera over-the-shoulder, lalu langkah 1 perbaikan. VFX tombak tidak terlihat (shader Built-in di URP), sekarang memakai salinan URP. Partikel cast tongkat dan percikan tinju tampil sebagai kotak karena `M_VFX_Additive` memakai blend premultiply tanpa keyword-nya, sekarang benar-benar additive. Material partikel buff/cast kini dipasang di prefab player, sehingga build tidak lagi bergantung pada `Shader.Find`. Tongkat dan tombak dikecilkan ke ±1,8 m dan ±2,2 m. Total tes: 533.
- **2026-12-06**: langkah 2 perbaikan senjata: animasi serangan per senjata (tebas, tusuk, hantam lantai) dan damage menunggu ayunan sampai di sasaran (ancang-ancang 0,10–0,35 s, §4 dan §17) ([spec](superpowers/specs/2026-12-06-animasi-serangan-per-senjata-design.md)). Dodge selama ancang-ancang membatalkan serangan. Total tes: 548.
- **2026-12-08**: langkah 3 perbaikan senjata: VFX untuk kamera bahu ([spec](superpowers/specs/2026-12-08-vfx-senjata-kamera-bahu-design.md)). `AttackFlash` dihapus. Senjata melee memakai jejak ayunan yang mengikuti animasi. Ledakan palu dipindah ke titik kepala palu dan diperkecil, ditambah cincin radius di lantai. Sinar tombak keluar dari ujung tombak. Pedang dikecilkan ke ±1,17 m. Builder material partikel additive kini benar-benar additive (sebelumnya rebuild akan mengembalikan partikel kotak). Setelah review: ujung senjata dihitung di ruang mesh-nya sendiri (sebelumnya meleset 0,2–0,6 m di samping senjata yang diputar di tangan), dan jejak juga padam kalau player mati di tengah ancang-ancang (sebelumnya tetap menyala di layar Game Over). Total tes: 569.
- **2026-12-08**: langkah 4 perbaikan senjata: konfirmasi kena ([spec](superpowers/specs/2026-12-08-konfirmasi-kena-design.md)). Tanda X di crosshair (merah dan lebih besar saat membunuh), musuh berkedip putih, hit-stop lokal untuk melee (0,03–0,09 s, tanpa mengubah `Time.timeScale`), dan getar kamera untuk palu. Saat dicek di Play mode, tanda krem hampir hilang di atas musuh yang sedang berkedip putih, jadi tiap garis diberi tepi gelap. Self-review menemukan mayat yang tetap putih setelah kena yang membunuh dan animasi mati yang bisa beku di balik layar akhir; keduanya diperbaiki dengan tes. Total tes: 586.
- **2026-12-08**: langkah 5 perbaikan senjata: pose busur dan tebasan pedang prosedural ([spec](superpowers/specs/2026-12-08-pose-busur-dan-tebasan-pedang-design.md)), tanpa aset baru. Busur di tangan kiri, tegak, dengan tali yang ditarik dan anak panah di tali. Pedang menebas menyamping. Saat dicek dari kamera, busur tertutup tudung dan bahu, jadi lengan diluruskan, badan diberi kuda-kuda pemanah 60°, dan busur dimiringkan 45°. Pose juga sempat bergeser saat pause (Animator tetap menulis tulang di `timeScale` 0), jadi `ArmPose` kini menulis pose setiap frame. Total tes: 602.
- **2026-12-08**: perbaikan setelah langkah 5 dicoba. Busur yang tidak dipakai menyerang kembali ke tangan kanan, karena sebelumnya terlihat melayang di tangan kiri saat jalan menyamping. Tombak diluruskan selama tusukan, karena sebelumnya VFX-nya muncul di dekat lantai. Teks HUD yang rusak berasal dari file font TMP yang di-`git restore` saat Editor terbuka. Data font dikosongkan, dan sejak sekarang file font tidak di-restore saat Unity terbuka. Total tes: 603.
- **2026-12-08**: langkah 6 perbaikan senjata: tiga sisa kecil dari langkah 3. (1) Serangan yang batal karena dodge atau mati kini juga mematikan efek cast tongkat dan mengembalikan pose tongkat; sebelumnya kilau cast tetap menyala. (2) Kalau senjata diganti di altar saat ancang-ancang, serangan lama dibatalkan; sebelumnya hantamannya tetap keluar memakai prefab senjata baru dengan tipe serangan lama. Buff baru pada senjata yang sama tidak membatalkan serangan. (3) Logika ancang-ancang dipindah ke kelas `PendingAttack` (kapan serangan jadi, kapan pembatalan diumumkan, hanya sekali), sehingga bisa dites di EditMode. Total tes: 612.
- **2026-12-09**: stat player dan senjata ([spec](superpowers/specs/2026-12-09-tumpukan-buff-dan-slot-senjata-design.md)).
  - Buff yang sama yang diambil berulang kini melemah (setengah dari ulangan sebelumnya), karena tumpukan penuh bisa menghasilkan damage 1.546 dari Palu atau radius Earthquake 28 m.
  - Slot senjata kedua: senjata lama tersimpan beserta buffnya dan bisa ditukar dengan Q / RB.
  - Total tes: 628.
- **2026-12-01**: peningkatan combat musuh dan DDA (§7.5): Shooter telegraph + bidikan prediksi, Flanker patience + retreat, Vanguard bergeser di cincin, jeda token squad, `DifficultyDirector`.
- **2026-12-01**: playtest: musuh berbondong-bondong dan "cuma menang damage". Ditambah Squad Tactician (§7.6): taktik tim (Press/Pincer/Suppress & Advance/Bait & Punish/Regroup), peran dan slot posisi, masuk bertahap, membaca opening player, feint Flanker, burst suppress Shooter, cincin peran. DDA kini mengatur skill squad; rentang damage ±15% → ±5%. Total tes: 497.
- **2026-12-11**: Range Panah dan Tongkat tak terbatas (proyektil terbang sampai kena musuh/dinding), dibedakan lewat kecepatan: panah 35 m/s, tongkat 12 m/s. Kerugian Spread Shot dan Mana Shield pindah dari Range ke Damage (×0,5 / ×0,6). Lantai menghentikan proyektil (bola api meledak di lantai). Total tes: 635.
- **2026-12-11**: Panah tahan-lepas (tarik busur), kombo 3 hit Pedang (hit ke-3 tusukan ×1,5), block + stamina untuk senjata melee (klik kanan / LT, guard break), rasa tukar senjata (animasi, suara, kilatan HUD), dan jangkauan AI 15 m untuk senjata proyektil. Total tes: 675.
- **2026-12-11**: Cincin tarik di crosshair sebagai tanda tarikan busur (mengisi, emas + membesar saat penuh). Total tes: 682.
- **2026-12-12**: Menu Inventory (Tab): dua slot senjata dengan stat akhir dan buff, bisa menukar senjata dari menu. Baris Tab di Cara Main. Total tes: 693.
- **2026-12-12**: Panah 18 damage untuk klik cepat dan 36 untuk tarikan penuh, jeda 0,3 → 0,6 s. Ciri khas senjata: Palu bisa ditahan, Tombak menerjang dari dodge, Tongkat menunjukkan area ledakan, pukulan ketiga Tinju membuat limbung. Petunjuk teknik di kartu Inventory. Total tes: 705.
- **2026-12-12**: Merge dungeon dari `main`. Kamera tidak lagi pindah bahu atau terdorong musuh, dan gerakannya di dekat dinding dihaluskan. Di rute uji yang sama (menyusuri dinding ±107 detik): lompatan > 0,5 m dari 144 menjadi 0, ganti sisi dari 96 menjadi 0. Mesh `Arch_A`, `Cliff_004`, `Cliff_005` dibuat Read/Write supaya collider dan NavMesh dungeon bekerja di build.
- **2026-12-15**: Suara palu biasa diputar saat pukulan mendarat (sebelumnya dentumannya 0,2 s mendahului palu). Play di Editor selalu mulai dari Main Menu (Razef/Play From Main Menu). Cara Main diperbarui (Q, tahan untuk isi tenaga, Bidik / Block, kolom teknik senjata, panah penunjuk) dan tampil setiap kali Mulai ditekan. Total tes: 730.
- **2026-12-15**: Suara palu biasa masih terasa telat (masukan tim): klip dimulai dari awal dentuman (0,25, bukan 0,28) dan diputar 0,05 s sebelum hantaman untuk menutupi jeda buffer audio.
- **2026-12-20**: Dua objek 3D buatan sendiri masuk ke game: bola armilari di Safe Room dan gugus kristal mana di koridor (§10). Temuan: generator tidak pernah membuat jalan buntu (0 dari 150 seed), belum diperbaiki. Total tes: 753.
