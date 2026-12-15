# GAME DESIGN DOCUMENT (GDD)

## ISAAC'S EQUATION: DUNGEON GATE

> Catatan: "Isaac's Equation: Dungeon Gate" adalah judul kerja awal. Game final bernama **Razef's Revenge Journey**; semua mekanik di dokumen ini tetap berlaku.

**Topik UTS:** Topik 6 – MathGate Tactics (Risk & Battle)
**Genre:** Top-Down Dungeon Crawler / Tactical Action
**Platform:** PC (Windows / WebGL)
**Target Durasi Main:** 5–10 Menit (Vertical Slice)

## 1. RINGKASAN PROYEK (CORE CONCEPT)

**Isaac's Equation** adalah game *top-down tactical dungeon crawler* di mana pemain harus bertahan hidup melewati 5 level ruang bawah tanah (dungeon). Pada setiap pergantian level, pemain dihadapkan pada sistem **MathGate (Treasure Chest)** yang menawarkan modifikasi senjata secara matematis (*buff* dan *trade-off*). Keputusan yang diambil pemain akan mengubah status karakter, yang secara langsung akan dibaca dan direspons oleh AI musuh menggunakan *Utility AI*, menciptakan pertempuran taktis yang dinamis.

## 2. ALUR PERMAINAN (GAMEPLAY LOOP)

1. **Spawn / Safe Room:** Pemain memulai permainan di ruangan aman dan memilih 1 dari 3 senjata awal secara acak.

2. **Combat Room (Fase Bertarung):** Pemain memasuki ruangan berikutnya. Pintu terkunci. Pemain harus mengalahkan semua NPC musuh di dalam ruangan menggunakan senjata dan kemampuan taktis (menghindar, berlindung).

3. **Level Cleared & MathGate (Fase Pilihan):** Setelah ruangan bersih, sebuah *Treasure Chest* muncul.

   * Pemain berinteraksi dengan Chest.

   * UI mem-pause game, menampilkan **Threat Estimation** (estimasi musuh di level berikutnya, misal: "3 Shooter, 2 Melee").

   * UI memberikan 4 Opsi Acak (2 Senjata Baru, 2 Buff untuk senjata saat ini).

   * Pemain memilih satu opsi. Keputusan bersifat permanen.

4. **Progression:** Pemain maju ke Level 2. Loop berulang hingga Level 5 selesai.

5. **Win/Lose Condition:** Menang jika menyelesaikan Level 5. Kalah jika HP pemain mencapai 0.

## 3. MEKANIK MATHGATE & PERSENJATAAN

Setiap interaksi peti memberikan opsi peningkatan status (Buff) yang disertai penalti matematis (Trade-off).

### 3.1. Senjata Dasar (Base Stats)

Karakter dasar memiliki HP 100, Base Damage 10, Move Speed 5.0, Defense 0%.

* **Pedang (Sword):** Balanced Melee (Range: 2.5, Speed: 0.5s, Move +0%, Def +10%, Dmg: 15)

* **Panah (Bow):** Agile Ranged (Range: 15.0, Speed: 0.3s, Move +15%, Def -15%, Dmg: 12)

* **Tombak (Spear):** Mid-Range Pierce (Range: 4.5, Speed: 0.8s, Move -5%, Def +0%, Dmg: 18)

* **Palu (Warhammer):** Heavy AoE (Range: 3.5 (360°), Speed: 1.5s, Move -20%, Def +20%, Dmg: 30)

* **Tongkat (Magic Staff):** Tactical Nuke (Range: 12.0, Speed: 1.0s, Move +0%, Cast Delay 0.2s, Dmg: 25)

### 3.2. MathGate Buffs (Trade-Off System)

*Opsi ini muncul spesifik mengikuti senjata yang sedang dipegang pemain.*

**Buff Pedang:**

1. *Bloodthirsty:* Lifesteal 5% **TETAPI** Max HP x0.7 (-30%).

2. *Dual Wield:* Attack Speed x0.5 (Cepat) **TETAPI** Defense -40%.

3. *Heavy Blade:* Damage x1.7 **TETAPI** Move Speed x0.75.

**Buff Panah:**

1. *Spread Shot:* 3 Proyektil **TETAPI** Range x0.5 (-50%).

2. *Sniper String:* Damage x2.5 **TETAPI** Attack Speed x1.6 (Melambat 60%).

3. *Agility Draw:* Move Speed x1.3 **TETAPI** Damage x0.7 (-30%).

**Buff Tombak:**

1. *Phalanx Stance:* Defense +60% **TETAPI** Move Speed x0.6.

2. *Long Reach:* Range x1.75 **TETAPI** Attack Speed x1.3 (Melambat 30%).

3. *Lightning Thrust:* Attack Speed x0.3 **TETAPI** Damage x0.6 (-40%).

**Buff Palu Perang:**

1. *Earthquake:* Radius AoE x2.0 **TETAPI** Damage x0.6 (-40%).

2. *Berserker Smash:* Damage x2.2 **TETAPI** Defense -50% (Glass Cannon).

3. *Lightweight Alloy:* Move Speed +1.0 (Normal) **TETAPI** Knockback Force = 0.

**Buff Tongkat Sihir:**

1. *Overcharge:* Damage x2.0 **TETAPI** Cast Delay +1.0 detik.

2. *Mana Shield:* Defense +50% **TETAPI** Range x0.6 (-40%).

3. *Homing Missile:* Proyektil mengejar target (Sudut 45°) **TETAPI** Damage x0.6 (-40%).

## 4. DESAIN LEVEL & PROGRESI MUSUH

Game terdiri dari 5 Level berurutan. Area berupa ruangan tertutup dengan berbagai objek batu/pilar sebagai rintangan (Cover). Setiap level akan meningkatkan jumlah dan variasi taktik musuh. Total maksimal musuh di arena dijaga 5 NPC untuk menjaga kestabilan performa dan AI.

* **Level 1 (The Basics):**

  * *Rintangan:* Sedikit (ruangan relatif terbuka).

  * *Musuh:* 3 Vanguard (Melee).

  * *Tujuan:* Pengenalan movement dan kiting.

* **Level 2 (Introduction to Ranged):**

  * *Rintangan:* Beberapa pilar di tengah.

  * *Musuh:* 2 Vanguard (Melee), 1 Shooter (Ranged).

  * *Tujuan:* Pemain mulai harus berlindung dari tembakan proyektil.

* **Level 3 (Tactical Cover):**

  * *Rintangan:* Banyak dinding sekat.

  * *Musuh:* 1 Vanguard (Melee), 3 Shooter (Ranged).

  * *Tujuan:* Memaksa AI Shooter menggunakan Cover System. Pemain harus merespons taktik bersembunyi musuh.

* **Level 4 (The Ambush):**

  * *Rintangan:* Labirin simetris sederhana.

  * *Musuh:* 2 Vanguard (Melee), 1 Shooter (Ranged), 2 Flanker (Support/Agile).

  * *Tujuan:* Menguji sistem Group Coordination dan Flanking dari musuh.

* **Level 5 (The Final Swarm):**

  * *Rintangan:* Penuh dengan lorong dan pilar.

  * *Musuh:* 2 Vanguard (Elite/High HP), 2 Shooter (Ranged), 1 Flanker.

  * *Tujuan:* Ujian puncak. AI Utility musuh bekerja pada performa tertinggi merespons ekstremnya status buff pemain dari level 1-4.

## 5. ARSITEKTUR AI MUSUH (Memenuhi Requirement UTS)

Sistem AI dibangun secara modular.

### 5.1. Komponen Dasar

* **Perception:** Menggunakan Cone FOV (Field of View) dan `Physics.Raycast` untuk Line of Sight. Halangan ruangan memblokir penglihatan.

* **Memory:** `LastKnownPosition` (Vector3) dicatat saat Line of Sight terputus. AI akan mengeksekusi State *Search* ke posisi ini.

* **Navigation:** Unity `NavMeshAgent` digunakan untuk bergerak menghindari batu (Obstacle Avoidance).

### 5.2. Tipe AI (Utility AI & FSM)

Keputusan AI dihitung menggunakan skoring yang mempertimbangkan kondisi pemain (dampak dari MathGate).

1. **Vanguard (Melee Tank)**

   * *Aksi:* Patrol, Chase, Attack.

   * *Utility Check:* Jika pemain menggunakan stat Defense sangat rendah (misal efek *Berserker Smash*), skor `Chase` dan `Aggression` Vanguard ditingkatkan, mengabaikan jarak aman.

2. **Shooter (Ranged Sniper)**

   * *Aksi:* Patrol, Take Cover, Shoot, Flee.

   * *Utility Check:* Jika HP sendiri rendah atau pemain memakai senjata Melee dan mendekat, skor `Take Cover` naik. Mereka mencari `Cover Point` terdekat yang aman dari pandangan pemain (menggunakan raycast ke arah pemain).

3. **Flanker (Agile)**

   * *Aksi:* Flank Position, Backstab.

   * *Tactical Behavior:* Tidak mendekati pemain secara lurus. Selalu menargetkan titik NavMesh di radius samping/belakang pemain.

## 6. KEBUTUHAN ASET & ESTETIKA (Polishing)

Mengacu pada gaya visual *Stylized 3D* / *Hand-painted*, game ini akan mengambil tema **Medieval Fantasy Alchemy Lab**. Semua aset 3D harus bergaya serupa (kayu hangat, emas/kuningan, cahaya lilin, dan buku-buku sihir). Dilarang menggunakan *primitive object* Unity (Cube, Capsule) pada rilis final.

### 6.1. Karakter (3D Models & Mixamo Animations)

* **Player (Sang Alkemis):**

  * *Model:* Karakter berjubah penyihir atau *apprentice*.

  * *Animasi:* Idle, Walk/Run, Melee Swing (Pedang/Palu/Tombak), Ranged Cast/Shoot (Panah/Tongkat), Death.

* **Vanguard Enemy (Melee Tank):**

  * *Model:* *Clay Golem* (Batu liat/Kayu tebal) atau Ksatria Baju Zirah Berkarat.

  * *Animasi:* Heavy Idle, Slow Walk/Lumber, Heavy Smash (Attack), Death.

* **Shooter Enemy (Ranged Sniper):**

  * *Model:* *Plague Doctor* atau *Floating Grimoire* (Buku sihir melayang).

  * *Animasi:* Idle, Quick Run, Take Cover/Crouch, Cast Spell/Shoot, Death.

* **Flanker Enemy (Agile):**

  * *Model:* *Homunculus* kecil atau *Shadow Imp*.

  * *Animasi:* Fast Idle, Sprint (menempel ke tanah), Quick Strike, Death.

### 6.2. Persenjataan (Weapon Models)

Senjata harus terlihat magis atau bernuansa alkimia.

* **Pedang:** Pedang pendek dengan ukiran *rune*.

* **Panah:** *Crossbow* mekanik kayu atau busur energi.

* **Tombak:** *Halberd* berkarat atau tongkat dengan ujung kristal tajam.

* **Palu:** Palu tempa besi berat peninggalan *blacksmith*.

* **Tongkat Sihir:** Tongkat kayu berukir dengan lampu lilin atau botol *potion* menyala di ujungnya.

### 6.3. Lingkungan & Desain Arena (Environment & Props)

Arena berbentuk ruangan tertutup yang dipenuhi perkakas laboratorium alkimia.

* **Lantai & Dinding:** Tekstur lantai kayu papan tebal atau ubin batu (Castle/Dungeon tile). Dinding kayu berpanel atau batu bata gelap.

* **Obstacles & Cover Points (Pemblokir NavMesh & Line of Sight):**

  * *Bookshelf:* Lemari buku kayu tinggi berisi buku tebal, perkamen, dan jam pasir (objek besar pemblokir FOV).

  * *Alchemy Desks:* Meja kayu berat berisi timbangan kuningan, lumpang (*mortar*), dan botol ramuan berpendar hijau/ungu.

  * *Barrels:* Tumpukan tong kayu di sudut ruangan (sebagai *Cover Point* yang ideal bagi musuh *Shooter*).

* **Pintu (Doors):** Pintu kayu raksasa berbingkai besi yang terkunci dan terbuka otomatis (menggunakan skrip sederhana `Vector3.Lerp` atau animasi).

### 6.4. Node MathGate (Pengganti Treasure Chest)

Alih-alih menggunakan peti harta karun biasa, titik interaksi MathGate diubah agar sesuai dengan tema:

* **Altar Grimoire:** Sebuah mimbar kayu (*lectern*) di tengah ruangan yang menopang buku sihir terbuka berukuran raksasa.

* *VFX:* Dikelilingi cahaya lilin (*candelabra*) dan memancarkan partikel cahaya kuning/emas (hologram sihir) ke atas untuk menandakan titik interaksi.

### 6.5. Visual Effects (VFX) & Audio (SFX)

* **Pencahayaan (Lighting):** Menggunakan warna hangat (*warm lighting*). *Point lights* ditempatkan pada lilin, lentera meja, dan botol ramuan (*potions*). Suasana ruangan agak redup (*dim dungeon*) agar tembakan dan proyektil lebih menonjol.

* **VFX Partikel:**

  * Jejak proyektil (trail) sihir.

  * Api lilin berkedip.

  * Cipratan partikel bercahaya (bukan darah, melainkan energi/debu magis) saat musuh atau pemain terkena *hit*.

* **Audio (SFX):**

  * Suasana (*ambience*): Gema ruang bawah tanah atau suara cairan mendidih.

  * Langkah kaki di atas kayu/batu.

  * Suara kaca pecah (*potion*) atau energi mistis saat *MathGate* diaktifkan.

  * Suara benturan (logam, kayu, atau sihir) untuk tiap senjata.

### 6.6. User Interface (UI)

Desain UI (Panel, Tombol, HUD) harus menggunakan tekstur perkamen kusam (kertas tua) dengan bingkai kayu berukir agar selaras dengan estetika *hand-painted alchemy*.

## 7. UI & AI DEBUG MODE

### 7.1. In-Game UI

* **Player HUD:** Bar Kesehatan (HP) berwarna merah, Ikon senjata saat ini, dan status aktif.

* **Chest / MathGate UI:** Panel overlay yang mem-pause game. Menampilkan teks "Threat Level: X Melee, Y Ranged" dan 4 tombol pilihan modifikasi senjata dengan deskripsi detail (*Trade-off*).

### 7.2. AI Debug Mode (Wajib)

Sistem untuk memvisualisasikan "pikiran" AI, di-toggle dengan tombol **F1**.

* **Gizmos Visual:**

  * Lingkaran/Cone di sekitar musuh menandakan area deteksi FOV.

  * Garis merah merentang dari mata musuh ke pemain jika Line of Sight aktif.

  * Garis rute titik NavMesh (Path).

* **World Space Text:** Teks melayang di atas kepala musuh yang selalu menghadap kamera, berisi:

  * `State`: (Contoh: TAKE COVER)

  * `Target`: (Player / Last Known Pos)

  * `Utility Score`: (Contoh: Attack 0.2, Flee 0.9)