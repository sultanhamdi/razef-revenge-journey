# Razef's Revenge Journey: Daftar Kebutuhan Aset

Daftar aset art dan audio yang dibutuhkan untuk rilis final. Sumber utamanya [GDD §6](../game_design_document_isaac_s_equation.md). Aset di luar GDD ditandai **[Tambahan]**.

- **Status saat ini:** karakter, senjata, dan sebagian prop masih **greybox**. Lantai dan dinding memakai DungeonModularPack; enam level kini dihias bervariasi dengan Multistory Dungeons 2 dan Blue Olive Studio. Audio belum ada sama sekali. UI sudah final (gaya "Lab Alkemis Malam").
- **Syarat GDD:** rilis final **tidak boleh** memakai primitive Unity (Cube, Capsule).
- **Gaya:** Stylized 3D / hand-painted, tema **Medieval Fantasy Alchemy Lab** (kayu hangat, emas/kuningan, cahaya lilin, buku sihir). Semua aset harus bergaya serupa.

Centang `[x]` kalau asetnya sudah didapat. Kolom **Sumber** diisi nama pack atau link, supaya bisa dicatat di halaman Kredit.

---

## 1. Karakter (model 3D + animasi)

| | Aset | Model (saran GDD) | Animasi | Sumber |
|---|---|---|---|---|
| [ ] | **Player** (Razef, sang alkemis) | Penyihir berjubah / *apprentice* | Idle, Walk/Run, Melee Swing (pedang/palu/tombak), Ranged Shoot/Cast (busur/tongkat), Death. **[Tambahan]** Punch (tangan kosong), Dodge/Dash, Hit | |
| [ ] | **Vanguard** (melee tank) | Clay Golem, atau ksatria berzirah karat | Heavy Idle, Slow Walk/Lumber, Heavy Smash, Death. **[Tambahan]** Hit | |
| [ ] | **Vanguard Elite** **[Tambahan]** | Model Vanguard yang diperbesar dengan warna lain (misalnya golem retak bercahaya) | sama dengan Vanguard | |
| [ ] | **Shooter** (ranged sniper) | Plague Doctor, atau Floating Grimoire | Idle, Quick Run, Take Cover/Crouch, Cast/Shoot, Death. **[Tambahan]** Hit | |
| [ ] | **Flanker** (lincah) | Homunculus kecil, atau Shadow Imp | Fast Idle, Sprint, Quick Strike, Death. **[Tambahan]** Hit | |

Catatan:
- Animasi bisa diambil dari **Mixamo** (gratis, disebut di GDD). Syaratnya model berbentuk humanoid supaya bisa di-rig.
- Floating Grimoire tidak punya tulang. Gerakannya (melayang, miring) cukup dibuat lewat script.

---

## 2. Senjata (model 3D, dipegang player)

| | Senjata | Model (GDD) | Sumber |
|---|---|---|---|
| [x] | Pedang | Pedang pendek berukir rune (`PP_Theme_11_Sword_One-Handed_003`) | PurePoly - Free Fantasy RPG Weapons |
| [x] | Busur | Busur fantasi (`PP_Theme_02_Bow_001`) | PurePoly - Free Fantasy RPG Weapons |
| [x] | Tombak | Halberd / tombak (`PP_Theme_09_Spear_005`) | PurePoly - Free Fantasy RPG Weapons |
| [x] | Palu | Palu tempa besi yang berat (`PP_Theme_03_Hammer_001`) | PurePoly - Free Fantasy RPG Weapons |
| [x] | Tongkat Sihir | Tongkat/Scepter kristal (`PP_Theme_07_Scepter_001`) | PurePoly - Free Fantasy RPG Weapons |
| [x] | Tinju | Senjata cakar tinju ganda (`PP_Theme_02_Fist_Weapon_001`) **[Tambahan]** | PurePoly - Free Fantasy RPG Weapons |

### Proyektil

| | Aset | Dipakai oleh | Sumber |
|---|---|---|---|
| [x] | Panah | Busur (`PP_Theme_01_Arrow_001` -> `ArrowProjectile.prefab`) | PurePoly - Free Fantasy RPG Weapons |
| [x] | Bola sihir + ledakan AoE | Tongkat Sihir | VFXBuilder (`MagicOrbProjectile.prefab` + `VFX_MagicExplosion.prefab`) |
| [ ] | Proyektil musuh | Shooter | |

---

## 3. Ikon 2D (untuk UI)

| | Aset | Jumlah | Dipakai di | Sumber |
|---|---|---|---|---|
| [ ] | Ikon senjata | 6 (termasuk tinju) | HUD dan kartu MathGate. GDD §7.1 minta "ikon senjata saat ini"; sekarang masih belah ketupat berisi huruf | |
| [ ] | Ikon buff **[Tambahan, opsional]** | 15 | Daftar buff di HUD dan kartu MathGate (sekarang hanya teks) | |
| [ ] | Ikon tipe musuh **[Tambahan, opsional]** | 3 | Baris ancaman di MathGate | |

Gaya ikon sebaiknya cocok dengan UI sekarang: garis emas/kuningan di atas latar gelap.

---

## 4. Lingkungan & props

| | Aset | Keterangan | Sumber |
|---|---|---|---|
| [x] | Lantai | Ubin batu dungeon modular | DungeonModularPack |
| [x] | Dinding | Dinding batu modular | DungeonModularPack |
| [x] | Bookshelf | Rak dungeon berisi buku, dipakai sebagai dekorasi perimeter | Multistory Dungeons 2 |
| [x] | Alchemy Desk | Meja alkimia dengan buku sihir dan botol/potion; variasi layout di setiap level | Multistory Dungeons 2; Blue Olive Studio |
| [ ] | Barrels | Tumpukan tong kayu. Cover ideal untuk Shooter | |
| [ ] | Pintu | Pintu kayu besar berbingkai besi. Perlu kondisi terkunci dan terbuka (atau animasi membuka) | |
| [ ] | Altar Grimoire | Mimbar kayu (*lectern*) dengan buku sihir raksasa yang terbuka, dikelilingi candelabra | |
| [x] | Dekorasi **[opsional]** | Torch dan pilar dungeon, lilin, buku sihir, botol ramuan | DungeonModularPack; Multistory Dungeons 2; Blue Olive Studio |

Catatan teknis: ukuran prop penghalang sebaiknya mendekati ukuran kotak greybox sekarang. Kalau beda jauh, posisi cover point dan jalur NavMesh ikut berubah, dan perilaku AI perlu dicek ulang.

---

## 5. VFX (partikel) & pencahayaan

| | Efek | Keterangan |
|---|---|---|
| [x] | Jejak proyektil | Trail sihir pada Panah & Bola Sihir player (`TrailRenderer` + aura partikel) |
| [ ] | Api lilin | Berkedip, dengan point light |
| [x] | Efek kena serangan | Percikan energi/debu magis berkualitas tinggi dari Cartoon FX Remaster & Free Slash (`CFXR4 Sword Hit PLAIN`, `CFXR4 Sword Hit FIRE`, `CFXR Hit D 3D`, `Impact`, `CFXR Explosion 1`) |
| [ ] | Partikel Altar | Cahaya emas yang naik, penanda titik interaksi |
| [x] | Tebasan melee **[Tambahan]** | Curved 3D Mesh Ribbons yang disesuaikan (clean & punchy): Pedang (`VFX_SwordSlash_Clean`), Tombak (`VFX_SpearThrust_Clean`), Palu (`CFXR2 Ground Hit`), Cakar/Tinju (`VFX_ClawSwipe` 3-claw scratch) |
| [x] | Ledakan AoE **[Tambahan]** | Tongkat Sihir (`CFXR Explosion 1` pada benturan `MagicOrbProjectile`) |
| [ ] | Jejak dash **[Tambahan]** | Saat player menekan Space |
| [ ] | Musuh mati **[Tambahan]** | Misalnya hancur jadi debu |

**Pencahayaan:** ruangan agak redup (*dim dungeon*) dengan cahaya hangat, plus point light di lilin, lentera meja, dan botol ramuan, supaya proyektil lebih menonjol.

---

## 6. Audio

Slider Volume Utama, Musik, dan Efek di Pengaturan sudah berfungsi, tapi belum ada suaranya.

| | Kategori | Aset | Sumber |
|---|---|---|---|
| [ ] | Musik **[Tambahan]** | Main menu | |
| [ ] | Musik **[Tambahan]** | Saat combat | |
| [ ] | Musik **[Tambahan, opsional]** | Victory dan Game Over | |
| [ ] | Ambience | Gema ruang bawah tanah, atau suara cairan mendidih | |
| [ ] | SFX gerak | Langkah kaki di kayu/batu | |
| [ ] | SFX gerak **[Tambahan]** | Dash | |
| [ ] | SFX senjata | Satu suara serangan per senjata (6) | |
| [ ] | SFX senjata | Suara kena: logam, kayu, sihir | |
| [ ] | SFX game | Kaca ramuan pecah / energi mistis saat MathGate aktif | |
| [ ] | SFX game **[Tambahan]** | Pintu terbuka dan terkunci | |
| [ ] | SFX game **[Tambahan]** | Musuh mati, player terluka, player mati | |
| [ ] | SFX UI **[Tambahan]** | Pindah menu, pilih menu, ambil kartu, Victory | |

---

## Sumber aset gratis yang gayanya cocok

| Jenis | Sumber |
|---|---|
| Karakter + animasi | [Mixamo](https://www.mixamo.com), KayKit (Dungeon Remastered, Adventurers) |
| Props & lingkungan | Quaternius (Medieval / Fantasy packs), Kenney (Fantasy / Dungeon kit), bagian Free di Unity Asset Store |
| Audio | Kenney (RPG Audio, UI Audio), [freesound.org](https://freesound.org), [OpenGameArt](https://opengameart.org) |

Cek lisensi setiap aset sebelum dipakai (CC0 paling aman), lalu catat di halaman Kredit.
