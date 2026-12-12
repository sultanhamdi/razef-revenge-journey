# Tarik busur, block + stamina, kombo pedang, rasa tukar senjata

Tanggal: 2026-12-11 · Status: menunggu persetujuan

## Kenapa

Setelah range Panah dan Tongkat dibuat tak terbatas (commit 9b5bba2), Panah jadi senjata terkuat sekaligus paling aman: DPS 40 dari jarak berapa pun (Sniper String ±62). Pemain melee tidak punya alat bertahan selain dodge, dan klik kanan tidak berguna saat memegang senjata melee. Pedang hanya punya satu tebasan. Tukar senjata (Q / RB) hanya mengganti model tanpa terasa.

Tujuannya: setiap senjata punya cara main sendiri ala Skyrim, tanpa mengubah angka dasar GDD.

## Keputusan Sultan

1. Panah: **tarik busur**. Tahan klik untuk menarik, lepas untuk menembak. Tarikan penuh = angka GDD.
2. Klik kanan dengan senjata melee: **block saja (tanpa parry)**. Block yang berhasil **mengurangi stamina**.
3. Kombo pedang: **3 hit**. Hit ke-3 berupa tusukan dengan damage ×1,5.
4. Rasa tukar senjata: animasi, suara, dan kilatan di HUD.

Angka yang tidak ditentukan Sultan ditandai **[Asumsi]** dan boleh dikoreksi.

## 1. Tarik busur (Panah)

- **Kontrol.** Menekan Attack mulai menarik tali dan melepasnya menembak. Selama ditahan, tarikan `d` naik dari 0 ke 1 dalam **0,6 s** [Asumsi]. Menahan setelah penuh tidak menambah apa-apa, dan panah tetap siap ditembak.
- **Kekuatan tembakan:**
  - Damage = Damage × lerp(**0,2**, 1, d) [Asumsi; di pertanyaan tadi tertulis 30%, lihat catatan DPS].
  - Kecepatan = 35 × lerp(**0,5**, 1, d), yaitu 17,5 sampai 35 m/s [Asumsi].
  - Tarikan penuh = 12 damage, 35 m/s (angka GDD dan keputusan 2026-12-11).
  - Semua buff tetap berlaku di atasnya. Spread Shot: ketiga panah ikut skala tarikan. Sniper String: ×2,5 damage, jeda ×1,6.
- **Jeda serangan** 0,3 s (GDD) dihitung sejak panah dilepas. Menarik baru bisa dimulai setelah jeda habis.
- **Tidak ada ancang-ancang setelah dilepas.** Tarikan itu sendiri sudah jadi ancang-ancangnya, jadi panah langsung terbang saat tombol dilepas. `windup` 0,10 s Panah tidak dipakai lagi.
- **DPS:**
  - Tarikan penuh: 12 / (0,6 + 0,3) ≈ **13,3**.
  - Spam klik dengan minimum 30%: 3,6 / 0,3 = 12, hampir sama dengan tarikan penuh, sehingga menarik tidak ada gunanya. Karena itu minimumnya 20%: spam = 2,4 / 0,3 = **8**, dan panahnya lambat (17,5 m/s).
  - Hasilnya Panah jadi senjata presisi, bukan senapan mesin.
- **Batal tanpa tembakan:** dodge, tukar senjata, mati, atau membuka modal (pause/MathGate) selama menarik. Tarikan kembali ke 0.
- **Visual:** `ArmPose`/`BowDraw` sudah punya status angkat dan tarik. `BowDraw.Draw` sekarang mengikuti `d` dari input, bukan timer tetap. Busur terangkat selama menarik.
- Tongkat tidak berubah: tetap klik dengan jeda cast 0,2 s.

### 1.1 Perbaikan AI karena range tak terbatas

`ComputedStats.Reach` dibaca taktik Bait & Punish (Vanguard menari "tepat di luar jangkauan player"). Untuk Panah dan Tongkat nilainya sekarang 200 m, jadi Vanguard bisa berjalan menjauh tanpa henti. Perbaikannya: untuk senjata proyektil, `Reach` = **15 m** [Asumsi, range Panah lama di GDD]. Senjata melee dan Palu tidak berubah.

## 2. Block + stamina

- **Siapa:** Pedang, Tombak, Palu, dan Tinju, dengan tombol yang sama dengan aim (`Player/AimZoom`: klik kanan / LT). Panah dan Tongkat tetap memakai tombol ini untuk membidik.
- **Selama block:**
  - Tidak bisa menyerang. Menekan block saat ancang-ancang serangan tidak membatalkan serangan; block baru naik setelah serangan selesai [Asumsi].
  - Jalan ×**0,5** [Asumsi].
  - Dodge menurunkan block. Setelah dodge selesai, block naik lagi kalau tombolnya masih ditahan.
- **Arah:** hanya serangan dari depan, dalam ±**60°** dari arah hadap player (yaw kamera) [Asumsi]. Arahnya diukur dari `DamageInfo.SourcePosition`.
- **Yang bisa di-block:**
  - Pukulan melee musuh, proyektil musuh, dan serangan naga (cakar, napas, sayap) kalau datangnya dari depan.
  - Yang **tidak** bisa: damage area (`FromArea`: kolam api, jebakan) dan serangan dari belakang (backstab Flanker).
- **Block berhasil:**
  - Damage dikurangi **70%** [Asumsi], lalu defense berlaku seperti biasa pada sisanya.
  - Stamina berkurang sebesar damage mentah ×**1,5** [Asumsi]. Contoh: Vanguard 15 → 22,5, Elite 20 → 30, Shooter 10 → 15, cakar naga 22 → 33.
  - Ada percikan VFX, suara block, dan animasi `DefendHit`.
- **Stamina:**
  - Maks **100** [Asumsi].
  - Isi ulang **25/s** [Asumsi], hanya saat tidak block dan setelah **1 s** sejak block terakhir yang kena.
  - Stamina hanya untuk block. Dodge, lari, dan serangan tidak memakainya.
  - Stamina kembali penuh saat masuk level baru, sama seperti HP di-heal [Asumsi].
- **Guard break:**
  - Terjadi kalau stamina tidak cukup untuk menahan sebuah pukulan. Pukulan itu masuk **penuh** (tidak dikurangi) dan stamina jadi 0.
  - Block turun dan tidak bisa naik lagi selama **1,5 s** [Asumsi]. Ada suara pecah dan animasi `GetHit`.
- **HUD:** bar stamina tipis di bawah bar HP. Hanya terlihat saat block atau saat stamina belum penuh, lalu memudar 1 s setelah penuh [Asumsi]. Bar ini tanpa teks, jadi tidak butuh string baru.
- **Animasi:** `DefendStart` → `DefendMaintain` (looping) di layer `UpperBody`, kaki tetap bisa berjalan. Ada parameter Animator baru `Blocking` (bool) dan trigger `BlockHit`. Dibuat oleh `CharacterBuilder`, dengan klip dari pack Wizard yang sudah ada.
- **AI:** musuh belum bereaksi terhadap block (di luar scope).

## 3. Kombo pedang

- **Hanya Pedang.** Urutan hit: 1 tebas kanan→kiri (tebasan sekarang), 2 tebas kiri→kanan (cermin), 3 tusukan lurus ke depan.
- **Jendela kombo.** Klik berikutnya harus datang paling lambat **0,6 s** setelah jeda serangan habis [Asumsi]. Kalau terlewat, kombo kembali ke hit 1. Setelah hit 3, kombo juga kembali ke hit 1.
- **Angka:**
  - Hit 1 dan 2 persis GDD: 15 damage, busur 90°, jeda 0,5 s, semua buff berlaku.
  - Hit 3: damage ×**1,5** (22,5 dasar) dan knockback **3** [Asumsi]. Bentuk kenanya tetap busur 90° Pedang, supaya aturan GDD tidak berubah.
  - Ancang-ancang hit 3: **0,18 s** [Asumsi]. Hit 1 dan 2 tetap 0,12 s.
- **Reset ke hit 1:** dodge, tukar senjata, ambil senjata baru di altar, mati, atau serangan yang dibatalkan.
- **Visual:**
  - `ArmPose` memutar `SwordSlash` ke arah sebaliknya untuk hit 2.
  - Hit 3 memakai pose tusukan (`SpearThrust` dipakai untuk pedang) dengan klip `Attack02Start` (`attackAnimation` 1).
  - Trail pedang tetap menyala di setiap hit.
  - Hit-stop hit 3 = 1,5× hit-stop pedang [Asumsi].

## 4. Rasa tukar senjata

- **Animasi** (procedural, di `PlayerWeaponVisual`, total 0,3 s = `SwapGap`):
  - senjata lama mengecil ke 0 dalam 0,12 s;
  - senjata baru membesar dari 0 dalam 0,18 s, dengan sedikit overshoot (1,1 → 1).
  - Tidak memakai klip baru.
- **Suara:** slot baru `AudioLibrary.weaponSwap`. `AudioBuilder` mengisinya dengan klip logam/kain yang sudah ada di pack audio proyek, hanya kalau slotnya masih kosong.
- **HUD:** baris senjata dan baris cadangan berkedip terang selama 0,3 s, lalu kembali normal.

## Bukan tujuan

- Parry, stamina untuk dodge/lari/serangan, dan AI yang bereaksi terhadap block.
- Kombo untuk Tombak, Palu, dan Tinju.
- Mengubah angka dasar GDD senjata, atau buff selain yang disebut di atas.

## Batasan

- Semua teks pemain lewat `Loc` (ID + EN), tanpa em-dash.
- Builder pemilik aset: Animator controller, prefab HUD, dan AudioLibrary diubah lewat builder (`CharacterBuilder`, `UIBuilder.BuildGameUI(true)`, `AudioBuilder`), lalu dibangun ulang.
- Pause tetap milik `ModalStack`. Stamina dan tarikan memakai scaled time, jadi berhenti saat pause.
- Logika murni diuji di EditMode:
  - `BowDrawShot` (skala damage/kecepatan dari `d`);
  - `Stamina` (habis, isi ulang, guard break);
  - `BlockMath` (di depan? damage tersisa, biaya);
  - `SwordCombo` (urutan, jendela, reset);
  - `Reach` senjata proyektil.

## Pendekatan yang dipertimbangkan

- **Panah:** opsi lain adalah damage turun dengan jarak, atau jeda dinaikkan. Sultan memilih tarik busur karena paling terasa Skyrim, dan tarikan penuh tetap memakai angka GDD.
- **Block:** opsi lain adalah block + parry, atau parry saja. Sultan memilih block saja dengan biaya stamina.
- **Kombo:** opsi lain adalah tiga hit yang sama atau dua hit bolak-balik. Sultan memilih tiga hit dengan hit ke-3 ×1,5.

## Diserahkan ke implementer

- Letak kelas murni baru (`Razef.Player` / `Razef.Combat`).
- Bentuk VFX percikan block (pakai prefab CFXR hit yang ada).
- Klip suara mana yang dipakai untuk block dan tukar senjata.
