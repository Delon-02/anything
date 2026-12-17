# Firestore Security Report

**Project:** The Little Matcha Bakery  
**Workspace branch saat pemeriksaan:** `GuGu`  
**Deployment:** Tidak dilakukan

## Keputusan keamanan

`firestore.rules` menerapkan akses fail-closed:

- Firebase Authentication wajib untuk membaca dokumen pemain.
- UID pada path `players/{uid}` harus sama persis dengan `request.auth.uid`.
- Pemain dapat membaca dokumen pemain sendiri dan subdokumen di bawah UID sendiri.
- Listing dokumen root `players` ditolak agar client tidak dapat melakukan enumerasi akun.
- Semua operasi client `create`, `update`, dan `delete` pada dokumen pemain ditolak.
- `gameConfig` dan semua collection lain tidak dapat dibaca/ditulis langsung oleh client.
- Cloud Functions dengan Admin SDK melewati Firestore Security Rules; karena itu setiap callable tetap wajib memeriksa Firebase Auth UID dan hanya membangun reference dari UID token yang tervalidasi.

## Data yang hanya boleh ditulis backend

Seluruh data di `players/{uid}` beserta subcollection-nya ditulis melalui callable Cloud Functions. Ini mencakup username/profile revision, uang, ingredient storage, product stock, recipe progress, shop upgrade, game progress, transaksi/receipt, dan snapshot. Client tidak dapat mengubah nilai ekonomi dengan Firestore SDK meskipun ia mengubah binary game atau mengirim field tambahan.

Tidak ada jalur penulisan client yang perlu menerima schema tertentu: seluruh penulisan client ditolak. Validasi field, tipe, rentang angka, daftar field yang diizinkan, UID, harga, stok, revision, dan idempotency harus dilakukan di Cloud Functions sebelum transaksi Admin SDK. Menambahkan validasi schema di Rules sambil membuka direct write akan melemahkan batas authority ekonomi dan tidak direkomendasikan.

## Pengujian dengan Firebase Emulator

Workspace saat pemeriksaan berada pada branch `GuGu`; file `firebase.json`, Firestore emulator dependency/configuration, dan Firebase CLI tidak tersedia pada root workspace. Karena itu emulator belum dapat dijalankan di sini. Rules tidak di-deploy.

Setelah konfigurasi Firebase lokal tersedia:

1. Pastikan `firebase.json` menunjuk `firestore.rules` dan port Firestore Emulator. Jangan arahkan test ke project produksi.
2. Jalankan Firestore Emulator dan suite `@firebase/rules-unit-testing` dengan environment emulator lokal.
3. Buat konteks tanpa Auth, konteks UID `alice`, dan konteks UID `bob`.
4. Seed fixture lewat `withSecurityRulesDisabled` agar seeding tidak membuka akses client.
5. Uji matriks berikut:

| Identitas | Operasi | Path | Ekspektasi |
|---|---|---|---|
| Tanpa login | get | `players/alice` | Ditolak |
| Alice | get | `players/alice` | Diizinkan |
| Alice | get | `players/bob` | Ditolak |
| Alice | list | collection `players` | Ditolak |
| Alice | get/list | `players/alice/wallet/main` | Diizinkan |
| Alice | get | `players/bob/wallet/main` | Ditolak |
| Alice | create/update/delete | dokumen milik Alice | Ditolak |
| Alice | read/write | `gameConfig/catalog` | Ditolak |
| Alice | read/write | collection tak terdaftar | Ditolak |

6. Jalankan test melalui emulator lokal saja, lalu pastikan proses emulator berhenti. Jangan memakai `firebase deploy` untuk pengujian.

Contoh bentuk pemeriksaan test (sesuaikan nama SDK dan project test dengan package yang sudah dipakai project):

```js
await assertSucceeds(getDoc(doc(aliceDb, "players/alice")));
await assertFails(getDoc(doc(aliceDb, "players/bob")));
await assertFails(setDoc(doc(aliceDb, "players/alice/wallet/main"), { balance: 999999 }));
await assertFails(getDoc(doc(unauthenticatedDb, "players/alice")));
```

## Batasan dan tindakan lanjutan

- Rules tidak melindungi data yang telah diubah pada perangkat; Local JSON tetap input tidak terpercaya.
- Admin SDK callable Functions tidak tunduk pada Rules. Fungsi wajib memverifikasi token, mengambil UID hanya dari `request.auth.uid`, memvalidasi input dan menjalankan transaksi ekonomi secara server-side.
- Rules ini menolak pembacaan langsung `gameConfig`. Bila client memerlukan katalog tampilan, sediakan endpoint/collection publik terpisah berisi data non-rahasia dan aturan baca khusus; jangan membuka katalog harga otoritatif.
- Setelah konfigurasi emulator dan dependency tersedia, jalankan matriks test di atas. Deploy hanya dilakukan manual setelah hasil test ditinjau.
