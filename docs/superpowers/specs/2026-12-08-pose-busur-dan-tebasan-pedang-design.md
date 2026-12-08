# Pose Busur dan Tebasan Pedang Prosedural

- **Tanggal:** 2026-12-08
- **Konteks:** FP (EAS), langkah 5 audit senjata. Langkah 1–4 sudah selesai.
- **Status:** pendekatan dipilih Sultan (2026-12-08: "ga ada waktu untuk nyari assets, bisa perbaiki manual ga" = pose prosedural, tanpa aset baru). Detail di bawah adalah keputusan builder.

## 1. Tujuan dan alasan

Dari kamera player (`Temp/Captures/s5_audit.png`):
- **Busur** dipegang tangan kanan, menggantung ke bawah seperti tongkat. Saat membidik dan menembak hanya terlihat batang tipis di samping bahu. Tidak ada gerakan menarik tali, karena animasinya tusukan tongkat milik wizard (`Attack02Start`).
- **Pedang:** tebasan `Attack01` adalah tebasan vertikal tepat di depan dada. Player selalu menghadap arah kamera, jadi dari kamera tebasan dan jejaknya hampir tidak pernah terlihat.

Project tidak punya animasi memanah atau tebasan menyamping, dan tidak ada waktu mencari aset. Jadi lengan digerakkan dengan kode (IK dua tulang) di atas animasi yang ada.

**Berhasil kalau:** dari belakang bahu, busur jelas terbaca sebagai busur (tegak, ada tali), player terlihat menarik tali lalu melepas anak panah, dan tebasan pedang menyapu dari kanan ke kiri di depan badan sehingga jejaknya terlihat.

**Gagal walaupun "jalan" kalau:**
- lengan terpelintir, menembus badan, atau tangan lepas dari senjata;
- anak panah tidak lagi keluar dari busur, atau tidak lagi mengenai titik crosshair;
- hit-stop (langkah 4) tidak lagi membekukan ayunan;
- dodge atau mati di tengah serangan meninggalkan lengan terangkat atau pose beku;
- waktu hantaman berubah (damage tetap di akhir ancang-ancang).

**Bukan bagian dari pekerjaan ini:** tinju, tombak, palu, tongkat (tetap memakai animasinya), pedang kedua Dual Wield, animasi musuh.

## 2. Desain

### 2.1 `ArmPose` (komponen di model player, setelah `AimLook` dan `TurnInPlace`)
- IK dua tulang analitik (`TwoBoneIK.Solve`): lengan atas, lengan bawah, tangan; siku mengarah ke titik petunjuk; target di luar jangkauan membuat lengan lurus ke arah target. Dengan bobot 0..1 dicampur dengan pose animasi.
- Waktu pose maju dengan `Time.deltaTime × Animator.speed`, jadi ikut beku saat hit-stop dan pause.
- Saat player mati, semua bobot turun ke 0 dalam 0,2 s (animasi mati tampil utuh). [Asumsi]
- Semua ukuran dihitung dari panjang lengan model (lengan atas + bawah), jadi tetap benar kalau model diganti.

### 2.2 Busur
- Busur dipegang **tangan kiri** (field baru `WeaponDefinition.heldInLeftHand`, true hanya untuk busur), selalu **tegak**: sumbu panjang busur mengarah ke atas, sisi depan menghadap arah bidik. [Asumsi]
- **Angkat** (0..1): naik dalam 0,12 s saat membidik (klik kanan), saat menarik tali, dan selama 0,6 s setelah menembak; turun dalam 0,25 s. [Asumsi]
- **Tarik** (0..1):
  - Membidik tanpa menembak: tali ditarik penuh dalam 0,25 s dan ditahan.
  - Klik: tali ditarik sampai penuh tepat di titik lepas (ancang-ancang 0,10 s; kalau sudah tertarik, tetap penuh).
  - Lepas (`AttackExecuted`): tali langsung lurus, anak panah hilang, 0,12 s kemudian tarik lagi kalau masih membidik.
  - Dodge atau mati membatalkan tarikan.
- Pose terangkat (nilai akhir setelah dicek di Play mode):
  - **Kuda-kuda pemanah:** tulang punggung berputar 60° × angkat (bahu kiri ke depan), supaya bahu lebar dan tudung tidak menutupi busur dari kamera di belakang.
  - Tangan kiri hampir lurus ke arah bidik (3D, ikut pitch kamera): 0,97 × panjang lengan dari bahu kiri, ditambah 0,12 m ke atas.
  - Busur dimiringkan 45° (ujung atas ke kanan, seperti cant pemanah), supaya ujung atasnya keluar di kanan tudung, tempat kamera bahu kanan melihatnya.
  - Titik tarik (tali penuh) = bahu kanan + 0,15 m ke atas + 25% jarak ke bahu kiri. Tangan kanan bergerak di garis anak panah dari tali di busur ke titik itu.
  - Saat tali lurus, titik tali diam di 35% antara busur dan titik tarik. [Asumsi]
- **Tali busur:** `LineRenderer` 3 titik (ujung atas busur, titik tarik, ujung bawah). Titik tarik = tangan kanan saat tali ditarik, atau tengah kedua ujung saat lurus.
- **Anak panah di tali:** model anak panah (mesh yang sama dengan proyektil) dari tali sampai 0,15 m melewati pegangan busur, terlihat hanya saat tali ditarik.
- Proyektil keluar dari ujung anak panah di busur (bukan lagi dari tangan kanan), tetap menuju titik crosshair.
- Saat diturunkan: busur tegak di sisi kiri badan, condong 15° ke depan.

### 2.3 Tebasan pedang menyamping
- Hanya Pedang (`MeleeArc` yang bukan tangan kosong). Dipicu `AttackStarted`, memakai ancang-ancang senjata (0,12 s).
- Tangan kanan bergerak di busur mendatar di depan dada (jari-jari 0,8 × panjang lengan, setinggi dada):
  - 0 → 40% ancang-ancang: tarik ke kanan-belakang, sudut +100° dari arah bidik;
  - 40% → 100%: menyapu ke depan, sudut 0° tepat di titik hantam;
  - setelah hantaman: terus ke kiri sampai −80° dengan kecepatan sudut yang sama;
  - lalu kembali ke pose animasi dalam 0,2 s. [Asumsi]
- Bilah pedang diarahkan keluar dari dada (sejajar jari-jari busur), sehingga ujungnya menyapu lebar dan jejak ayunan terlihat dari belakang.
- Badan ikut memutar: tulang punggung berputar 30% dari sudut tangan. [Asumsi]
- `AttackCancelled` (dodge, mati) menghentikan tebasan dan lengan kembali dalam 0,2 s.

## 3. Pengujian
- **EditMode:** IK dua tulang (ujung tepat di target yang terjangkau, panjang tulang tetap, lurus ke target yang terlalu jauh, siku di sisi petunjuk, bobot 0 tidak mengubah apa-apa); sudut dan bobot tebasan terhadap waktu; state angkat/tarik busur (bidik, klik, lepas, batal, turun setelah 0,6 s); titik tali; data `heldInLeftHand`; prefab player punya `ArmPose`.
- **Play mode:** gambar busur diam, membidik, menembak; anak panah tetap mengenai titik crosshair; tebasan pedang di beberapa frame; hit-stop membekukan tebasan.

## 4. Hasil dan batasan (2026-12-08)
- Dicek di Play mode:
  - tebasan pedang menyapu dari kanan ke kiri dan jejaknya terlihat dari belakang;
  - hit-stop membekukan tebasan dan lengan (0,00°);
  - dodge di tengah tebasan langsung masuk ke fase kembali, dan dodge saat menarik tali membatalkan tarikan;
  - arah anak panah ke titik crosshair 0,0°;
  - saat pause, dada dan tangan busur diam (0,00° selama 20 frame).
- Urutan `LateUpdate`: `AimLook` (0) → `TurnInPlace` (50) → `ArmPose` (60). Animator tetap menulis ulang tulang walaupun `timeScale` 0, jadi `ArmPose` menulis pose setiap frame, juga saat pause. `AimLook.SpineChanged()` memberi tahu `AimLook` bahwa punggung sudah diputar lagi, supaya `AimLook` tidak menganggapnya pose animasi baru.
- **Batasan:** dari kamera tepat di belakang bahu, pegangan dan ujung bawah busur tetap tertutup badan. Yang terlihat hanya ujung atas busur dan talinya di kanan tudung. Sudut lebih besar membuat lengan terpelintir. Solusi penuhnya adalah animasi memanah sungguhan (aset baru), di luar pekerjaan ini.

## 5. Perbaikan setelah dicoba Sultan (2026-12-08)
- **Busur saat tidak menyerang:**
  - Masalah: sebelumnya busur tetap di tangan kiri dengan rotasi dunia yang tetap (tegak, condong 15°). Saat lari ke samping, tangan berayun tapi busur tidak, jadi terlihat melayang.
  - Sekarang: saat diam atau jalan, busur ada di pegangan lama di tangan kanan (`holdOffset`/`holdRotation`) dan ikut gerak tangan. Saat membidik atau menembak, `ArmPose` memindahkan busur ke tangan kiri seiring angkat (0..1). Saat diturunkan, busur kembali ke tangan kanan. Pose turun di §2.2 (tegak di sisi kiri, condong 15°) tidak dipakai lagi.
- **Tusukan tombak:**
  - Masalah: klip tusukan (`Attack02Start`, klip tongkat) mengarahkan bilah serong ke lantai. Ujung tombak saat kena ada 0,2 m di atas lantai, jadi VFX ikut muncul di situ dan terlihat mengarah ke bawah.
  - Sekarang: `ArmPose` meluruskan tombak ke arah bidik (mendatar) dengan memutarnya di pegangan (`SpearThrust`). Bobotnya naik selama 50% pertama ancang-ancang, penuh sampai 0,15 s setelah hantaman, lalu kembali ke klip dalam 0,2 s. Dodge langsung masuk ke fase kembali. VFX sekarang keluar dari ujung setinggi ±1,0 m.
- **Teks HUD rusak** (huruf hilang, angka HP acak) bukan dari kode. Penyebabnya file font TMP (`*SDF.asset`) di-`git restore` saat Editor terbuka, sehingga cache glyph TMP di memori basi. Huruf baru gagal ditambahkan ke atlas dan huruf lama diambil dari posisi yang salah. Perbaikannya: kosongkan data font (`ClearFontAssetData`) di Editor. Pencegahannya: jangan me-restore file font saat Unity terbuka, cukup jangan di-`git add`.
