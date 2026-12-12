# Ciri khas senjata dan penyeimbangan Panah

Tanggal: 2026-12-12. Keputusan Sultan: serangan panah dasar 18, tarikan penuh 36, jeda 0,6 s; lalu setiap senjata lain diberi ciri khas. Angka selain itu [Asumsi].

**Tujuan:** tiap senjata dimainkan dengan cara yang berbeda, tanpa mengubah DPS dasarnya banyak.

## 1. Panah (`BowShot`)

- `WeaponDefinition`: damage 18, jeda 0,6 s. Skala damage lerp(1; 2; tarikan), kecepatan lerp(0,5; 1; tarikan).
- Klik cepat 18 / 0,6 s = 30 DPS; penuh 36 / (0,6 + 0,6 s) = 30 DPS.

## 2. Palu (`HammerCharge`)

- `HoldCharge` dipakai bersama oleh busur dan palu. Penuh 0,8 s, lalu ancang-ancang 0,35 s setelah dilepas.
- Penuh: damage ×1,6, radius ×1,3, knockback ×1,5, hit-stop dan guncangan ×1,5. `AttackPlan.AreaScale` → `ComputedStats.Scaled`.
- Animasi: klip hantaman berhenti di 0,25 (palu di titik tertinggi) selama ditahan, lalu lanjut sampai kena. Kalau batal, lengan kembali ke posisi istirahat.
- Batal: dodge, block, tukar senjata, mati, pause.

## 3. Tombak (`SpearLunge`)

- Klik baru selama dodge atau ≤0,2 s sesudahnya. Klik saat dodge menunggu dodge selesai; kalau jeda serangan belum habis dalam 0,2 s, terjangan hangus.
- `PlayerController.Lunge`: 2,5 m dalam 0,16 s, tanpa kebal. Damage ×1,5, knockback 3.

## 4. Tongkat (`StaffBlastPreview`)

- Selama `IsAiming`: ray dari dada ke `AimPoint`, lalu ke bawah mencari lantai. Cincin sebesar `Stats.AoERadius` (ikut buff).

## 5. Tinju (`FistCombo`, `Stagger`)

- Hit 1–2: jeda ×0,75. Hit 3: jeda ×1,5, ancang-ancang 0,2 s, knockback 2, limbung 0,5 s, lalu kebal limbung 2 s.
- `IStaggerReceiver` di `EnemyBrain`: membatalkan serangan, keluar dari state (token lepas), berhenti, tidak mengambil keputusan. Label F1 "STAGGER". `StaggerWobble` menggoyangkan model. Naga kebal.

## 6. Petunjuk

- Satu baris per senjata di kartu Inventory (`weapon.<id>.technique`, ID dan EN).

## Tidak dikerjakan

Arena latihan dan parry.
