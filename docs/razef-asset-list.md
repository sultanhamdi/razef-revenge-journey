# Razef's Revenge Journey: Daftar Kebutuhan Aset

Daftar aset art dan audio yang dibutuhkan untuk rilis final. Sumber utamanya [GDD §6](gdd-razef-revenge-journey.md). Aset di luar GDD ditandai **[Tambahan]**.

- **Status saat ini:** karakter dan senjata sudah memakai model (lihat [dokumen desain §17](razef-design.md)). Pintu, Altar, dan proyektil juga sudah memakai aset (dokumen desain §10). Lantai dan dinding memakai DungeonModularPack; enam level kini dihias bervariasi dengan Multistory Dungeons 2 dan Blue Olive Studio. Audio sudah terpasang (§6). UI sudah final (gaya "Lab Alkemis Malam").
- **Syarat GDD:** rilis final **tidak boleh** memakai primitive Unity (Cube, Capsule).
- **Gaya:** Stylized 3D / hand-painted, tema **Medieval Fantasy Alchemy Lab** (kayu hangat, emas/kuningan, cahaya lilin, buku sihir). Semua aset harus bergaya serupa.

Centang `[x]` kalau asetnya sudah didapat. Kolom **Sumber** diisi nama pack atau link, supaya bisa dicatat di halaman Kredit.

---

## 1. Karakter (model 3D + animasi)

| | Aset | Model (saran GDD) | Animasi | Sumber |
|---|---|---|---|---|
| [x] | **Player** (Razef, sang alkemis) | Penyihir berjubah / *apprentice* | Idle, Walk/Run, Melee Swing (pedang/palu/tombak), Ranged Shoot/Cast (busur/tongkat), Death. **[Tambahan]** Punch (tangan kosong), Dodge/Dash, Hit | **Dipilih:** [Battle Wizard Poly Art](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/battle-wizard-poly-art-128097) (sudah ada animasi) |
| [x] | **Vanguard** (melee tank) | Clay Golem, atau ksatria berzirah karat | Heavy Idle, Slow Walk/Lumber, Heavy Smash, Death. **[Tambahan]** Hit | **Terpasang:** golem dari [Giant Animations Free](https://assetstore.unity.com/packages/3d/animations/giant-animations-free-215962) (Kevin Iglesias). Paket ini sudah berisi model golem, jadi [Giant Monster Model Golem](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/giant-monster-model-golem-278960) tidak dipakai. Animasi mati meminjam milik Lich. |
| [x] | **Vanguard Elite** **[Tambahan]** | Model Vanguard yang diperbesar dengan warna lain (misalnya golem retak bercahaya) | sama dengan Vanguard | **Dipilih:** golem yang sama, varian merah |
| [x] | **Shooter** (ranged sniper) | Plague Doctor, atau Floating Grimoire | Idle, Quick Run, Take Cover/Crouch, Cast/Shoot, Death. **[Tambahan]** Hit | **Dipilih:** [Mini Legion Lich PBR HP Polyart](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/mini-legion-lich-pbr-hp-polyart-91497) (sudah ada animasi) |
| [x] | **Flanker** (lincah) | Homunculus kecil, atau Shadow Imp | Fast Idle, Sprint, Quick Strike, Death. **[Tambahan]** Hit | **Dipilih:** [Goblins Characters with Animations](https://assetstore.unity.com/packages/3d/characters/goblins-characters-with-animations-129599) |

Catatan:
- Kolom **Sumber** di atas berisi pilihan tim (2026-10-20). Centang `[x]` setelah model diimpor dan terpasang di prefab musuh/player.
- Kelima pilihan di atas adalah aset Unity Asset Store. Aman di-commit karena repo private.
- Gayanya campuran *Poly Art*/*PolyArt* (Battle Wizard, Mini Legion) dan model lain (Giant Golem, Goblins). Cek dulu apakah warna dan tingkat detailnya cocok kalau dilihat bersama dari kamera top-down.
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
| [x] | Proyektil musuh | Shooter | partikel (`VFXBuilder.GlowCore`) |

---

## 3. Ikon 2D (untuk UI)

| | Aset | Jumlah | Dipakai di | Sumber |
|---|---|---|---|---|
| [x] | Ikon senjata | 6 (termasuk tinju) | HUD dan kartu MathGate. GDD §7.1 minta "ikon senjata saat ini"; sekarang masih belah ketupat berisi huruf | |
| [x] | Ikon buff **[Tambahan, opsional]** | 15 | Daftar buff di HUD dan kartu MathGate (sekarang hanya teks) | |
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
| [x] | Pintu | Slab batu yang turun ke lantai (tidak ada model pintu kayu di paket mana pun) | DungeonModularPack `Wall_A` |
| [x] | Altar Grimoire | Mimbar kayu (*lectern*) dengan buku sihir raksasa yang terbuka, dikelilingi candelabra | Blue Olive Studio (Magic Book-Stand, Magic Book-Opened, Floor Candle Holder) |
| [x] | Dekorasi **[opsional]** | Torch dan pilar dungeon, lilin, buku sihir, botol ramuan | DungeonModularPack; Multistory Dungeons 2; Blue Olive Studio |
| [x] | Bola armilari **[Tambahan]** | Penanda di samping Altar Safe Room, cincinnya berputar | Buatan sendiri (Blender lewat MCP) |
| [x] | Gugus kristal mana **[Tambahan]** | 3 ukuran, di dinding koridor | Buatan sendiri (Blender lewat MCP) |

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

Sudah terpasang (lihat [dokumen desain §16](razef-design.md)). File ada di `Assets/_Game/Audio/`. Pembagian suara ke kejadian diatur di `Assets/_Game/Resources/AudioLibrary.asset`.

| | Kategori | Aset | Sumber |
|---|---|---|---|
| [x] | Musik **[Tambahan]** | Main menu | Memoraphile, *Spooky Dungeon* (OpenGameArt) |
| [x] | Musik **[Tambahan]** | Saat combat: dipakai ambience, bukan musik | dungeon_ambient_1 |
| [x] | Musik **[Tambahan, opsional]** | Victory (lagu main menu). Game Over: musik memudar ke senyap | Memoraphile, *Spooky Dungeon* |
| [x] | Ambience | Gema ruang bawah tanah | `dungeon_ambient_1.ogg` (kemungkinan *Dungeon Ambience* oleh yd di OpenGameArt; perlu dikonfirmasi) |
| [x] | SFX gerak | Langkah kaki | Kenney RPG Audio (CC0) |
| [x] | SFX gerak **[Tambahan]** | Dash | Kenney RPG Audio |
| [x] | SFX senjata | Satu suara serangan per senjata (6) | Kenney RPG Audio. Tidak ada suara sihir, jadi Tongkat memakai `handleCoins` |
| [x] | SFX senjata | Suara kena (`chop`) | Kenney RPG Audio |
| [ ] | SFX game | Kaca ramuan pecah / energi mistis saat MathGate aktif. Sementara memakai buku terbuka (`bookOpen`) | perlu pack sihir |
| [x] | SFX game **[Tambahan]** | Pintu terbuka dan masuk pintu | Kenney RPG Audio |
| [x] | SFX game **[Tambahan]** | Musuh mati, player terluka | Kenney RPG Audio |
| [x] | SFX UI **[Tambahan]** | Pindah menu, pilih menu, geser dan ambil kartu | Kenney RPG Audio |

---|---|---|---|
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

## Kandidat aset (hasil pencarian 2026-10-18)

Semua link di bawah gratis. Lisensi dan isi pack diambil dari halaman masing-masing, tapi **cek lagi sebelum download**, karena isi dan lisensi bisa berubah.

Arti lisensi:
- **CC0**: bebas dipakai, tidak wajib mencantumkan kredit (tetap sopan dicantumkan).
- **CC BY**: bebas dipakai, **wajib** mencantumkan nama pembuat di halaman Kredit.

### Rekomendasi utama: satu gaya untuk karakter

Pack KayKit (Kay Lousberg) dibuat dengan gaya low-poly yang sama dan satu tekstur gradien. Karakter player dan musuhnya sudah di-rig dan punya banyak animasi, jadi tidak perlu Mixamo.

| Untuk | Pack | Isi yang relevan | Lisensi |
|---|---|---|---|
| Player | [KayKit Character Pack: Adventurers](https://kaylousberg.itch.io/kaykit-adventurers) | Versi gratis: Knight, Barbarian, Rogue, **Mage**, Ranger. 75 animasi (idle, jalan, lari, **dodge**, hit, death, serangan melee, dll.). Bonus senjata: pedang, kapak, perisai, **busur** + panah, **tongkat** + buku | CC0, FBX/GLTF |
| Musuh | [KayKit Character Pack: Skeletons](https://kaylousberg.itch.io/kaykit-skeletons) | Versi gratis: 4 skeleton (misalnya Warrior → Vanguard, Mage → Shooter, Rogue/Minion → Flanker). 90+ animasi | CC0 |
| Lingkungan | [KayKit Dungeon Remastered](https://kaylousberg.itch.io/kaykit-dungeon-remastered) | 200+ aset: dinding, lantai, **pintu**, tangga, **tong (barrels)**, **meja**, kursi, peti, peti kayu, banner. Ada FBX khusus Unity | CC0 |

Catatan:
- Skeleton **berbeda dari saran model GDD** (golem, plague doctor, imp). GDD hanya memberi contoh ("atau"), jadi masih boleh, tapi sebaiknya disepakati tim dulu. Kalau mau sesuai GDD, lihat alternatif musuh di bawah.
- Kalau memakai karakter KayKit, Mixamo (catatan di §1) tidak perlu lagi.

### Alternatif & pelengkap

| Untuk | Pack | Isi yang relevan | Lisensi |
|---|---|---|---|
| Musuh (alternatif) | [Quaternius Ultimate Monsters](https://quaternius.com/packs/ultimatemonsters.html) | 50 monster dengan animasi. Daftar monsternya tidak tertulis di halaman, jadi belum pasti ada golem atau imp | CC0, FBX/OBJ/Blend/glTF |
| Musuh (alternatif) | [Quaternius LowPoly Animated Monsters](https://quaternius.itch.io/lowpoly-animated-monsters) | Monster beranimasi: punch, attack, jump, flying, walk (bat, dragon, skeleton, slime) | CC0 |
| Player (alternatif) | [Quaternius LowPoly RPG Characters](https://opengameart.org/content/lowpoly-rpg-characters) | 6 karakter fantasi sudah di-rig dan beranimasi, termasuk **wizard** | CC0 |
| Senjata | [Quaternius LowPoly Medieval Weapons](https://quaternius.itch.io/lowpoly-medieval-weapons) | 22 senjata: pedang, **palu**, busur, kapak, perisai | CC0 |
| Senjata | [Quaternius Ultimate RPG Items](https://opengameart.org/content/low-poly-rpg-pack) | 100+ item: pedang, belati, **tongkat**, helm, permata | CC0 |
| Props alkimia | [Quaternius Fantasy Props MegaKit](https://quaternius.com/packs/fantasypropsmegakit.html) ([versi OpenGameArt](https://opengameart.org/content/fantasy-props-megakit)) | Versi gratis 94 model: **ramuan (potion)**, perabot, peti, perkakas, senjata. Belum pasti ada rak buku, lilin, atau mimbar | CC0 |
| Props lab | [Lab Assets (OpenGameArt)](https://opengameart.org/content/lab-assets) | Botol kaca, pembakar, meja lab. Tidak ada kuali dan rak buku | CC0, FBX/GLB |
| Lingkungan (alternatif) | [Quaternius LowPoly Modular Dungeon](https://quaternius.itch.io/lowpoly-modular-dungeon-pack) | 45+ potongan dungeon modular | CC0 |

Catatan soal Quaternius: pack lama berlisensi CC0. Untuk pack baru, Quaternius kini memakai lisensi sendiri (QAL v1.0): tetap gratis untuk proyek komersial tanpa kredit, tapi aset tidak boleh dijual atau dibagikan ulang secara terpisah. Cek lisensi di halaman pack sebelum dipakai.

### Ikon 2D

| Pack | Isi | Lisensi |
|---|---|---|
| [game-icons.net](https://game-icons.net/) | 4.180 ikon vektor (SVG, warna bisa diganti): pedang, busur, palu, tombak, tongkat, kepalan tangan, ramuan, monster, dan ikon efek untuk buff | **CC BY 3.0**: wajib kredit "Lorc, Delapouite & contributors" |
| [1-Bit Icons (thkaspar)](https://thkaspar.itch.io/1-bit-icons) | Ikon pixel 1-bit: pedang, palu, busur, botol ramuan | CC0 |

game-icons.net paling cocok untuk UI sekarang: ikonnya bisa diwarnai emas atau kuningan dan diekspor ke PNG.

### Audio

| Untuk | Pack | Lisensi |
|---|---|---|
| SFX senjata & RPG | [Kenney: 50 RPG Sound Effects](https://opengameart.org/content/50-rpg-sound-effects) | CC0 |
| SFX benturan / kena | Kenney Impact Sounds, di [kenney.nl/assets](https://kenney.nl/assets) (kategori Audio) | CC0 |
| SFX UI | [Kenney: 51 UI Sound Effects](https://opengameart.org/content/51-ui-sound-effects-buttons-switches-and-clicks) | CC0 |
| Ambience | [Loopable Dungeon Ambience (JaggedStone)](https://opengameart.org/content/loopable-dungeon-ambience): angin rendah dan tetesan air, bisa di-loop | CC0 |
| Musik | [Spooky Dungeon (Memoraphile)](https://opengameart.org/content/spooky-dungeon): musik dungeon 8-bit, bisa di-loop | CC0 / CC-BY (pilih CC0 di halamannya) |
| Musik & SFX lain | Cari di [OpenGameArt](https://opengameart.org) dengan filter lisensi CC0, atau di [freesound.org](https://freesound.org) | per file, cek satu per satu |

### Cocok dengan gaya UI "Lab Alkemis Malam"

Gaya UI: kaca gelap kehijauan, bingkai kuningan, cahaya ramuan hijau, suasana malam yang redup (lihat [spec UI](superpowers/specs/2026-10-14-ui-overhaul-design.md) §2).

Pack gratis yang persis bernuansa ini **jarang ada**. Sebagian besar pack gratis bergaya kartun terang. Nuansa "malam" lebih banyak didapat dari **pencahayaan dan warna** daripada dari modelnya sendiri:
1. **Warnai ulang** tekstur pack ke palet UI. Pack KayKit memakai satu tekstur gradien, jadi cukup satu file yang diedit: kayu gelap, logam kuningan, cairan hijau ramuan.
2. **Pencahayaan URP:**
   - ruangan gelap dengan ambient teal tua (`#0B1A1D`);
   - point light hangat di lilin;
   - point light hijau (`#7FD6AD`) di botol ramuan.
3. **Post-processing:**
   - Bloom, supaya ramuan dan proyektil tampak bersinar;
   - Vignette;
   - Color grading: bayangan ke arah teal, highlight ke arah emas.
4. **Material emissive** (bercahaya) untuk cairan ramuan, kristal tongkat, dan rune pedang.

| Untuk | Pack | Kenapa cocok | Lisensi |
|---|---|---|---|
| VFX sihir | [Hovl Studio: Magic Effects FREE](https://assetstore.unity.com/packages/vfx/particles/spells/magic-effects-free-247933) | Aura, efek kena, tebasan, AoE, percikan, dan **lingkaran sihir** (cocok untuk Altar). Mendukung URP. Warnanya bisa diganti ke hijau ramuan atau emas | Unity Asset Store EULA |
| Partikel dasar | [Kenney Particle Pack](https://opengameart.org/content/particle-pack-80-sprites) | 80+ sprite partikel: api lilin, asap, sihir, percikan, listrik | CC0 |
| Ramuan | [3D Low Poly Potions and Flasks (GualtierisGG)](https://gualtierisgg.itch.io/3d-low-poly-potions-and-flasks) | 93 botol dan labu dalam 3 variasi warna. Tinggal diberi material emissive hijau | CC0 (bayar sesukanya, boleh 0) |
| Rak buku alkemis | [Stylized Alchemist's Barrel Bookshelf (R.gurjar)](https://sketchfab.com/3d-models/stylized-alchemists-barrel-bookshelf-7d1198d993ba4aa3ac059a725ddeb369) | Rak dari tong besar berisi lilin, gulungan, botol ramuan, buku, dan bola dunia. Warnanya terang, perlu digelapkan | CC BY 4.0 (wajib kredit) |
| Dungeon hand-painted | [Stylized Hand Painted Dungeon (Free), L2S ARTS](https://assetstore.unity.com/packages/3d/environments/stylized-hand-painted-dungeon-free-173934) | Gaya hand-painted seperti di GDD. Dibuat untuk Unity 2018, jadi materialnya perlu dikonversi ke URP | Unity Asset Store EULA |
| Props lab alkimia | [Alchemy Lab Props (Mana Station)](https://assetstore.unity.com/packages/3d/props/furniture/alchemy-lab-props-41758) | Props lab alkimia, ukurannya 234 MB. Gayanya belum dicek, jadi lihat screenshot di halamannya dulu. Pack lama (Unity 4.6), perlu konversi URP | Unity Asset Store EULA |
| Props lab | [Free Laboratory Pack (StormBringer Studios)](https://assetstore.unity.com/packages/3d/props/tools/free-laboratory-pack-123782) | Props lab kecil (5 MB) | Unity Asset Store EULA |

**Penting untuk aset Unity Asset Store:**
- Lisensi EULA Asset Store membolehkan aset dipakai di dalam game.
- Tapi file aslinya **tidak boleh dibagikan** dalam bentuk mentah.
- Repo [GimCerdas_Kelompok_F_ETS](https://github.com/sultanhamdi/GimCerdas_Kelompok_F_ETS) ada di GitHub. Kalau repo-nya **publik**, jangan commit aset Asset Store ke sana. Pilihannya:
  - jadikan repo private; atau
  - masukkan folder asetnya ke `.gitignore`, lalu setiap anggota tim mengunduhnya sendiri dari Asset Store (gratis, pakai akun masing-masing).
- Aset CC0 dan CC BY aman di-commit.

### Yang belum ketemu versi gratisnya

- **Plague Doctor yang sudah di-rig**: semua yang ditemukan berbayar. Alternatifnya Mage dari KayKit Skeletons, atau model dari Quaternius Ultimate Monsters.
- **Golem dan imp** dengan gaya yang sama: belum terkonfirmasi ada di pack gratis. Isi Quaternius Ultimate Monsters perlu dicek langsung.
- **Rak buku, lilin, kuali, dan mimbar Altar** dengan lisensi CC0: kemungkinan ada di Quaternius Fantasy Props MegaKit, tapi isinya belum terkonfirmasi. Kalau tidak ada, cari di [OpenGameArt](https://opengameart.org) atau [Sketchfab](https://sketchfab.com) dengan filter "Downloadable" + lisensi CC.

---

## 7. Rencana: Level 6, boss naga **[Tambahan]**

Tim menambah **Level 6** setelah Level 5: satu boss terakhir berbentuk **naga**. **Sudah diimplementasikan**, lihat [dokumen desain §18](razef-design.md).

### Kandidat aset

| Untuk | Aset | Catatan |
|---|---|---|
| Boss (naga) | [Dragon for Boss Monster: HP](https://assetstore.unity.com/packages/3d/characters/creatures/dragon-for-boss-monster-hp-79398) | Versi *HP* (hand-painted), lebih cocok dengan gaya stylized |
| Boss (naga) | [Dragon for Boss Monster: PBR](https://assetstore.unity.com/packages/3d/characters/creatures/dragon-for-boss-monster-pbr-78923) | Model yang sama, material PBR (lebih realistis). Pilih salah satu |
| Arena boss | [Inferno World: Free Low Poly 3D Models](https://assetstore.unity.com/packages/3d/environments/fantasy/inferno-world-free-low-poly-3d-models-328402) | Lingkungan api/lava untuk ruangan boss |

### Kandidat cadangan

| Aset | Bisa dipakai untuk |
|---|---|
| [Battle Wizard PBR](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/battle-wizard-pbr-127652) | Alternatif player (versi PBR dari Battle Wizard Poly Art) |
| [Mini Legion Rock Golem PBR HP Polyart](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/mini-legion-rock-golem-pbr-hp-polyart-94707) | Alternatif Vanguard, satu seri dengan Lich (Shooter), jadi gayanya pasti sama |
| [Mini Legion Footman PBR HP Polyart](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/mini-legion-footman-pbr-hp-polyart-86576) | Musuh tambahan, atau pengawal boss |
| [Skeleton Necromancer](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/skeleton-necromancer-329066) | Alternatif Shooter, atau musuh tambahan |

### Keputusan (2026-10-20)

1. **Posisi:** Level 6 adalah level tambahan setelah Level 5. Level 1–5 tetap persis sesuai GDD, dan Victory pindah ke setelah boss kalah.
2. **MathGate:** ada MathGate terakhir setelah Level 5. Threat Estimation-nya menampilkan boss (misalnya "1 Boss").
3. **Serangan naga** [Asumsi, rekomendasi yang disetujui]:
   - **Napas api:** AoE kerucut di depan naga.
   - **Cakar:** serangan jarak dekat.
   - **Hentakan sayap:** mendorong player menjauh (knockback).
   - **Fase 2** saat HP < 50%: serangan lebih cepat, dan muncul genangan api di lantai.
4. **AI:** Utility AI + FSM seperti musuh lain. Naga memilih serangan berdasarkan jarak dan stat player saat ini. AI Debug Mode (F1) ikut menampilkan state, target, dan skor utility-nya.
5. **Angka:** HP, damage, dan kecepatan diisi angka awal yang seimbang dengan build akhir player, ditandai **[Asumsi]**, lalu disesuaikan tim setelah dicoba.

Detail desain dan angkanya ada di [dokumen desain §18](razef-design.md).
