# Tumpukan Buff Melemah dan Slot Senjata Kedua

- **Tanggal:** 2026-12-09
- **Konteks:** FP (EAS), setelah langkah 1–6 perbaikan senjata.
- **Status:** keputusan dari Sultan (2026-12-09): pendekatan A untuk tumpukan; buff ikut tersimpan; slot penuh = cadangan dibuang; tombol Q / RB. Yang bertanda [Asumsi] adalah keputusan builder.

## 1. Tujuan dan alasan

**Tumpukan buff.** Buff angka boleh diambil berulang (design doc §5.1), dan pengalinya dikalikan terus. Dengan 5 MathGate sebelum naga, satu buff bisa ditumpuk 5 kali:
- Berserker Smash ×5: damage Palu 30 → 1.546 (naga 700 HP);
- Sniper String ×5: 12 → 1.172 per panah;
- Earthquake ×3: radius 3,5 → 28 m;
- Agility Draw ×5: lari 18,6 m/s.

Player boleh kuat, karena GDD Level 5 memang menguji AI melawan "status buff pemain yang ekstrem", tapi tidak absurd. Angka tiap buff di GDD tidak diubah. Yang diubah hanya aturan penumpukannya, yang tidak diatur GDD.

**Slot senjata kedua.** Sekarang memilih senjata baru membuang senjata lama beserta buffnya. Sultan ingin senjata lama tersimpan dan bisa ditukar saat main, supaya pilihan senjata di MathGate tidak lagi berarti kehilangan semua investasi buff.

**Gagal walaupun "jalan" kalau:**
- pengambilan pertama sebuah buff tidak lagi persis angka GDD;
- tumpukan ulang bisa lebih kuat dari pengambilan sebelumnya;
- penukaran senjata bisa dipakai untuk melewati jeda serangan, atau menyisakan serangan senjata lama;
- HP bisa naik atau hilang hanya karena menukar senjata.

## 2. Pendekatan (tumpukan)

| | Cara | Berserker ×5 | Catatan |
|---|---|---|---|
| **A (dipilih)** | Tiap ulangan setengah kekuatan ulangan sebelumnya | damage ±138 | Ada batas atas; tanpa batas jumlah ambil |
| B | Maksimal 2 kali, yang kedua 50% | damage ±105 | Pilihan buff bisa habis di MathGate terakhir |
| C | Ulangan selalu 50% | damage ±324 | Tetap tanpa batas atas |

## 3. Desain

### 3.1 Tumpukan melemah (`StatCalculator`)
- Ambil ke-k sebuah buff yang sama (k = 1, 2, 3, ...) bekerja dengan kekuatan `s = 0,5^(k−1)`: 100%, 50%, 25%, 12,5%, ...
- Modifier `Add` dikali `s` (Defense −50 → −25 → −12,5; Lifesteal 5% → 2,5%; jeda cast +1,0 s → +0,5 s).
- Modifier `Multiply` dipangkatkan `s` (×2,2 → ×1,48 → ×1,22 ...). Total tidak pernah melebihi `m²`, untuk Add tidak melebihi 2× nilai pertama.
- Modifier `Set` tidak berubah: hanya ada di buff efek khusus, yang tidak pernah ditawarkan dua kali.
- Penalti ikut melemah, jadi ulangan tetap pertukaran yang adil.
- **Kartu MathGate:** baris jenis buff ulangan menjadi `BUFF · PEDANG · TUMPUKAN 2 (50%)` / `BUFF · SWORD · STACK 2 (50%)`. Teks keuntungan dan trade-off tetap angka GDD. Pratinjau stat lama → baru sudah memakai angka yang melemah. [Asumsi: letak baris]

### 3.2 Slot senjata kedua (`PlayerBuild`)
- Player punya **slot pegang** dan **slot cadangan**. Tiap slot menyimpan senjata dan buff-nya sendiri.
- **Memilih senjata baru** (MathGate):
  - kalau tangan kosong: senjata baru dipegang, cadangan tetap kosong (Tinju tidak pernah disimpan);
  - kalau memegang senjata: senjata yang dipegang (dengan buffnya) pindah ke cadangan, senjata baru dipegang tanpa buff;
  - kalau cadangan sudah terisi: cadangan lama dibuang beserta buffnya.
- **MathGate:** 2 senjata yang ditawarkan tidak pernah sama dengan senjata yang dipegang atau yang di cadangan. Buff yang ditawarkan selalu untuk senjata yang dipegang.
- **Kartu senjata:**
  - keuntungan: "Ganti senjata · Pedang disimpan" ("Ambil senjata ini" kalau tangan kosong);
  - trade-off: "Cadangan Panah dibuang" hanya kalau cadangan terisi.
- **Menukar:** `Player/SwapWeapon` (Q / RB gamepad).
  - Penukaran langsung.
  - Serangan yang sedang ancang-ancang batal (`PendingAttack`, sudah menangani senjata berbeda).
  - Jeda serangan tetap berjalan, jadi menukar tidak me-reset cooldown.
  - Ada jeda tukar 0,3 s supaya model senjata tidak berkedip kalau tombol ditekan berulang. [Asumsi]
  - Tidak bisa saat mati atau saat game di-pause.
- **HP saat menukar:** persentase HP dijaga, misalnya 50/100 → 35/70 (Bloodthirsty) → 50/100, jadi menukar tidak menambah atau menghilangkan nyawa. Memilih buff Bloodthirsty tetap memotong HP seperti GDD. [Asumsi]
- **AI musuh** membaca stat senjata yang sedang dipegang, jadi langsung bereaksi terhadap penukaran.
- **HUD:** di bawah daftar buff ada baris redup `Q · Cadangan: Panah (+2 buff)` (EN `Q · Reserve: Bow (+2 buffs)`), hanya kalau cadangan terisi. [Asumsi: teks dan letak]
- **Memilih senjata baru** di MathGate tetap memakai aturan HP lama (Max HP berubah, HP tidak dipulihkan). Hanya penukaran yang menjaga persentase. [Asumsi]
- Layar akhir dan menu pause tetap menampilkan senjata yang dipegang. [Asumsi]

## 4. Pengujian
- **EditMode:**
  - kekuatan ulangan (Add dan Multiply) dan angka pengambilan pertama tetap GDD;
  - slot:
    - simpan;
    - buang cadangan;
    - tukar;
    - buff ikut;
    - tangan kosong tidak disimpan;
    - Changed terpicu;
  - MathGate tidak menawarkan senjata cadangan;
  - teks kartu (ID/EN);
  - baris HUD.
- **Play mode:**
  - tukar dengan input saat bertarung;
  - serangan di tengah ancang-ancang batal;
  - HP persentase tetap;
  - model senjata berganti;
  - tampilan HUD dan kartu.
