# PetroOps

Aplikasi laporan produksi harian sumur minyak: operator mencatat, supervisor memeriksa, lalu produksi lapangan dialokasikan ke tiap sumur.

Ini project portfolio. Nama lapangan, sumur, dan semua angkanya adalah data simulasi.

![Dashboard](docs/images/dashboard.png)

## Masalah yang diselesaikan

Laporan harian yang dikirim lewat spreadsheet rawan salah hitung, dobel, atau berubah setelah disetujui. PetroOps menjaga tiga hal:

- **Angkanya masuk akal.** Jam produksi + downtime harus tepat 24 jam. Volume minyak, air, dan *deferred production* dihitung server.
- **Ada pemeriksaan.** Laporan melewati Draft → Submitted → Approved atau Rejected. Laporan yang sudah disetujui terkunci, dan setiap perubahan tercatat di audit log.
- **Total sumur sama dengan meter.** Volume meter dibagi ke sumur secara pro-rata, tanpa selisih pembulatan.

## Fitur

| Peran | Yang bisa dilakukan |
|---|---|
| Operator | Membuat, mengubah, dan mengirim laporannya sendiri |
| Supervisor | Menyetujui atau menolak laporan, menjalankan alokasi |
| Admin | Mengelola sumur dan membuat akun |

Semua peran dapat melihat dashboard, menyaring laporan, dan mengekspor CSV.

## Integritas data

Beberapa aturan dijaga di server dan database, bukan hanya di tampilan:

- **Satu laporan per sumur per hari.** Unique index di database mencegah laporan ganda. Kalau dua permintaan masuk bersamaan, satu berhasil dan yang lain mendapat 409.
- **Pembuat laporan tidak boleh menyetujui laporannya sendiri.** Pemisahan tugas ini dicek di server.
- **Dua orang tidak bisa saling menimpa.** Perubahan laporan memakai `xmin` PostgreSQL sebagai optimistic concurrency token. Versi yang sudah usang ditolak dengan 409.
- **Hanya hari yang lengkap yang dihitung.** Dashboard dan alokasi melewati hari yang masih punya laporan belum disetujui, supaya angkanya tidak turun palsu.
- **Alokasi selalu tepat.** Pembulatan memakai metode largest remainder, sehingga jumlah semua sumur sama dengan volume meter.
- **Ekspor CSV aman dari formula injection.**

## Teknologi

- C# / ASP.NET Core 10, Entity Framework Core 10
- PostgreSQL 16
- JWT dengan otorisasi berbasis peran
- React 19, TypeScript, Vite, Bootstrap
- xUnit, Docker Compose, GitHub Actions

## Menjalankan dengan Docker

```bash
cp .env.example .env    # lalu ganti nilainya
docker compose up --build
```

- Aplikasi: http://localhost:8080
- Swagger: http://localhost:5080/swagger

Masuk sebagai `operator`, `supervisor`, atau `admin` dengan `DEMO_PASSWORD` dari `.env`.

## Menjalankan tanpa Docker

Perlu .NET SDK 10, Node.js 22, dan PostgreSQL.

```bash
cd src/PetroOps.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=petroops;Username=postgres;Password=PASSWORD_ANDA"
dotnet user-secrets set "Jwt:Key" "TEKS_ACAK_MINIMAL_32_KARAKTER"
dotnet user-secrets set "Seed:DemoPassword" "PASSWORD_AKUN_DEMO"
dotnet run
```

Database, tabel, dan data simulasi dibuat saat pertama dijalankan. Di terminal lain:

```bash
cd frontend
npm install
npm run dev
```

Buka http://localhost:5173.

## Tes

```bash
dotnet test
```

## Struktur

```
src/PetroOps.Api/
  Controllers/   HTTP dan otorisasi
  Services/      alur kerja dan akses data
  Domain/        rumus produksi dan alokasi, tanpa database
  Models/        entity dan aturan perubahan status
  Data/          DbContext dan data simulasi
tests/           unit test rumus dan alur status
frontend/        React
```

## Rumus

| Nilai | Rumus |
|---|---|
| Air (bbl) | gross × water cut |
| Minyak (bbl) | gross − air |
| Deferred oil (bbl) | potensi sumur × jam downtime ÷ 24 |
| Faktor alokasi | volume meter ÷ total minyak semua sumur |
| Alokasi sumur | minyak sumur × faktor alokasi |

## Batasan

- Data diinput manual, belum terhubung ke SCADA.
- Volume dianggap sudah pada kondisi standar. Koreksi suhu dan tekanan belum ada.
- Alokasi hanya untuk minyak, belum gas dan air.
- Batas faktor alokasi 0,95–1,05 adalah contoh, bukan standar perusahaan mana pun.
- Dashboard melewati hari yang laporannya belum semua disetujui, tetapi belum mendeteksi sumur yang laporannya belum dibuat sama sekali.
