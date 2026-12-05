# Chakra Backend

Backend API untuk sistem **pembayaran premi secara cicilan**. Admin membuat premi dengan tenor tertentu, sistem membagi total premi menjadi cicilan bulanan, pelanggan membayar lewat **Midtrans**, dan pengingat jatuh tempo dikirim lewat **Telegram**.

Project ini dibuat untuk menunjukkan cara membangun backend yang **konsisten dan aman terhadap kegagalan** pada alur uang: transaksi ACID, Outbox Pattern, dan penanganan webhook yang idempoten.

---

## Daftar Isi

1. [Fitur Utama](#fitur-utama)
2. [Tech Stack](#tech-stack)
3. [Arsitektur](#arsitektur)
4. [Alur Bisnis](#alur-bisnis)
5. [Konsep ACID Transactions](#konsep-acid-transactions)
6. [Outbox Pattern](#outbox-pattern)
7. [Idempotency dan Concurrency](#idempotency-dan-concurrency)
8. [Daftar Endpoint](#daftar-endpoint)
9. [Menjalankan Project](#menjalankan-project)
10. [Testing](#testing)

---

## Fitur Utama

- **Manajemen premi.** Admin membuat, mengubah, dan membatalkan premi. Total premi dibagi otomatis menjadi cicilan bulanan. Tanggal jatuh tempo menyesuaikan akhir bulan, misalnya tanggal 31 menjadi 28 Februari.
- **Pembayaran online (Midtrans Snap).** Cicilan dibayar lewat payment link. Status pembayaran diterima dan diverifikasi lewat webhook.
- **Penanganan pembayaran bermasalah.** Pembayaran yang sudah lunas di Midtrans tapi tidak bisa diterapkan (nominal berbeda, premi sudah dibatalkan, dan sebagainya) masuk ke status `Unapplied`. Admin lalu memilih alokasi manual atau refund.
- **Notifikasi Telegram.** Konfirmasi pembayaran dan pengingat jatuh tempo (H-3, H-1, dan berulang setelah jatuh tempo) dikirim lewat bot Telegram.
- **Scheduler pengingat harian.** Background job yang berjalan tiap hari pada jam tertentu dan aman dijalankan oleh lebih dari satu instance.
- **Autentikasi dan otorisasi.** JWT Supabase dengan role `User` dan `Admin`. Pengecekan role dilakukan di pipeline MediatR.

## Tech Stack

| Area | Teknologi |
|---|---|
| Framework | .NET 9, ASP.NET Core Minimal API |
| Database | PostgreSQL (Supabase), Entity Framework Core + Npgsql |
| CQRS | MediatR (command, query, dan domain event) |
| Validasi | FluentValidation |
| Mapping | Mapster |
| Paging dan filter | Gridify |
| Auth | JWT Bearer (Supabase Auth) |
| Payment gateway | Midtrans (Snap) |
| Notifikasi | Telegram Bot API |
| Dokumentasi API | OpenAPI + Scalar |
| Test | xUnit |

## Arsitektur

Clean Architecture dengan empat layer. Dependensi hanya mengarah ke dalam.

```
Chakra.API             -> endpoint, auth, middleware, konfigurasi DI
Chakra.Application     -> use case (CQRS), validator, interface (IApplicationDbContext, IMidtransClient, ...)
Chakra.Domain          -> entity, aggregate, domain event, aturan bisnis (tanpa dependensi infrastruktur)
Chakra.Infrastructure  -> EF Core, migrasi, background job, klien Midtrans dan Telegram
Chakra.UnitTests       -> unit test untuk domain dan logika inti
```

Setiap use case punya foldernya sendiri di `Chakra.Application/Features/<Modul>/{Commands|Queries}/<NamaUseCase>`, berisi command/query, handler, dan validator.

Aturan bisnis diletakkan di **domain**, bukan di handler. Contohnya "cicilan sebelumnya harus lunas dulu" ada di `Premium.MarkInstallmentPaid`. Dengan begitu aturan tidak bisa terlewat oleh jalur apa pun yang memanggilnya (webhook, pembayaran manual admin, atau alokasi manual).

Modul utama:

| Modul | Tanggung jawab |
|---|---|
| Premium | Siklus hidup premi dan jadwal cicilan |
| Installments | Daftar dan pembayaran cicilan |
| Payments | Payment link, pembayaran `Unapplied`, alokasi, dan refund |
| Midtrans | Webhook, verifikasi signature, dan sinkronisasi status |
| Telegram | Menautkan akun dan webhook bot |
| Outbox | Antrian pesan keluar dan worker pengirim |
| Scheduler | Pengingat jatuh tempo harian |
| Users | Data pengguna dan role |

## Alur Bisnis

```
Admin buat premi (12.000.000, tenor 7 bulan)
        |
        v
Sistem membuat 7 cicilan (1-6 = 1.714.285, ke-7 = 1.714.290, selisih pembulatan masuk cicilan terakhir)
        |
        v
Pelanggan minta payment link -> PaymentTransaction (Pending) + Snap token Midtrans
        |
        v
Pelanggan bayar -> Midtrans memanggil webhook
        |
        v
Webhook: verifikasi signature -> tanya ulang status ke Midtrans -> terapkan ke cicilan
        |
        +-- valid          -> cicilan Paid, event InstallmentPaid -> pesan Outbox (satu transaksi)
        +-- tidak valid    -> PaymentTransaction Unapplied -> admin Allocate atau Refund
```

Webhook tidak dipercaya begitu saja. Setelah signature valid, handler **menanyakan ulang status ke Midtrans** sebelum mengubah data.

Status pembayaran: `Pending`, `Paid`, `Failed`, `Expired`, `Unapplied`, `Allocated`, `Refunded`.
Status cicilan: `Pending`, `Reminder1`, `Reminder2`, `Paid`, `Overdue`, `Cancelled`.

---

## Konsep ACID Transactions

ACID adalah empat jaminan yang membuat sebuah transaksi database bisa dipercaya. Ini penting untuk sistem pembayaran, karena uang tidak boleh "setengah tercatat". Berikut penerapannya di project ini.

### A: Atomicity (semua berhasil atau semua dibatalkan)

Saat sebuah cicilan dibayar, ada beberapa perubahan yang harus terjadi bersamaan:

1. Status cicilan menjadi `Paid`.
2. Status premi menjadi `Completed` jika itu cicilan terakhir.
3. Status `PaymentTransaction` menjadi `Paid`.
4. Pesan notifikasi Telegram dimasukkan ke tabel Outbox.
5. Link pembayaran lain untuk cicilan yang sama ditandai untuk dikedaluwarsakan.

Semuanya terjadi dalam **satu `SaveChangesAsync()`**. EF Core membungkusnya dalam satu transaksi database, sehingga kalau salah satu langkah gagal, tidak ada perubahan yang tersimpan. Tidak akan ada kondisi "cicilan sudah lunas tapi transaksinya masih Pending".

Poin 4 dan 5 bisa ikut atomik karena domain event diproses **di dalam** proses `SaveChanges`. `DispatchDomainEventsInterceptor` mempublikasikan event sebelum data disimpan, lalu handler seperti `InstallmentPaidEventHandler` menambahkan baris Outbox ke `DbContext` yang sama.

### C: Consistency (data selalu berada di keadaan valid)

Database tidak boleh berpindah dari satu keadaan valid ke keadaan tidak valid. Dijaga di dua tempat:

- **Aturan domain.** `Premium.MarkInstallmentPaid` menolak pembayaran jika premi tidak aktif, cicilan sudah lunas, atau cicilan sebelumnya belum dibayar. Transisi status juga dijaga (`EnsureStatus`), misalnya transaksi yang sudah `Refunded` tidak bisa menjadi `Paid`.
- **Constraint database.** Contohnya `OrderId` pada pembayaran bersifat unik, email pengguna unik, dan token tautan Telegram unik.

Di webhook, nominal yang dibayar dibandingkan dengan nominal cicilan. Kalau berbeda, pembayaran tidak diterapkan dan masuk `Unapplied`. Uang pelanggan tidak hilang, dan data cicilan tidak salah.

### I: Isolation (transaksi bersamaan tidak saling merusak)

Contoh kasus: webhook Midtrans datang dua kali hampir bersamaan, atau admin menekan "allocate" saat webhook sedang diproses. Project ini memakai dua teknik:

1. **Optimistic concurrency** dengan kolom sistem PostgreSQL `xmin` sebagai `RowVersion` pada `Installment`, `PaymentTransaction`, dan `JobRun`. Jika baris sudah diubah proses lain sejak dibaca, `SaveChanges` melempar `DbUpdateConcurrencyException`. Handler menangkapnya dan mengembalikan `409 Conflict` atau `503` agar pemanggil mencoba lagi, tanpa menimpa data diam-diam.
2. **Pessimistic locking** untuk worker latar belakang dengan `SELECT ... FOR UPDATE SKIP LOCKED`. Baris yang sedang diproses worker lain dilewati, sehingga dua instance aplikasi tidak memproses baris yang sama (lihat bagian Outbox).

### D: Durability (data yang sudah commit tidak hilang)

Setelah transaksi di-commit, data aman walau server mati. Jaminan ini datang dari PostgreSQL (Write-Ahead Log). Aplikasi mendukungnya dengan memastikan **tidak ada efek samping penting yang hanya ada di memori**. Pesan Telegram yang belum terkirim, misalnya, disimpan sebagai baris di tabel Outbox, bukan di antrian in-memory.

---

## Outbox Pattern

### Masalah yang diselesaikan

Setelah pembayaran sukses, sistem harus (a) mengubah database dan (b) mengirim pesan Telegram. Keduanya berada di sistem yang berbeda, dan **tidak ada transaksi yang mencakup database dan API eksternal** (*dual-write problem*).

Kalau pesan dikirim langsung di dalam handler:

| Skenario | Akibat |
|---|---|
| Kirim Telegram dulu, lalu simpan DB, dan DB gagal | Pelanggan dapat notifikasi "berhasil", tapi cicilan belum lunas |
| Simpan DB dulu, lalu kirim Telegram, dan Telegram down atau aplikasi crash | Cicilan lunas, tapi pelanggan tidak pernah diberi tahu |
| Telegram lambat | Request pembayaran ikut lambat atau timeout |

### Solusi

Jangan kirim pesan di dalam transaksi bisnis. **Tulis niat mengirim pesan sebagai baris di tabel `OutboxMessages` pada transaksi yang sama**, lalu biarkan worker terpisah yang mengirimkannya.

```
 Request / webhook                          Worker (OutboxProcessor)
 -----------------                          ------------------------
 BEGIN TRANSACTION                          setiap N detik:
   update cicilan -> Paid                     BEGIN TRANSACTION
   update PaymentTransaction -> Paid          SELECT ... FOR UPDATE SKIP LOCKED
   INSERT OutboxMessages (belum terkirim)     kirim ke Telegram
 COMMIT   <- atomik, semuanya atau tidak      tandai Processed / Failed
                                              COMMIT
```

Karena baris Outbox ikut di transaksi yang sama, hasilnya hanya ada dua kemungkinan: **pembayaran tercatat dan pesan pasti akan terkirim**, atau **tidak ada yang tercatat dan tidak ada pesan**. Tidak ada kondisi tengah.

### Implementasi di project ini

| Komponen | Lokasi | Peran |
|---|---|---|
| `OutboxMessage` | `Chakra.Domain/Entities/OutboxMessage.cs` | Entity pesan: `Payload`, `IsProcessed`, `RetryCount`, `LastError` |
| `InstallmentPaidEventHandler` | `Chakra.Application/Features/Installments/Events` | Menulis baris Outbox saat cicilan lunas |
| `DispatchDomainEventsInterceptor` | `Chakra.Infrastructure/Interceptors` | Membuat handler event berjalan dalam transaksi `SaveChanges` yang sama |
| `OutboxProcessor` | `Chakra.Infrastructure/BackgroundJobs` | Worker yang mengirim pesan |

Cara kerja worker:

- **Polling berkala.** Interval, ukuran batch, dan batas retry diatur lewat konfigurasi `Outbox`.
- **`FOR UPDATE SKIP LOCKED`.** Jika aplikasi berjalan di beberapa instance, tiap instance mengambil batch berbeda dan pesan tidak terkirim ganda.
- **Retry.** Pesan yang gagal terkirim menaikkan `RetryCount` dan dicoba lagi di putaran berikutnya, sampai batas `MaxRetries`.
- **Dead letter.** Kegagalan yang tidak akan sembuh dengan retry, misalnya payload rusak atau pengguna belum menautkan Telegram, langsung ditandai selesai gagal dengan `MarkAsDeadLetter` supaya tidak diulang terus-menerus.
- **Keterbatasan yang diterima.** Jaminannya adalah *at-least-once delivery*. Jika aplikasi mati tepat setelah pesan terkirim tapi sebelum ditandai `Processed`, pesan bisa terkirim dua kali. Untuk notifikasi hal ini bisa diterima. Untuk operasi yang tidak boleh ganda, penerima harus idempoten.

---

## Idempotency dan Concurrency

Midtrans bisa mengirim webhook yang sama berkali-kali. Beberapa lapis pertahanan menjaga agar pembayaran tidak diproses dua kali:

- **Transaksi final diabaikan.** Jika `PaymentTransaction` sudah final, webhook berikutnya dibalas `Already processed` tanpa mengubah apa pun.
- **Domain idempoten.** `Premium.MarkInstallmentPaid` yang dipanggil ulang dengan `OrderId` yang sama mengembalikan cicilan tanpa perubahan atau event baru. Ini diuji di `Pay_SameMidtransOrderTwice_IsIdempotent`.
- **`OrderId` unik** di database sebagai pengaman terakhir.
- **Verifikasi ganda.** Signature diperiksa, lalu status dikonfirmasi ulang ke API Midtrans, sehingga webhook palsu tidak bisa menandai cicilan lunas.
- **Optimistic concurrency (`xmin`)** menolak dua proses yang mengubah baris yang sama secara bersamaan.

---

## Daftar Endpoint

Semua endpoint berada di bawah `/api/v1`. Dokumentasi interaktif tersedia lewat Scalar saat aplikasi berjalan.

| Method | Path | Akses | Fungsi |
|---|---|---|---|
| GET | `/premiums` | Login | Daftar premi (paging dan filter) |
| GET | `/premiums/{id}` | Login | Detail premi |
| POST | `/premiums` | Admin | Buat premi dan jadwal cicilan |
| PUT | `/premiums/{id}` | Admin | Ubah premi |
| POST | `/premiums/{id}/cancel` | Admin | Batalkan premi |
| POST | `/premiums/{id}/reminders/pause` | Admin | Jeda pengingat |
| POST | `/premiums/{id}/reminders/resume` | Admin | Lanjutkan pengingat |
| GET | `/installments?premiumId=` | Login | Jadwal cicilan sebuah premi |
| GET | `/installments/{id}` | Login | Detail cicilan |
| POST | `/installments/{id}/pay` | Admin | Tandai cicilan dibayar secara manual |
| POST | `/installments/{id}/payment-link` | Login | Buat payment link Midtrans |
| GET | `/payments/unapplied` | Admin | Pembayaran yang belum bisa diterapkan |
| POST | `/payments/{id}/allocate` | Admin | Alokasikan pembayaran ke cicilan |
| POST | `/payments/{id}/refund` | Admin | Refund pembayaran |
| POST | `/webhooks/midtrans` | Publik (signature) | Notifikasi status dari Midtrans |
| POST | `/telegram-links` | Login | Buat tautan untuk menghubungkan Telegram |
| POST | `/webhooks/telegram` | Publik (secret) | Webhook bot Telegram |
| GET | `/users` | Admin | Daftar pengguna (paging) |
| GET | `/users/me` | Login | Data pengguna yang sedang login |
| POST | `/daily-reminders/run` | Admin, Development saja | Menjalankan pengingat harian secara manual |

> Login = pengguna terautentikasi mana pun. Admin = role Admin, dicek di pipeline MediatR lewat `IAdminRequest`. Pembatasan data per pengguna untuk role biasa ada di handler masing-masing.

## Menjalankan Project

**Prasyarat:** .NET 9 SDK, PostgreSQL (atau project Supabase), akun sandbox Midtrans, dan bot Telegram (opsional, untuk notifikasi).

1. Salin konfigurasi contoh dan isi nilainya:

   ```bash
   cp Chakra.API/appsettings.example.json Chakra.API/appsettings.Development.json
   ```

   Isi `ConnectionStrings`, `SupabaseAuth`, `Midtrans`, dan `Telegram`. File `appsettings*.json` (selain `.example`) sudah masuk `.gitignore` dan tidak boleh di-commit.

2. Jalankan migrasi database:

   ```powershell
   ./update-database.ps1
   ```

3. Jalankan API:

   ```bash
   dotnet run --project Chakra.API --launch-profile "Chakra.API: Development"
   ```

   API berjalan di `http://localhost:5277`, dengan dokumentasi Scalar saat environment Development.

Membuat migrasi baru: `./add-migration.ps1 -Name NamaMigrasi`.

**Scheduler pada Development.** `Scheduler:TimeScale` bisa diubah ke `Minutes` bersama `SimulationStartDate` untuk mensimulasikan hari jatuh tempo tanpa menunggu. Mode ini hanya diizinkan di Development.

## Testing

```bash
dotnet test
```

Unit test mencakup logika inti: jadwal cicilan dan pembulatan, aturan pembayaran dan idempotency, pembatalan premi, kebijakan pengingat, siklus transaksi pembayaran, verifikasi signature Midtrans, dan pencatatan job scheduler.
