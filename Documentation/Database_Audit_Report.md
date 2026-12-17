# Database Audit Report — The Little Matcha Bakery

**Tanggal audit:** 17 Desember 2026  
**Project root:** `C:\UnityGames\anything`  
**Unity:** 2022.3.62f3  
**Branch aktif:** `GaGa`  
**Firebase project yang diminta:** `MiniProject`  
**Cakupan:** inspeksi statis file project, kode, konfigurasi, scene, dan prefab. Tidak ada kode/aset/konfigurasi yang diubah. Build, emulator, atau koneksi ke Firebase produksi tidak dijalankan.

## Ringkasan kondisi

Project memiliki dua lapis backend yang belum menjadi satu jalur penyimpanan konsisten:

1. Unity client memakai Firebase Authentication, Realtime Database untuk save/leaderboard/profile display name, antrean aksi offline lokal, dan callable Cloud Functions.
2. Ada scaffold backend baru berbasis Cloud Firestore di root project (`functions/`, `firestore.rules`, `firebase.json` dan dokumen arsitektur). Scaffold ini menggunakan prefix callable `db*`, belum dipanggil oleh kode Unity, dan belum diuji/deploy pada audit ini.

Local JSON untuk save progres dan antrean aksi sudah tersedia. Belum ditemukan kode Firestore client pada script gameplay/backend Unity. Source manager gameplay yang mengatur bahan, resep, memasak, produk, penjualan, dan shop tidak ditemukan di source yang tersedia; scene berisi beberapa nama object/event yang berkaitan, tetapi itu tidak membuktikan source maupun perilaku manager tersebut tersedia.

## Identitas project dan konfigurasi

| Pemeriksaan | Hasil |
|---|---|
| Root, branch, Unity | Root ada; `git branch --show-current` menghasilkan `GaGa`; `ProjectVersion.txt` berisi `2022.3.62f3`. |
| Android package name | `com.thelittlematchabakery.game` dari `ProjectSettings/ProjectSettings.asset`. |
| Google Services | `Assets/google-services.json` tersedia. `Assets/StreamingAssets/google-services-desktop.json` juga tersedia. Keduanya menunjuk project ID `miniproject-64696`, project number `744709260105`, dan package yang sama. Nilai kredensial tidak disalin ke laporan. |
| Firebase project | ID konfigurasi mengindikasikan project `miniproject-64696`; nama tampilan “MiniProject” tidak bisa divalidasi dari berkas lokal atau Firebase Console dalam audit ini. Pastikan project ID ini memang target yang dimaksud sebelum tindakan manual/deploy. |
| Firebase compile define | `FIREBASE_ENABLED` terpasang untuk Android dan Standalone. |
| Build scenes | Hanya `Assets/Scenes/SampleScene.unity` yang enabled pada `EditorBuildSettings.asset`. Scene gameplay lain tidak terdaftar di daftar build saat audit. |
| Scene dan prefab | Scene yang relevan diperiksa: `SampleScene`, `Outside`, `House`, `shop`, `Bakery`, `MainMenu`. Prefab gameplay diperiksa: `Assets/Prefabs/Player.prefab`; `Assets/Animations.prefab` juga ditemukan. Scene/prefab contoh TextMesh Pro dikecualikan dari tinjauan mekanik game. |

## File yang berhasil diperiksa

### Source project-authored

Sebanyak 21 file C# ditemukan pada `Assets/Scripts` dan `Assets/Sprites/Scripts`; seluruhnya diinventarisasi dan source backend, save, auth, serta player yang relevan diperiksa:

- `Assets/Scripts/Backend/AccountDebugPanel.cs`
- `Assets/Scripts/Backend/AccountService.cs`
- `Assets/Scripts/FirebaseAuthTest.cs`
- `Assets/Scripts/FirebaseConnectionTest.cs`
- `Assets/Scripts/FirebaseRegisterTest.cs`
- `Assets/Scripts/NewBehaviourScript.cs`
- `Assets/Scripts/PlayerController.cs`
- `Assets/Scripts/Save/AccountDataService.cs`
- `Assets/Scripts/Save/ActionQueue.cs`
- `Assets/Scripts/Save/BackendDebugPanel.cs`
- `Assets/Scripts/Save/BackendModels.cs`
- `Assets/Scripts/Save/CloudFunctionsClient.cs`
- `Assets/Scripts/Save/CloudSave.cs`
- `Assets/Scripts/Save/FirebaseBootstrap.cs`
- `Assets/Scripts/Save/LeaderboardClient.cs`
- `Assets/Scripts/Save/SaveData.cs`
- `Assets/Scripts/Save/SaveManager.cs`
- `Assets/Scripts/Save/SaveMigrator.cs`
- `Assets/Scripts/Save/ServerActionService.cs`
- `Assets/Scripts/Save/ServerClock.cs`
- `Assets/Sprites/Scripts/PlayerController.cs`

Selain itu, file C# vendor Firebase yang ditemukan pada `Assets/Firebase/FirebaseApp` dan `Assets/Firebase/FirebaseFunctions`, serta script contoh TextMesh Pro, dibedakan dari kode game. Daftar manager gameplay yang dicari tidak muncul sebagai deklarasi class pada source C# yang tersedia.

### Scene, prefab, dan konfigurasi/backend

Diperiksa pula:

- `ProjectSettings/ProjectVersion.txt`, `ProjectSettings/ProjectSettings.asset`, `ProjectSettings/EditorBuildSettings.asset`.
- Enam scene gameplay/menu yang tercantum di atas dan prefab player.
- `Assets/google-services.json`, `Assets/StreamingAssets/google-services-desktop.json`.
- `Assets/Firebase/Editor/{App,Auth,Database,Firestore}Dependencies.xml`, Firebase version manifests, `Assets/Firebase/Plugins`, `Assets/Firebase/FirebaseFunctions`, `Assets/Plugins/Android/mainTemplate.gradle`, dan `Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml`.
- Root backend: `firebase.json`, `firestore.rules`, `firestore.indexes.json`, `database.rules.json`, `functions/package.json`, `functions/tsconfig.json`, `functions/src/index.ts`, `functions/src/domain.ts`, `functions/config/game-config.template.json`, dan sumber pengujian di `functions/test/`.
- Dokumen yang tersedia: `Documentation/Database/Database_Architecture.md`, `Database_Implementation_Report.md`, `Database_Test_Report.md`, `Firebase_Setup_Guide.md`, serta `Backend_Validation_Report.md` di root.

## Kondisi sistem aktual

| Sistem | Bukti/kondisi aktual | Status audit |
|---|---|---|
| Firebase SDK | SDK Unity berada di `Assets/Firebase` (bukan UPM manifest). Auth, Realtime Database, Firestore, dan Functions binding/source tampak tersedia. Android resolver menggunakan EDM 1.2.190. `mainTemplate.gradle` mencantumkan Auth Unity 14.2.0, Database Unity 14.2.0, Firestore Unity 14.1.0, dan dependency native Android terkait. | File SDK/dependency ditemukan; kompatibilitas runtime/build belum diuji. Versi binding tidak sepenuhnya seragam, sehingga build Android perlu diverifikasi. |
| Firebase Authentication | `FirebaseBootstrap` memeriksa dependency dan melakukan anonymous sign-in. `AccountService` menyediakan guest linking ke email/password, sign-in, sign-out, reset password, serta display name. Auth UID tersedia melalui `CloudFunctionsClient.CurrentUid`. | Implementasi client tersedia. Tidak diverifikasi terhadap Console/provider/aturan project produksi. |
| Auth test scripts | `FirebaseAuthTest`, `FirebaseConnectionTest`, dan `FirebaseRegisterTest` adalah script uji. `FirebaseRegisterTest` berisi kredensial akun uji yang ditulis langsung di source dan menjalankan pendaftaran pada `Start()`. Komponen test terpasang di `SampleScene`, satu-satunya scene build aktif. | Risiko tinggi: build dari scene aktif dapat menjalankan registrasi akun uji saat mulai. Kredensial test yang tertanam perlu dianggap terekspos dan tidak digunakan untuk akun nyata. |
| Realtime Database | `CloudSave` membaca/menulis JSON di `saves/{uid}`. `AccountService.SetDisplayNameAsync` menulis `players/{uid}/profile/displayName`. `LeaderboardClient` membaca `leaderboard/alltime`. `ServerClock` membaca server time offset. | Jalur cloud yang dipakai client saat ini adalah RTDB, bukan Firestore. `database.rules.json` lokal yang tersedia adalah deny-all, bukan bukti rules produksi RTDB. |
| Cloud Firestore client | Firebase Firestore SDK/dependency dan root `firestore.rules` tersedia. Tidak ada penggunaan `FirebaseFirestore`/Firestore pada source C# game yang diperiksa. | Belum terintegrasi dengan Unity client. Rules tidak menjadikan Firestore otomatis digunakan. |
| Firestore backend scaffold | `functions/src/index.ts` mendefinisikan callable dengan prefix `db*`, Firestore Admin SDK dan transaksi; `firestore.rules` mengizinkan owner membaca dokumen sendiri dan menolak client writes. `firebase.json` menunjuk functions, Firestore, RTDB, serta emulator. | Ada source/rancangan backend, tetapi data aktual/proyek target dan hasil deploy tidak diperiksa. Admin SDK bypasses Rules sehingga validasi fungsi tetap menjadi batas keamanan utama. |
| Cloud Functions Unity | Client saat ini memanggil `submitActions` dan `deleteAccount`. Backend scaffold baru memakai `dbSubmitActions` dan `dbDeletePlayerAccount` untuk menghindari benturan nama. | Nama endpoint berbeda; scaffold baru belum terhubung dengan client aktif. |
| Local JSON player save | `SaveData` versi 2 menyimpan `playerId`, nama, cap waktu/revision, scene/posisi, uang, waktu bermain, flags, dan generic item list. `SaveManager` menyimpan JSON di `Application.persistentDataPath`, menulis file sementara/cadangan `.bak`, autosave tiap 30 detik, cloud push periodik 120 detik. | Tersedia, tetapi bukan schema khusus sistem bakery dan bukan UID-scoped. Field umum tidak menjamin seluruh gameplay state tersimpan. |
| Local offline action queue | `ActionQueue` menyimpan antrean per UID (`pending_<uid>.json`), action ID, payload, retry/backoff. `ServerActionService` mengirim batch aksi dan memperbarui state server dari callable lama. | Foundation offline tersedia, tetapi antrean ini belum terbukti dipakai manager gameplay yang source-nya tidak ada. Ada dua representasi state (save lokal dan snapshot ekonomi server). |
| Scene/player persistence | `SaveManager` merekam active scene dan posisi jika `PlayerTransform` disetel serta menyediakan `TryGetRestorePosition`. `PlayerController` yang tersedia hanya mengatur gerak/animasi dan tidak memanggil API tersebut. Tidak ditemukan pemanggilan transisi scene dari script player yang diperiksa. | API save posisi ada, tetapi hookup capture/restore player serta alur scene transition tidak terbukti. |
| Bakery stock/ingredients/recipes/cooking | Class `BakeryStockManager`, `IngredientInventoryManager`, `PreparationRecipeManager`, `CookingManager` tidak ditemukan pada source C# tersedia. `House.unity` memuat object `CookingManager` dan UnityEvent dengan target assembly type bernama `PreparationRecipeManager`/`CookingManager`. | Source/perilaku tidak dapat diaudit; object/event serialized bukan bukti implementasi. Tidak membuat ulang manager. |
| Product stock/selling | Tidak ditemukan source class Product Stock Manager atau Selling Manager pada source yang tersedia. | Tidak dapat dipastikan struktur atau mutasi stok/uang. |
| Shop/upgrade | `shop.unity` memuat object bernama `ShopSystem` dan `ShopPurchaseManager`, tetapi deklarasi source class manager tersebut tidak ditemukan. | Hanya keberadaan serialized scene object yang teramati; fungsi dan persistence belum terbukti. |
| Player inventory | `SaveData.items` generic dan antrean aksi ada. Source inventory gameplay tidak ditemukan. | Belum ada bukti model inventory gameplay terhubung ke save atau cloud. |
| Root backend files | Firestore rules, functions source/tests, config template, implementation docs ditemukan. `config/game-config.template.json` berisi placeholder yang harus diganti nilai katalog tervalidasi. | Backend scaffold belum sama dengan sistem produksi yang aktif, dan belum tersambung ke gameplay. |

## Kondisi data yang sudah ada

- **Identitas:** Auth memakai Firebase UID; tetapi local `SaveManager` default memakai `playerId = "player1"` untuk nama file, terpisah dari UID. `CloudSave` memilih path berdasarkan UID auth. Ini membuat save lokal lintas akun berisiko tercampur atau salah akun kecuali caller memperbarui identitas di luar source yang diperiksa.
- **Username:** username tampilan saat ini ditulis di RTDB sebagai `displayName`. Firestore profile baru ada pada rancangan backend (`profile.username`), sehingga ada dua model dan dua backend.
- **Uang:** `SaveData.money` dapat diubah local melalui `SaveManager.AddMoney`. Backend lama memiliki wallet state (`money`, `totalEarned`, `xp`) melalui `ServerActionService`; Firestore scaffold juga mempunyai `wallet.balance`, `totalEarned`, dan `xp`. Belum ada source manager gameplay yang menjadi pemilik tunggal atau menghubungkan perubahan.
- **Ingredient / Product Stock:** backend lama memiliki aksi pembelian bahan dan penyelesaian order; Firestore scaffold menambahkan inventory ingredient/product serta aksi produksi dan upgrade. `SaveData.items` juga bisa menyimpan hitungan generik. Potensi data ganda dan aturan unit/ID tidak terselesaikan.
- **Recipe progress, upgrade, game progress:** `SaveData.flags`, scene, posisi, dan playtime dapat menyimpan progres umum; Firestore scaffold memiliki unlocked recipes, shop upgrades, flags dan scene/position/playtime. Belum ditemukan integrasi client atau gameplay sumber ke field ini.
- **Data uji:** `BackendDebugPanel` menyediakan operasi debug ekonomi (perubahan uang/bahan serta aksi server). Panel/komponen uji tidak boleh dianggap sebagai flow ekonomi production.

## Temuan dan potensi masalah

1. **Dua backend cloud berjalan berdampingan.** Client C# yang ditemukan menggunakan RTDB, sedangkan rancangan server baru menggunakan Firestore. Migrasi/ownership belum ditetapkan; dual-write bisa membuat rollback dan recovery ambigu.
2. **Identitas save lokal tidak selaras dengan Auth.** File utama berdasarkan serialized `playerId` default, cloud berdasarkan Firebase UID, dan antrean berdasarkan UID. Guest switching/sign-out memerlukan pemeriksaan skenario antar akun/perangkat dan kemungkinan file `player1` berbagi antar identitas.
3. **Ekonomi punya sumber kebenaran berulang.** Local JSON, RTDB save blob, state server callable, serta model Firestore mengandung uang dan/atau stok. Konflik dapat mengembalikan saldo/stok lama, menggandakan reward, atau menimpa data saat login/sync.
4. **Aturan resolusi konflik save blob lemah untuk ekonomi.** `CloudSave.CloudWins` menggunakan waktu perangkat/server dan revision untuk memilih seluruh blob. Waktu perangkat/revision tidak cocok sebagai otoritas ekonomi dan penyatuan seluruh blob dapat menimpa field yang berubah independen.
5. **Username berada di RTDB sementara schema baru di Firestore.** Username/displayName dapat divergen dan update profile pada client bukan melalui model backend baru.
6. **Firestore belum terhubung dari client.** SDK dan rules tersedia, tetapi tidak ada panggilan Firestore di source C# game. Penggunaan callable backend baru juga tidak aktif karena perbedaan nama endpoint.
7. **Scene build aktif berisi test Auth.** `SampleScene` satu-satunya scene build enabled dan memuat komponen Firebase auth/connection/register test. Pendaftaran akun test otomatis pada `Start()` berisiko mengganggu build distribusi dan menyentuh project Auth yang dikonfigurasi.
8. **Manager gameplay tidak tersedia untuk audit field/trigger save.** UnityEvents di `House` menyebut target type tetapi tidak membuktikan source valid atau menyimpan perubahan. Stok, resep, cooking, jual, dan upgrade belum dapat ditelusuri hingga persistent state.
9. **Position persistence belum hooked.** API SaveManager tersedia, tetapi player controller yang ditemukan tidak set transform atau meminta restore. Scene transition belum terverifikasi dari code.
10. **Backend security perlu validasi sebelum deploy.** Firestore Rules menutup client writes; callable Admin SDK masih perlu validasi server ketat, App Check/abuse controls, rate limits, serta verifikasi project/konfigurasi existing. Placeholder catalog tidak boleh dipakai langsung. Isi rules RTDB produksi tidak diketahui.
11. **Akun test credential tertanam dalam source.** File register test menyimpan kredensial literal. Nilainya tidak diulang di laporan; anggap akun tersebut sebagai kredensial yang sudah terekspos dan pisahkan test flow dari build aktif.
12. **Belum ada verifikasi kompilasi/runtime untuk audit ini.** Tidak menjalankan build Unity/Android, koneksi Firebase, atau test emulator karena cakupan yang diminta adalah audit statis dan tidak boleh mengubah konfigurasi. Adanya file/SDK bukan bukti integrasi runtime berhasil.

## Rekomendasi arsitektur database

### Firestore sebagai sumber kebenaran cloud

Gunakan UID Firebase sebagai kunci: `players/{uid}`. Pisahkan kelompok data supaya perubahan progress yang tidak sensitif tidak menimpa transaksi ekonomi:

```text
players/{uid}
  profile: { username, createdAt, updatedAt }
  wallet: { balance, totalEarned, xp }
  inventory: { ingredients: {id: count}, products: {id: count} }
  recipes: { unlocked: {recipeId: true}, progress: {...} }
  upgrades: { upgradeId: level }
  progress: { flags, lastScene, position, playTimeSeconds }
  sync: { schemaVersion, revision, updatedAt }
  receipts/{actionId}: { type, result, createdAt }
  snapshots/{snapshotId}: { schemaVersion, createdAt, data/checksum }

gameConfig/{version}: { approved prices, recipes, upgrade rules }
```

Arah yang direkomendasikan: client hanya membaca data pemain miliknya; seluruh perubahan uang, bahan, produk, penjualan, reward, dan upgrade dilakukan callable Function dengan Auth UID dari token, validasi server catalog, transaksi Firestore, dan idempotency receipt. Rules menolak write client pada field ekonomi. Profil/progress hanya dibuka sesuai kebutuhan, bukan menerima blob client bebas. Simpan snapshot backup terukur dan kebijakan retensi/pemulihan.

### Local JSON

Pertahankan Local JSON untuk kelanjutan offline, bukan sebagai otoritas ekonomi cloud. Buat schema versi dengan `uid`/guest identity, `schemaVersion`, local revision, last cloud revision, state/progress resumable, pending action IDs, dan checksum opsional. File dipisah per UID; guest save harus dapat dipertahankan lalu ditautkan ketika guest di-upgrade. Tulis atomik, pertahankan backup, validasi parse/range, dan jalankan migrasi versi sebelum dipakai. Jangan simpan password, token, atau private key. Jangan menerima nilai uang/stok lokal sebagai bukti final setelah online.

### Sinkronisasi offline-online

- Saat online, muat server snapshot untuk akun UID aktif lalu cocokkan state non-ekonomi yang punya versi/schema.
- Saat offline, simpan **intent aksi** dengan action ID stabil (contoh beli, produksi, jual, upgrade), bukan menulis saldo cloud secara langsung; UI boleh menampilkan estimasi pending dengan status jelas.
- Saat online kembali, replay antrean berurutan dengan ID idempoten. Server memeriksa receipt agar retry tidak menggandakan mutasi, melakukan transaksi, lalu mengembalikan snapshot authoritative.
- Terapkan hasil server dan hapus intent hanya setelah acknowledgement. Untuk rejection, simpan alasan/status yang dapat dipulihkan.
- Progress non-ekonomi dapat digabung dengan aturan field/domain dan revision; jangan gunakan last-write-wins untuk uang/stok. Hindari menulis sumber sama ke RTDB dan Firestore bersamaan. Tentukan satu backend otoritatif dan rencana migrasi sebelum mengaktifkan Firestore.
- Cross-device recovery dilakukan dari Firestore setelah login, melalui snapshot/versioned migration; guest local save hanya ditautkan setelah konfirmasi flow migrasi dan tanpa mengganti data akun existing diam-diam.

### Data permanen, sementara, dan turunan

- **Permanen:** UID-linked profile, saldo dan ledger/receipt aksi ekonomi, ingredient/product counts, unlocked recipe/progression, upgrade levels, milestone/game flags, serta timestamp/schema/revision. Backup snapshot memiliki retensi eksplisit.
- **Sementara lokal:** pending intents, status retry/backoff, session/UI state, draft input, cache catalog, dan status koneksi. Hapus hanya setelah acknowledgement atau aturan retensi.
- **Dihitung ulang:** harga dasar/katalog dari config versioned server, teks/UI-derived values, nilai total stok dari item counts, dan hasil tampilan yang deterministik. Jangan menyimpan salinan turunan kecuali dibutuhkan untuk audit/query dan dapat direkonsiliasi.
- **Scene/position/playtime:** simpan hanya bila memang diperlukan untuk resume; posisi perlu validasi scene/spawn dan dapat dianggap resumable progress, bukan ekonomi.

## Prioritas tindak lanjut

1. Terima source asli manager gameplay yang berada di luar workspace; petakan pemilik state dan trigger perubahan sebelum menambah integrasi.
2. Konfirmasi project Firebase ID, provider Authentication, rules/data RTDB aktif, callable Functions yang sudah deploy, dan apakah RTDB masih menjadi produksi. Jangan deploy sebelum inventory ini jelas.
3. Putuskan migrasi bertahap ke Firestore sebagai sumber kebenaran dan tentukan mapping/backup/rollback dari RTDB save blob dan account profile.
4. Tinjau test components/credential dan scene build sebelum distribusi; jangan menjalankan flow test terhadap akun produksi.
5. Kunci model player dan schema version; tetapkan domain/source-of-truth setiap field serta migrasi lintas perangkat.
6. Verifikasi Rules, transaction invariants, idempotency, ownership antar UID, replay offline, recovery/backup, dan akun guest di emulator terisolasi sebelum integrasi gameplay.
7. Integrasikan satu domain pada satu waktu melalui manager existing setelah source tersedia; hindari manager duplikat dan dual-write ekonomi.
8. Jalankan build Unity dan Android serta uji Auth dan recovery pada project test yang benar sebelum tindakan manual produksi.

## Batas audit

Audit ini membaca source yang ada di workspace dan konfigurasi statis. Source gameplay di lokasi luar yang belum diberikan, Firebase Console, data produksi, rules RTDB aktif, build runtime Android, dan eksekusi emulator tidak dapat diverifikasi. Tidak ada kode, scene, prefab, package, maupun konfigurasi Firebase yang diubah oleh audit ini.
