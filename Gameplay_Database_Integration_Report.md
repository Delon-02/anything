# Gameplay Database Integration Report

**Tanggal pemeriksaan:** 17 Desember 2026  
**Project:** The Little Matcha Bakery (`C:\UnityGames\anything`)  
**Unity:** 2022.3.62f3  
**Branch yang diminta:** GaGa (Backend)

## Ringkasan

Source C# untuk tujuh Manager Gameplay yang diminta tidak ditemukan di workspace yang tersedia. Pencarian mencakup seluruh file `*.cs` di project dan referensi nama class/manager. Tidak ada integrasi gameplay yang dibuat karena perilaku manager, method perubahan data, dan lifecycle-nya tidak dapat dipastikan tanpa source asli. Membuat adapter atau manager pengganti sekarang berisiko menduplikasi saldo/stok serta merusak mekanik yang sudah berjalan.

Yang tersedia adalah sistem penyimpanan/backend generik lama (`SaveManager`, Realtime Database `CloudSave`, `ServerActionService`) dan sistem Player Data/Firestore yang lebih baru. Keduanya sudah mengelola domain yang bertumpang tindih. Integrasi manager gameplay harus ditunda sampai source asli diberikan dan pemilik data aktif diputuskan.

## Source manager yang dicari

| Sistem yang diminta | Hasil pemeriksaan source | Data yang bisa dipastikan |
|---|---|---|
| `BakeryStockManager` | Tidak ditemukan | Tidak dapat dipastikan |
| `IngredientInventoryManager` | Tidak ditemukan | Tidak dapat dipastikan |
| `PreparationRecipeManager` | Tidak ditemukan | Tidak dapat dipastikan |
| `CookingManager` | Tidak ditemukan | Tidak dapat dipastikan |
| Product Stock Manager | Tidak ditemukan | Tidak dapat dipastikan |
| Selling Manager | Tidak ditemukan | Tidak dapat dipastikan |
| Shop Manager | Tidak ditemukan | Tidak dapat dipastikan |

Pencarian menemukan `Assets/Scripts/PlayerController.cs`, `Assets/Scripts/Sprites/Scripts/PlayerController.cs`, dan source backend/save yang tercantum berikut. Keberadaan GameObject, komponen yang terserialisasi di Scene/Prefab, atau UnityEvent tidak digunakan sebagai bukti bahwa implementasi C# manager tersedia.

## File yang diperiksa

- `Assets/Scripts/PlayerData/PlayerDataModel.cs` — DTO profile, wallet, bahan, produk, resep, upgrade, dan game progress.
- `Assets/Scripts/PlayerData/PlayerDataService.cs` — callable Functions untuk load/create/profile/progress, pemulihan, dan aksi ekonomi.
- `Assets/Scripts/PlayerData/LocalPlayerSaveManager.cs` — save JSON lokal terpisah per UID.
- `Assets/Scripts/Save/SaveData.cs`, `SaveManager.cs`, `SaveMigrator.cs` — save generik lokal lama yang menyimpan `money`, `items`, flags, scene, posisi, dan waktu bermain.
- `Assets/Scripts/Save/CloudSave.cs` — push/pull JSON penuh ke Firebase Realtime Database pada `saves/{uid}` dan pemilihan konflik berdasarkan waktu/revision.
- `Assets/Scripts/Save/BackendModels.cs`, `ActionQueue.cs`, `ServerActionService.cs`, `CloudFunctionsClient.cs` — antrean aksi ekonomi dan pemanggilan server.
- `Assets/Scripts/Save/FirebaseBootstrap.cs`, `AccountDataService.cs`, `Backend/AccountService.cs` — bootstrap/auth dan pengelolaan akun.

## Hubungan sistem yang tersedia

Saat ini terdapat beberapa jalur yang belum terhubung menjadi satu sumber kebenaran:

1. `SaveManager.Current` menyimpan saldo lokal dan `items`; helper `AddMoney`/`AddItem` mengubah data lokal. Save ini memiliki `playerId` serialized default `player1`, bukan UID sebagai identitas file.
2. `CloudSave` mengunggah seluruh `SaveData` ke Realtime Database dan memakai timestamp/revision untuk memilih pemenang. Ini jalur cloud tersendiri dari rancangan Firestore.
3. `ServerActionService` mengirim transaksi sensitif melalui Cloud Functions dan memelihara antrean lokal per UID. Snapshot uang/stok server disimpan sebagai `LastSnapshot` di memori dan dipancarkan lewat event.
4. `PlayerDataService` memodelkan data pemain Firestore, termasuk uang, ingredient/product, resep, upgrade dan progress. Perubahan ekonomi diarahkan ke callable Functions; player progress/profile juga lewat callable.
5. `LocalPlayerSaveManager` menulis checkpoint model Player Data ke JSON. Belum ada penghubung dua arah dengan `SaveManager`, `ServerActionService`, atau gameplay manager.
6. `FirebaseBootstrap` saat ini memanggil sinkronisasi `SaveManager` dan memberi UID kepada `ServerActionService`. Ia belum menginisialisasi pemuatan/simpan `PlayerDataService` atau `LocalPlayerSaveManager`.

## Temuan dan risiko

- **Saldo ganda:** `SaveData.money`, `PlayerData.wallet.balance`, dan `ServerSnapshot.money` merepresentasikan saldo yang sama pada sistem berbeda. `SaveManager.AddMoney` memungkinkan perubahan lokal yang tidak dijamin melalui transaksi server.
- **Stok ganda/berbeda makna:** `SaveData.items` bersifat generik; `ServerSnapshot.stock` dan Player Data memisahkan ingredient dan product stock. Belum ada pemetaan ID/aturan konversi yang dapat diverifikasi.
- **Cloud ganda:** `CloudSave` menggunakan Realtime Database, sedangkan arsitektur Player Data menggunakan Firestore dan callable Functions. Kedua save penuh dapat berkonflik dan aturan konflik timestamp/revision lama tidak cukup untuk menengahi domain ekonomi yang otoritatif.
- **Risiko reset akun:** `SaveManager.ResetForSignOut()` mengganti Current dengan data baru dan menulis file berdasarkan `playerId` lokal. Menghubungkan tanpa audit alur akun berisiko menimpa checkpoint atau memuat data akun yang salah.
- **Aksi offline terbatas:** antrean `ServerActionService` aman mengulang aksi dengan `actionId`, namun saat ini hanya `CompleteOrder` yang memakai antrean offline; pembelian bahan memerlukan server aktif. Tidak ada bukti sistem gameplay memakai API tersebut.
- **Recipe, upgrade, dan game progress:** model Player Data mendukung strukturnya, tetapi tidak ada manager gameplay yang tersedia untuk menentukan kapan state berubah atau aturan validasinya.
- **Pergantian Scene:** `SaveManager` bertahan antar-Scene dan mencatat scene/posisi. `LocalPlayerSaveManager` belum dipanggil oleh lifecycle Scene mana pun. Tidak ada integrasi yang dapat dipastikan untuk tujuh manager.

## Rekomendasi kepemilikan data

Setelah source manager ditinjau, tetapkan satu runtime state gameplay sebagai pemilik nilai yang sedang dimainkan dan satu backend authority. Untuk backend yang sudah dirancang:

- Saldo, pembelian, penjualan, konsumsi bahan, stok produk, hadiah, dan upgrade berbayar harus divalidasi melalui Cloud Functions dengan ID aksi idempoten.
- Local JSON dapat menjadi checkpoint/proyeksi offline per UID, tetapi bukan otoritas ekonomi dan tidak boleh diunggah sebagai pengganti state Firestore.
- Ingredient/product stock dan recipe/upgrade progress perlu dipetakan ke model Player Data dari manager yang sudah ada; jangan menambah salinan cache permanen lain tanpa kebutuhan.
- Tentukan migrasi dan penghentian bertahap jalur `SaveManager`/`CloudSave` sebelum mengaktifkan Firestore gameplay agar tidak ada dua cloud save aktif.
- Snapshot server harus menjadi sumber untuk memperbarui tampilan/runtime state setelah transaksi berhasil. Offline action hanya boleh antre bila operasi server menyediakan validasi final, deduplication/idempotency, dan penanganan hasil penolakan.

## Status integrasi dan pengujian

Integrasi manager gameplay belum dilakukan karena source yang diperlukan belum ada. Tidak ada file gameplay yang diubah, tidak ada manager duplikat yang dibuat, dan tidak ada asumsi tentang event/method manager.

Tidak ada uji integrasi per manager yang dapat dijalankan tanpa source dan kontrak API manager. Pemeriksaan file dan pencarian referensi hanya memvalidasi ketersediaan source; itu bukan bukti perilaku runtime.

## Source yang diperlukan untuk melanjutkan

Berikan source C# asli (termasuk tipe data/helper yang dipakai) untuk tujuh manager di atas, beserta script UI/komponen yang memanggil perubahan ekonomi jika berada di file terpisah. Setelah tersedia, audit berikutnya dapat menentukan satu jalur integrasi per domain, menyambungkan save lokal untuk pemulihan lintas Scene, dan menguji setiap alur tanpa mengganti implementasi manager.
