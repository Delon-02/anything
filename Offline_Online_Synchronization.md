# Offline-Online Synchronization

## Status pemeriksaan

Dokumen dan perubahan sinkronisasi disiapkan untuk mengembangkan sistem yang sudah ada tanpa menambah antrean ekonomi kedua. Namun validasi akhir tertahan oleh kondisi workspace saat implementasi: branch aktif adalah `GuGu` (bukan branch project `GaGa` yang sebelumnya diminta), dan `Assets/Scripts/Save/ServerActionService.cs` serta `Assets/Scripts/PlayerData/LocalPlayerSaveManager.cs` berada dalam status konflik Git `DU`. Beberapa dependensi yang dirujuk (`AccountService`, `PlayerDataModel`, `PlayerDataService`, `CloudFunctionsClient`, dan Functions source) tidak tersedia pada susunan branch aktif. Konflik/branch tidak diubah otomatis.

Karena itu perubahan di bawah **belum dapat dinyatakan terkompilasi atau teruji di runtime branch aktif**. Selesaikan dulu pemilihan branch dan resolusi source backend sebelum mengaktifkan sinkronisasi ini.

## File yang disentuh dan ketersediaan

- `Assets/Scripts/Save/ServerActionService.cs` — diberi status progress, pemeriksaan koneksi, dan orchestrasi checkpoint lokal. File saat ini **berkonflik Git** dan merujuk dependency yang tidak tersedia pada branch aktif.
- `Assets/Scripts/PlayerData/LocalPlayerSaveManager.cs` — envelope menandai progress yang menunggu sinkronisasi dan menyediakan checkpoint/merge cloud. File saat ini **berkonflik Git** dan model/auth dependency tidak ada pada branch aktif.
- Source antrean, client Functions, bootstrap, Player Data Service, dan Functions yang pernah diperiksa pada state workspace sebelumnya sekarang tidak tersedia pada branch aktif. Perubahan untuk file-file tersebut tidak ada di susunan branch aktif; tidak diklaim terpasang di branch ini.

Tidak ada Manager Gameplay yang digandakan. Perubahan saat ini hanya parsial: action queue tidak tersedia pada branch aktif, sehingga tidak ada jalur ekonomi yang dapat diverifikasi. `SyncState`/`ProgressSyncState` pada file berkonflik belum dapat dipakai sebagai sistem siap jalan.

## Aturan data dan keamanan

- Desain yang diwajibkan: `buyIngredient`, `claimDaily`, dan `completeOrder` hanya boleh diterapkan setelah Cloud Functions memvalidasi action. Pada branch aktif tidak ada source antrean/Functions untuk membuktikan alur ini berjalan.
- Setiap retry memakai `actionId` yang sama. Receipt idempoten server mencegah transaksi diterapkan dua kali.
- Batch rejection tanpa receipt per aksi menahan antrean dalam status `Conflict`; isi antrean tidak dibuang. Gunakan `ResumeAfterConflictReview()` hanya setelah penyebabnya diperiksa.
- Antrean dimuat dari file khusus UID. Logout/pergantian akun memilih file UID baru dan tidak memindahkan antrean akun sebelumnya. File owner mismatch atau rusak diblokir dan dipertahankan; backup dicoba sebelum antrean dianggap tidak valid.
- Scene, posisi, dan waktu bermain disinkronkan terpisah memakai revision `dbSavePlayerProgress`. Jika revision cloud berubah, lokal dan cloud dipertahankan sebagai konflik. Progress lokal kosong tidak menimpa progress cloud.
- `GameProgress.flags` belum didukung oleh endpoint progress client/server yang tersedia. Perbedaan flag menghentikan sinkronisasi progress otomatis. Recipe, upgrade, ingredient, product stock, dan saldo tidak diunggah dari JSON lewat jalur progress.
- `KeepCloudProgressAsync()` adalah resolusi eksplisit untuk memilih progress cloud; salinan lokal lama tersimpan sebagai backup saat digabungkan.
- Jika perangkat baru tidak memiliki checkpoint lokal, coordinator mengambil data pemain cloud lalu menulis checkpoint lokal. Ini memerlukan sesi Auth yang telah dipulihkan dan koneksi internet.

## Batas implementasi

Pada pemeriksaan sebelumnya, source manager gameplay tidak tersedia; manager yang baru terlihat sekarang mencakup `BakeryStockManager`, `IngredientInventoryManager`, `PreparationRecipeManager`, `BakeryProduction`, dan `BakerySelling`. Belum ada bukti `Shop Manager` atau source `CookingManager` pada daftar tersebut. Manager-manager yang ada masih mengubah data lokal/`PlayerPrefs` dan belum memakai kontrak `ServerActionService` atau `PlayerDataService`. Tidak ada perubahan gameplay otomatis dibuat karena perlu memetakan alur resep, stok, hasil produksi, kualitas, penjualan, dan uang secara tepat; khususnya stok/uang tidak boleh ditulis langsung ke cloud.

Oleh sebab itu sistem antrean aman untuk API backend yang sudah dikenal, tetapi belum seluruh permainan dapat bermain offline dengan seluruh domain tersinkron. Integrasi gameplay harus dilakukan setelah kontrak dan branch backend stabil. Sementara itu, jangan mengaktifkan sinkronisasi lama `SaveManager`/Realtime Database untuk menyimpan ulang saldo dan stok sebagai blob LWW.

## Pengujian

| Skenario | Hasil |
|---|---|
| Online → offline | Belum diuji; file layanan berkonflik tidak dapat dikompilasi di branch aktif. |
| Offline → online | Belum diuji; source antrean dan client Functions tidak tersedia. |
| Aplikasi ditutup saat offline | Belum diuji; perilaku antrean tidak tersedia untuk diverifikasi. |
| Login kembali | Belum diuji; Auth service/bootstrap tidak tersedia di branch aktif. |
| Pemulihan di perangkat lain | Belum diuji; Player Data model/service/Functions tidak tersedia di branch aktif. |
| Build Unity/C# | Tidak lulus sebagai validasi workspace: `dotnet build Assembly-CSharp.csproj --no-restore` menemukan source dan Firebase reference yang dirujuk project-generated tidak tersedia. Tidak dapat mengisolasi error dari perubahan karena branch/file konflik. |
| Deploy | Tidak dilakukan. |

Untuk melanjutkan pengujian, pastikan branch yang dimaksud aktif, selesaikan konflik dua file tersebut, dan pulihkan/sertakan seluruh Player Data, Auth, serta Functions source yang cocok. Setelah itu jalankan Unity compile, emulator Firestore/Functions, lalu pengujian device offline-online dengan UID pengujian.
