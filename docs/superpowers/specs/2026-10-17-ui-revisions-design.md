# Revisi UI: Bahasa Inggris, Teks, dan Victory "Fajar Emas"

- **Tanggal:** 2026-10-17
- **Dasar:** [UI overhaul 2026-10-14](2026-10-14-ui-overhaul-design.md) (gaya "Lab Alkemis Malam" tetap berlaku)
- **Status:** disetujui dan sudah diimplementasikan (2026-10-17)

## 1. Ringkasan permintaan

| # | Permintaan | Keputusan |
|---|---|---|
| 1 | Opsi bahasa Inggris di Pengaturan | Semua teks pemain diterjemahkan, termasuk data game (nama senjata, teks buff, label stat). Bisa diganti kapan saja tanpa restart. Default: Indonesia. |
| 2 | Main menu tanpa "ETS Gim Cerdas" | Footer hanya `v` + versi project (`Application.version`, saat ini `0.1.0`, jadi tampil `v0.1.0`). |
| 3 | Tanpa em-dash (—) di teks in-game | Semua em-dash diganti. Rentang `1–4` (en-dash) dan panah `→` tetap. Dijaga oleh tes. |
| 4 | Cara Main: "Pilih kartu MathGate" | Menjadi "Pilih kartu". |
| 5 | Kredit: hapus baris font | Baris "Font: …" dihapus. File lisensi OFL tetap di `Art/Fonts/`. |
| 6 | Narasi petualangan pada layar pilih senjata | Safe Room memakai draf **S2**, Altar Grimoire memakai draf **G1** (lihat §4). |
| 7 | Victory lebih megah | Konsep **A · Fajar Emas** (lihat §5). Game Over tetap seperti sekarang. |

## 2. Sistem bahasa

### 2.1 Komponen
- **`Language`**: enum `Id`, `En`.
- **`Loc`** (static):
  - `Current`, `Set(Language)`, `T(string key)`, `T(string key, params object[] args)`, dan `event Action Changed`.
  - Status statis di-reset di `RuntimeInitializeOnLoadMethod(SubsystemRegistration)`, karena domain reload dimatikan.
  - Kunci yang tidak ada di EN jatuh ke ID, lalu ke kuncinya sendiri. Jadi teks tidak pernah kosong.
- **`StringsId` / `StringsEn`**: tabel `kunci → teks` yang tidak berubah (`static readonly`). Satu file per bahasa, berisi seluruh teks pemain.
- **`LocalizedText`**: komponen untuk label statis (judul, baris menu, judul kolom). Builder menyimpan **kunci**. Saat `OnEnable` dan saat `Loc.Changed`, label menulis ulang teksnya sendiri.
- **Teks dinamis** (status pause, kartu, stat, epitaf, HUD, baris ancaman, tabel akhir) dirangkai lewat `Loc` di kode. View yang sedang tampil menggambar ulang saat `Loc.Changed`.

### 2.2 Data game
- Nama senjata, nama buff, keuntungan dan trade-off buff, serta nama musuh diambil dari tabel berdasarkan `id` aset:
  - `weapon.<id>.name`
  - `buff.<id>.name`, `buff.<id>.benefit`, `buff.<id>.tradeoff`
  - `enemy.<id>.name`
- `displayName`, `benefitText`, dan `tradeoffText` di aset tetap ada sebagai cadangan.
- Label stat di kartu juga lewat tabel (`stat.*`).
- Format angka mengikuti bahasa: `3,75` untuk ID dan `3.75` untuk EN.
- Satuan "poin" menjadi "pts" di EN.
- Yang tidak diterjemahkan:
  - format log GDD `Threat Level: …`, karena dikunci tes `ThreatEstimateTests`;
  - nama level kualitas grafis yang berasal dari Unity ("PC").

### 2.3 Pengaturan
- Baris baru paling atas: **BAHASA ‹ Indonesia ›** (EN: **LANGUAGE ‹ English ›**).
- Disimpan di PlayerPrefs `razef.language` (0 = Id, 1 = En).
- Main menu memuat dan menerapkan bahasa sebelum teks pertama tampil. `GameManager` juga menerapkannya saat Play langsung dari `Game.unity`.

## 3. Aturan teks

- **Tidak ada em-dash (U+2014)** di semua teks in-game. Penggantinya:
  - `— JOURNEY —` menjadi `◆ JOURNEY ◆`, dengan dua belah ketupat sprite (`theme.diamond`, warna `potion`), karena glyph ◆ tidak ada di font;
  - legenda F1 memakai titik dua, misalnya `Kuning: FOV (jarak pandang)`;
  - subjudul Kredit memakai titik tengah: `ETS Gim Cerdas · Razef's Revenge Journey`.
- Tes `Strings_HaveNoEmDash` memeriksa semua nilai di kedua tabel. Tes lain memeriksa semua teks TMP di prefab UI dan scene MainMenu.

## 4. Teks yang berubah

### 4.1 Narasi layar pilih senjata
- **Safe Room (PILIH SENJATA / CHOOSE YOUR WEAPON):**
  - ID: "Tiga senjata menunggu tuannya di lab ini. Pilih dengan bijak, karena jalan di depan tak memberi kesempatan kedua."
  - EN: "Three weapons await their master in this lab. Choose wisely, for the road ahead offers no second chances."
- **Altar Grimoire (MATHGATE):**
  - ID: "Grimoire terbuka untukmu. Setiap kekuatan menuntut harga, dan pilihanmu tak bisa ditarik kembali."
  - EN: "The Grimoire opens for you. Every power demands a price, and your choice cannot be undone."
- Kotak subjudul boleh dua baris (auto-size, minimal 18 px), supaya kalimat panjang tidak terpotong.

### 4.2 Teks lain
- **Main menu:** footer `v0.1.0` (dari `Application.version`), menggantikan "ETS Gim Cerdas · v0.1 prototype".
- **Cara Main:** `1–4 · Pilih kartu` (EN `Pick a card`).
- **Kredit:** baris font dihapus.

### 4.3 Daftar teks EN utama
| Tempat | ID | EN |
|---|---|---|
| Main menu | Mulai · Cara Main · Pengaturan · Kredit · Keluar | Start · How to Play · Settings · Credits · Quit |
| Pause | JEDA; Lanjutkan · Cara Main · Pengaturan · Ulang Run · Menu Utama · Keluar; ESC · KEMBALI | PAUSED; Resume · How to Play · Settings · Restart Run · Main Menu · Quit; ESC · BACK |
| Status pause | Level 3 / 5 · Pedang + Heavy Blade · 07:42 (Safe Room bila level 0) | Level 3 / 5 · Sword + Heavy Blade · 07:42 (Safe Room) |
| Pengaturan | PENGATURAN; BAHASA, LAYAR (Jendela/Layar Penuh), RESOLUSI, KUALITAS GRAFIS, VOLUME UTAMA, MUSIK, EFEK, AI DEBUG (F1) SAAT MULAI (Mati/Aktif), KEMBALI; catatan "Musik dan efek belum terdengar di prototype ini." | SETTINGS; LANGUAGE, DISPLAY (Windowed/Fullscreen), RESOLUTION, GRAPHICS QUALITY, MASTER VOLUME, MUSIC, EFFECTS, AI DEBUG (F1) ON START (Off/On), BACK; "Music and effects are not audible in this prototype yet." |
| Cara Main | CARA MAIN; KONTROL: Bergerak, Membidik, Menyerang, Dodge, Altar Grimoire, Pilih kartu, Jeda, AI Debug; ALUR: Safe Room: pilih senjata awal / Kalahkan semua musuh / Altar Grimoire / MathGate / Pintu ke level berikutnya; LEGENDA F1: Kuning: FOV (jarak pandang) / Merah: Line of Sight ke pemain / Cyan: jalur NavMesh / Teks: State, Target, skor utility / Bola hijau / merah: cover aman / terlihat | HOW TO PLAY; CONTROLS: Move, Aim, Attack, Dodge, Grimoire Altar, Pick a card, Pause, AI Debug; FLOW: Safe Room: choose your starting weapon / Defeat every enemy / Grimoire Altar / MathGate / Door to the next level; F1 LEGEND: Yellow: FOV (sight range) / Red: line of sight to the player / Cyan: NavMesh path / Text: state, target, utility scores / Green / red orb: cover safe / exposed |
| Kredit | KREDIT; NAMA, NRP | CREDITS; NAME, NRP |
| Panel pilihan | PILIH SENJATA / MATHGATE; ANCAMAN BERIKUTNYA, N MELEE N RANGED; SENJATA BARU, BUFF · PEDANG; Ganti senjata / Ambil senjata ini; Buff lama hilang; TETAP TANGAN KOSONG; [1–4] PILIH · KLIK KARTU | CHOOSE YOUR WEAPON / MATHGATE; NEXT THREAT, N MELEE N RANGED; NEW WEAPON, BUFF · SWORD; Switch weapon / Take this weapon; Old buffs are lost; STAY BARE-HANDED; [1–4] PICK · CLICK A CARD |
| Prompt | [E] ALTAR GRIMOIRE | [E] GRIMOIRE ALTAR |
| HUD | HP, SAFE ROOM, LEVEL n / 5, MUSUH · n | HP, SAFE ROOM, LEVEL n / 5, ENEMIES · n |
| Layar akhir | GAME OVER / VICTORY; LEVEL, WAKTU, KILL, BUILD; COBA LAGI, MENU UTAMA; Razef Bare-Hand Run! | GAME OVER / VICTORY; LEVEL, TIME, KILLS, BUILD; TRY AGAIN, MAIN MENU; Razef Bare-Hand Run! |
| Epitaf Game Over | Ramuan terakhir pun tak cukup, Razef. / Matematika tidak memihakmu kali ini. / Trade-off yang terlalu mahal. / Grimoire ini menunggu pembaca berikutnya. | Even the last potion wasn't enough, Razef. / The math wasn't on your side this time. / A trade-off too costly. / This grimoire awaits its next reader. |
| Epitaf Victory | Dendam Razef terbalaskan. / Setiap persamaan telah terpecahkan. | Razef's revenge is complete. / Every equation has been solved. |

### 4.4 Data game EN
- **Senjata:**
  - Tinju → Fists
  - Pedang → Sword
  - Tombak → Spear
  - Palu → Hammer
  - Panah → Bow
  - Tongkat Sihir → Magic Staff
- **Musuh:** Vanguard, Vanguard Elite, Flanker, Shooter. Namanya sama di kedua bahasa.
- **Buff:** nama tetap (sudah berbahasa Inggris). Keuntungan dan trade-off:

| Buff | Keuntungan EN | Trade-off EN |
|---|---|---|
| Agility Draw | Move ×1.3 | Damage ×0.7 |
| Berserker Smash | Damage ×2.2 | Defense −50 pts |
| Bloodthirsty | Lifesteal +5% | Max HP ×0.7 |
| Dual Wield | Attack delay ×0.5 | Defense −40 pts |
| Earthquake | AoE radius ×2.0 | Damage ×0.6 |
| Heavy Blade | Damage ×1.7 | Move ×0.75 |
| Homing Missile | Projectiles home in on targets (45°) | Damage ×0.6 |
| Lightning Thrust | Attack delay ×0.3 | Damage ×0.6 |
| Lightweight Alloy | Hammer Move penalty removed (normal Move) | Knockback = 0 |
| Long Reach | Range ×1.75 | Attack delay ×1.3 |
| Mana Shield | Defense +50 pts | Range ×0.6 |
| Overcharge | Damage ×2.0 | Cast delay +1.0 s |
| Phalanx Stance | Defense +60 pts | Move ×0.6 |
| Sniper String | Damage ×2.5 | Attack delay ×1.6 |
| Spread Shot | 3 projectiles | Range ×0.5 |

- **Label stat:**

| ID | EN |
|---|---|
| Max HP | Max HP |
| Damage | Damage |
| Jeda Serang | Attack Delay |
| Range | Range |
| Move | Move |
| Defense | Defense |
| Radius AoE | AoE Radius |
| Jeda Cast | Cast Delay |
| Proyektil | Projectiles |
| Lifesteal | Lifesteal |
| Knockback | Knockback |
| Homing | Homing |

## 5. Victory "Fajar Emas"

Game Over tidak berubah. Victory mendapat tata letak sendiri di `EndScreenView` yang meniru mockup A (`.superpowers/brainstorm/881-1792239972/content/victory-options.html`).

### 5.1 Lapisan (belakang → depan)
1. Overlay gelap (`CssDim(0.8)`) di atas game yang membeku, ditambah **vignette emas** `vignette_gold.png`: tengah transparan, tepi `rgba(90,60,10,.45)`.
2. **Sinar emas** `rays.png` (512×512): 24 berkas, alpha 0,16, memudar radial dari 8% ke 52%. Berputar satu putaran per 40 detik, waktu unscaled. Pusatnya di judul.
3. **Cahaya lembut** emas di belakang judul (sprite `mote`, 900×420, `rgba(255,214,120,.38)`).
4. **Partikel emas** naik di seluruh lebar layar: `MoteField` dengan 30 partikel, warna `goldHi`, rentang x 5–95%.
5. **Konten**, kolom di tengah:
   - **mahkota daun salam + permata** `laurel.png` (SVG dirender ke PNG lewat Playwright, seperti siluet);
   - judul **VICTORY** (Cinzel 900, 84 px, spasi 14). Gradasi vertikal TMP dari `goldHi` ke `goldDeep`, dengan bayangan gelap tipis;
   - banner hijau "Razef Bare-Hand Run!" (`ribbon.png`, gradasi `potion`) bila syarat Bare-Hand Run terpenuhi;
   - epitaf;
   - **plakat emas 3 kolom**: LEVEL / WAKTU / KILL, angka Cinzel 30 px `goldHi`, label kecil kapital. Bingkai `brass` plus garis dalam emas;
   - baris build;
   - tombol **Coba Lagi** (primer, bingkai emas) dan **Menu Utama**.

### 5.2 Animasi (waktu unscaled)
| Waktu | Kejadian |
|---|---|
| 0,10 s | Mahkota muncul (fade + naik 14 px, 0,6 s) |
| 0,35 s | Judul "dicap": skala 1,9 → 1 dengan sedikit pantulan, alpha 0 → 1, 0,7 s |
| 1,10 s, lalu tiap 3,2 s | Kilau terang menyapu huruf judul dari kiri ke kanan (pewarnaan per huruf TMP) |
| 1,00 / 1,20 / 1,50 / 1,70 / 2,00 s | Banner, epitaf, plakat, build, tombol muncul bergantian (fade + naik) |
| 1,50–2,30 s | Angka Waktu dan Kill menghitung naik dari 0 |

- **Lewati:** Enter atau klik kiri selama urutan langsung menyelesaikan semuanya (posisi akhir, angka akhir).
- Tombol baru menerima input setelah tampil, jadi Enter pertama hanya melewati animasi.
- Sinar, partikel, dan kilau terus berjalan.

### 5.3 Komponen dan aset
- **`UiTheme`:** warna baru `goldHi #FFF1C4` dan `goldDeep #B8862E`; sprite baru `rays`, `vignetteGold`, `laurel`, `ribbon`.
- **`VictoryReveal`** (MonoBehaviour):
  - menjalankan urutan §5.2;
  - `Play()`, `Skip()`, `bool Done`;
  - memutar sinar dan kilau judul.
- **`EndScreenView`:**
  - `Show` memilih tata letak Victory atau Game Over;
  - Victory memanggil `VictoryReveal.Play()`;
  - input menu dilewatkan ke `Skip()` sampai `Done`.

## 6. Testing

- **Lokalisasi:**
  - setiap kunci ID punya EN dan sebaliknya;
  - kunci yang hilang jatuh ke ID atau ke kunci;
  - `Loc.Set` memicu `Changed`;
  - `LocalizedText` di semua prefab dan scene UI memakai kunci yang ada;
  - mengganti bahasa mengubah label menu, judul pause, kartu (jenis, label stat, angka desimal), dan status pause;
  - setiap senjata, buff, dan musuh di data punya kunci nama;
  - setiap buff punya kunci keuntungan dan trade-off.
- **Em-dash:** tidak ada U+2014 di kedua tabel atau di teks TMP prefab dan scene.
- **Teks:**
  - footer main menu = `v` + `Application.version`;
  - Kredit tanpa baris font;
  - Cara Main "Pilih kartu";
  - narasi S2 dan G1 tampil di judul panel yang benar.
- **Victory:**
  - Victory mengaktifkan efek emas, sedangkan Game Over tidak dan tetap memakai vignette merah;
  - `Skip()` membuat semua elemen tampil, angka akhir sesuai ringkasan, dan tombol bisa dipakai;
  - tombol tidak aktif sebelum `Done`.
- **Play Mode lewat MCP:**
  - screenshot Victory di tengah dan di akhir animasi, dibandingkan dengan mockup A;
  - ganti bahasa di Pengaturan, lalu periksa main menu, pause, MathGate, dan Game Over dalam EN;
  - Victory dalam EN.
- Ke-243 tes yang ada tetap lulus.

## 7. Di luar scope

- Bahasa selain ID dan EN.
- Terjemahan nama level kualitas dari Unity.
- Mengubah desain Game Over.
- Audio fanfare kemenangan (belum ada audio di prototype).
