# Spec — Perombakan UI "Lab Alkemis Malam"

- **Tanggal:** 2026-10-14
- **Status:** disetujui lewat diskusi. Arah visual B dipilih di visual companion, alur menu opsi A (scene terpisah).
- **Mockup acuan:** `.superpowers/brainstorm/263-1791942506/content/screens-b-v2.html`. Folder ini diabaikan git, jadi mockup hanya ada di komputer ini.
- **Dokumen induk:** [docs/razef-design.md](../../razef-design.md) §8 (UI).

## 1. Tujuan

UI terlihat seperti game sungguhan saat demo ETS: punya identitas visual sendiri yang konsisten, bukan panel cokelat polos atau template generik. Lingkupnya:

1. **Main menu** baru (belum ada sama sekali).
2. **Pause menu** lengkap seperti game pada umumnya.
3. **Panel pilihan** Safe Room / MathGate didesain ulang. Seluruh isi kartu, **termasuk stat yang berubah, rata tengah**.
4. Layar **Game Over / Victory** didesain ulang.
5. Halaman bersama **Cara Main**, **Pengaturan**, dan **Kredit**.
6. **HUD** ikut dirapikan supaya gayanya sama.

Kriteria sukses: semua layar di atas memakai bahasa visual §2. Semuanya bisa dioperasikan dengan mouse maupun keyboard. Pengaturan tetap tersimpan setelah game ditutup. Semua tes lulus, dan screenshot setiap layar cocok dengan mockup.

## 2. Bahasa visual (arah B — "Lab Alkemis Malam")

Panel kaca gelap kehijauan dengan bingkai kuningan tipis. Aksen hijau "ramuan menyala" menandai yang baik atau sedang dipilih, merah bata menandai trade-off dan bahaya. Suasananya tenang dan redup, cocok dengan "dim dungeon" di GDD.

### 2.1 Warna

| Token | Hex | Dipakai untuk |
|---|---|---|
| `ink` | `#060C0E` | Garis dalam bingkai, bayangan |
| `glass` | `#0C181B` alpha 0,94 | Isi panel |
| `brass` | `#A88A4B` | Bingkai, garis pemisah, ornamen ◆ |
| `brassHi` | `#E8D39A` | Judul, ornamen tengah garis |
| `potion` | `#7FD6AD` | Stat naik, sorotan pilihan, partikel, rim-light siluet |
| `rust` | `#E07A6A` | Stat turun, trade-off, ancaman |
| `text` | `#D6CCB3` | Teks isi |
| `muted` | `#8A8170` | Label kecil, petunjuk |
| `menuIdle` | `#B7AB92` | Item menu yang tidak dipilih |
| `menuOn` | `#F5E3AD` | Item menu yang dipilih |
| `danger` | `#D7695A` | Judul GAME OVER |
| `victory` | `#E8C46A` | Judul VICTORY |
| Background | radial `#17383D` → `#0B1A1D` → `#050A0B` | Main menu, latar overlay |

### 2.2 Tipografi

- **Cinzel** (Bold / Black), untuk judul, nama kartu, dan angka romawi. Huruf kapital dengan letter-spacing lebar.
- **Cormorant Garamond** (SemiBold / Italic), untuk item menu (kapital, letter-spacing 3), teks isi, dan epitaf (italic).
- Keduanya dari Google Fonts (lisensi OFL) dan disimpan di `Assets/_Game/Art/Fonts/` bersama file lisensinya.
- Glyph yang tidak dimiliki kedua font (misalnya `→`) diambil dari fallback LiberationSans SDF bawaan TMP.

### 2.3 Ornamen & komponen

- **Panel berbingkai:** isi `glass`, border 1 px `brass`, garis dalam 1 px `brass` alpha 0,4 dengan jarak 3 px. Di tengah sisi kiri dan kanan ada ornamen ◆ kecil.
- **Garis pemisah:** garis 1 px `brass` yang memudar di kedua ujung, dengan ◆ `brassHi` di tengah.
- **Item menu:** teks kapital `menuIdle`. Saat dipilih (hover mouse atau navigasi keyboard), warnanya berubah ke `menuOn` dengan latar gradien hijau samar. Di main menu, sorotannya ditambah garis hijau 2 px di kiri. Di pause, sorotannya berupa gradien yang memudar ke kedua sisi.
- **Tombol** (layar akhir): bingkai `brass`. Tombol utama memakai latar hijau samar, tombol sekunder tanpa latar.

## 3. Aset (semuanya dibuat dari kode atau sumber teks, tanpa gambar buatan tangan)

| Aset | Cara dibuat | Lokasi |
|---|---|---|
| Font Cinzel, Cormorant Garamond | Diunduh dari repo resmi Google Fonts. Builder membuat TMP font asset (dinamis) dengan fallback LiberationSans. | `Art/Fonts/` |
| Siluet alkemis | Digambar sebagai SVG (`Art/Source/alchemist.svg`): berjubah dan bertudung, memegang tongkat dengan botol ramuan menyala dan sabuk berisi botol kecil. Dirender ke PNG setinggi 2048 px lewat browser headless, lalu diimpor sebagai Sprite. Rim-light hijau dan glow botol sudah ikut di dalam PNG. | `Art/UI/alchemist.png` |
| Panel berbingkai | Builder menggambar Texture2D 64×64 (isi, border, garis dalam), lalu menyimpannya sebagai PNG dengan border 9-slice. | `Art/UI/panel_frame.png` |
| Garis pemisah, ornamen ◆, gradien sorotan | PNG kecil yang dibuat builder | `Art/UI/*.png` |
| Background radial, kabut bawah, vignette merah (Game Over) | PNG yang dibuat builder (256–512 px, cukup karena di-stretch) | `Art/UI/*.png` |
| Partikel cahaya | Titik bulat PNG 16 px. Animasinya dari script (§6). | `Art/UI/mote.png` |

Builder baru `UIArtBuilder` membangkitkan semua PNG ini. Builder ini idempotent dan boleh dijalankan ulang. Sumber SVG dan font ikut di-commit.

## 4. Alur scene

- **Build Settings:** `MainMenu.unity` (index 0), lalu `Game.unity` (index 1).
- **MainMenu → Mulai:** memuat `Game` (fade ke hitam singkat).
- **Pause / Game Over / Victory → Menu Utama:** `timeScale` = 1, lalu memuat `MainMenu`.
- **Pause → Ulang Run** dan **Game Over → Coba Lagi:** memuat ulang `Game`, sama seperti Restart sekarang.
- **Keluar:** `Application.Quit`. Di Editor, Play dihentikan. Di WebGL, tombol ini disembunyikan.
- `MainMenu` tidak punya GameManager. Isinya hanya kamera, background UI, dan `MainMenuUI`.

## 5. Layar

### 5.1 Main Menu (layar 1 di mockup)

- **Kiri** (sekitar 7% dari tepi kiri, 12% dari atas):
  - judul **RAZEF'S / REVENGE** (Cinzel Bold, `brassHi`, dua baris),
  - sub-judul "— JOURNEY —" (Cormorant, `potion`, letter-spacing 7),
  - garis pemisah,
  - menu vertikal: **Mulai · Cara Main · Pengaturan · Kredit · Keluar**.
- **Kanan:** siluet alkemis setinggi sekitar 96% layar, bagian bawahnya terpotong sedikit.
- **Lapisan:** background radial → siluet → kabut bawah → partikel cahaya (6–8 titik hijau yang naik pelan dan berganti posisi secara acak) → UI.
- **Pojok kiri bawah:** "ETS Gim Cerdas · v0.1 prototype" (italic, `muted`).
- Item pertama (Mulai) langsung terpilih saat layar dibuka, supaya keyboard bisa langsung dipakai.

### 5.2 Pause (layar 3)

- Overlay gelap sekitar 60% di atas game yang membeku.
- Panel berbingkai di tengah (lebar sekitar 44%) dengan judul **JEDA** dan garis pemisah. Isinya **Lanjutkan · Cara Main · Pengaturan · Ulang Run · Menu Utama · Keluar**.
- Baris status (italic, `muted`): `Level N / 5 · <Senjata> + <buff…> · mm:ss`.
- Petunjuk pojok kanan bawah: "ESC · KEMBALI".
- Esc dari halaman utama pause = Lanjutkan. Esc dari sub-halaman (Cara Main atau Pengaturan) = kembali ke halaman utama pause.
- Aturan yang sudah ada tetap berlaku: pause tidak bisa dibuka di atas panel pilihan atau layar akhir, dan semua lewat `ModalStack`.

### 5.3 Panel pilihan Safe Room / MathGate (layar 2)

- Overlay gelap sekitar 72%. Panel berbingkai lebar dengan jarak sekitar 4% dari tepi kiri/kanan, 6% dari atas, dan 7% dari bawah.
- **Kepala panel:**
  - judul **MATHGATE**, atau **PILIH SENJATA** di Safe Room (Cinzel, `brassHi`, letter-spacing 6),
  - sub-judul italic "Altar Grimoire — pilih satu, keputusan permanen",
  - baris **ANCAMAN BERIKUTNYA** (`muted`), diikuti `N MELEE` dan `N RANGED` (`rust`), lalu rincian per tipe (`text`). Baris ini tidak muncul di Safe Room.
- **Kartu** (3 di Safe Room, 4 di MathGate), lebarnya sama, **semua isi rata tengah**. Dari atas ke bawah:
  1. angka romawi I–IV (`potion`),
  2. ikon belah ketupat berbingkai berisi huruf pertama nama,
  3. nama (Cinzel),
  4. jenis ("SENJATA BARU" atau "BUFF · <SENJATA>"),
  5. keuntungan (`text`),
  6. trade-off (`rust`),
  7. garis pemisah,
  8. **stat yang berubah, satu per baris, rata tengah** (naik `potion`, turun `rust`, format `Label lama → baru`).
- **Hover atau terpilih:** kartu naik 6 px dan garis dalamnya berubah hijau dengan glow lembut.
- **Kaki panel:** tombol "TETAP TANGAN KOSONG" bila tersedia, dan petunjuk "[1–4] PILIH · KLIK KARTU" (`muted`).
- **Keyboard:** 1–4 memilih langsung, panah kiri/kanan memindahkan pilihan, Enter mengonfirmasi.

### 5.4 Game Over / Victory (layar 4)

- **Game Over:** vignette merah gelap di tepi layar. Judul **GAME OVER** (Cinzel Black, `danger`, letter-spacing 10) dengan satu epitaf italic acak:
  - "Ramuan terakhir pun tak cukup, Razef."
  - "Matematika tidak memihakmu kali ini."
  - "Trade-off yang terlalu mahal."
  - "Grimoire ini menunggu pembaca berikutnya."
- **Victory:** judul **VICTORY** (`victory`, dengan glow emas) dengan epitaf acak:
  - "Dendam Razef terbalaskan."
  - "Setiap persamaan telah terpecahkan."

  Banner **"Razef Bare-Hand Run!"** (`potion`) muncul kalau syaratnya terpenuhi.
- **Tabel ringkasan** dalam panel berbingkai, dengan label kapital `muted` di kiri dan nilai `text` di kanan: **Level** (N / 5), **Waktu** (mm:ss), **Kill**, **Build**.
- **Tombol:** **Coba Lagi** (utama) dan **Menu Utama** (sekunder).

### 5.5 Halaman bersama (dipakai main menu dan pause)

- **Cara Main:** panel berbingkai dengan dua kolom.
  - Kiri: tabel kontrol (WASD, Mouse, Klik kiri, Space, E, 1–4, Esc, F1).
  - Kanan: ringkasan alur (Safe Room → kalahkan semua musuh → Altar/MathGate → pintu) dan legenda F1 (kuning = FOV, merah = Line of Sight, cyan = jalur, teks = State/Target/skor, bola hijau/merah = cover).
  - Tombol **Kembali**.
- **Pengaturan:**
  - **Layar penuh** (toggle)
  - **Resolusi** (pemilih ‹ › / stepper dari `Screen.resolutions`, tanpa duplikat)
  - **Kualitas grafis** (pemilih ‹ › / stepper dari `QualitySettings.names`)
  - **Volume Utama / Musik / Efek** (slider 0–100%)
  - **AI Debug (F1) aktif saat mulai** (toggle)
  - Tombol **Kembali**.
  - Setiap perubahan langsung diterapkan dan disimpan. Di WebGL, Layar penuh dan Resolusi disembunyikan.
- **Kredit:**
  - Judul "KREDIT", sub-judul "ETS Gim Cerdas — Razef's Revenge Journey".
  - Tabel nama dan NRP:
    - Sultan Hamdi Jailani Daulay — 5054241013
    - Ferri Adi Prasetya — 5054241019
    - Wijdan Razefi Al Hawwari — 5054241044
  - Baris kecil: "Font: Cinzel & Cormorant Garamond (SIL OFL)".
  - Tombol **Kembali**.

### 5.6 HUD

- **Bar HP:** bingkai kuningan, isi merah `#B8483A` dengan sorotan atas, teks `HP` (Cinzel) dan angka.
- **Bar dodge:** tipis, isi `potion`.
- **Senjata:** ikon belah ketupat kecil berwarna senjata, nama dalam Cinzel `brassHi`, dan buff berupa daftar kecil dalam Cormorant.
- **Kanan atas:** `LEVEL 3 / 5` (Cinzel) dan `MUSUH · 4` (`muted`).
- **Prompt** `[E] ALTAR GRIMOIRE` dalam panel berbingkai kecil.

## 6. Komponen (perubahan kode)

- **`UiTheme`** (ScriptableObject `Data/UiTheme.asset`): semua warna §2.1, referensi font, sprite panel, garis pemisah, dan ornamen. Builder memakai ini, dan view boleh membacanya.
- **`MenuList`**: daftar item vertikal yang bisa dinavigasi (mouse hover/klik, W/S/panah, Enter). Mengatur gaya terpilih, memicu `UnityEvent`/callback, dan memilih item pertama saat aktif. Dipakai main menu dan pause.
- **`PageStack`**: menumpuk halaman (misalnya Pause → Pengaturan). Esc menutup halaman teratas. Fade masuk/keluar memakai `CanvasGroup` dan waktu unscaled (0,15 detik).
- **`GameSettings`** (class C# biasa) + **`ISettingsStore`** (versi PlayerPrefs untuk game, versi memori untuk tes):
  - nilai dan default: fullscreen (default ikut layar), resolusi, kualitas, masterVolume 0,8, musicVolume 0,7, sfxVolume 0,8, debugOnStart false,
  - nilai volume di-clamp ke 0–1,
  - `Load()`, `Save()`, `Apply()`. `Apply` menerapkan `Screen`, `QualitySettings`, `AudioListener.volume = master`, dan `AIDebugMode` bila `debugOnStart`.
- **`SceneFlow`**: konstanta nama scene dan `LoadMainMenu()` / `LoadGame()` (selalu mengatur `timeScale` = 1).
- **View baru:**
  - `MainMenuUI` (scene MainMenu),
  - `PauseMenuView` (ditulis ulang: halaman utama + sub-halaman),
  - `HowToPlayView`, `SettingsView`, `CreditsView` (prefab bersama),
  - `MoteField` (partikel cahaya),
  - `ChoicePanelView` + `ChoiceCardView` (layout baru, stat rata tengah),
  - `EndScreenView` (layout baru + epitaf),
  - `HUDView` (gaya baru).
- **Builder:**
  - `UIArtBuilder` (PNG + import settings + `UiTheme`),
  - `UIBuilder` ditulis ulang (GameUI + prefab halaman bersama),
  - `SceneBuilder.BuildMainMenuScene()`, dan Build Settings diperbarui.
- **GameManager:** "Menu Utama" memanggil `SceneFlow.LoadMainMenu()`, dan `GameSettings.Apply()` dipanggil saat Awake.

## 7. Testing

- **EditMode (NUnit):**
  - `GameSettings`: default, clamp volume, simpan → muat ulang, dan nilai tidak valid jatuh ke default (store memori).
  - `MenuList`: navigasi atas/bawah berputar, item disabled dilewati, Enter memicu callback.
  - `PageStack`: push/pop/Esc.
  - Prefab: GameUI dan semua view terhubung, kartu MathGate memakai alignment tengah untuk semua teksnya, prefab halaman bersama lengkap.
  - Scene: Build Settings berisi `MainMenu` (index 0) lalu `Game` (index 1), dan scene MainMenu berisi `MainMenuUI`.
  - Data kredit: tiga nama dan NRP persis seperti §5.5.
- **Play Mode lewat MCP** (screenshot `CaptureWithUI`) untuk keenam layar:
  - main menu, pause (+ Pengaturan + Cara Main), MathGate (3 dan 4 kartu, dengan tombol tangan kosong), Game Over, Victory + banner, Kredit,
  - navigasi keyboard: panah + Enter di main menu, Esc dari sub-halaman pause,
  - alur scene: Mulai → Game → Menu Utama → Mulai lagi (tidak ada duplikat objek, `timeScale` = 1).
- Ke-181 tes yang sudah ada harus tetap lulus.

## 8. Di luar scope

- Audio (slider hanya disimpan; Musik dan Efek belum terdengar karena belum ada audio).
- Ilustrasi selain siluet, animasi karakter, lokalisasi bahasa Inggris, dan dukungan gamepad.
