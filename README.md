# Masszazs projekt

Teljes web-rendszer masszazs idopontfoglalashoz: MongoDB adatbazis, ASP.NET Core REST API, Angular webalkalmazas, demo adatokkal es szerepkor alapu jogosultsagkezelessel.

## Technologia

- Backend: ASP.NET Core 8 Web API, JWT Bearer autentikacio, Swagger
- Frontend: Angular 18, Angular Material, Bootstrap, SCSS
- Adatbazis: MongoDB 8
- Kontenerizalas: Docker Compose

## Gyors inditas Dockerrel

Elso inditas a repository gyokerebol:

```powershell
docker compose up --build
```

Elerheto szolgaltatasok:

- Webalkalmazas: http://localhost:3000
- Backend Swagger: http://localhost:5000/swagger
- Mongo Express: http://localhost:8081
- MongoDB: `mongodb://localhost:27017`

Demo belepesek:

- Admin: `admin@example.com` / `Admin123!`
- Masszor: `masszor@example.com` / `Masszor123!`
- Uj vendeg felhasznalo a feluleten a `Regisztracio` oldalon hozhato letre.

Ha teljesen tiszta adatbazissal szeretned ujrainditani a demot:

```powershell
docker compose down -v
docker compose up --build
```

## Tesztadatok generalasa

A projekt tartalmaz kulon MongoDB seed fajlt is:

```text
database/seed-test-data.js
```

Dockerrel futo adatbazisba igy toltheto be:

```powershell
docker compose exec database mongosh /docker-entrypoint-initdb.d/seed-test-data.js
```

Ha helyileg telepitett `mongosh`-t hasznalsz:

```powershell
mongosh "mongodb://localhost:27017" database/seed-test-data.js
```

A seed fajl idempotens: tobbszor futtatva nem hoz letre duplikalt alap adatokat, hanem a fix teszt rekordokat frissiti.
A Dockeres adatbazis image a fajlt az init scriptek koze is bemasolja, ezert uj Mongo volume eseten automatikusan lefut.

A letrehozott teszt vendeg:

- Vendeg: `customer@example.com` / `Customer123!`

## Helyi fejlesztoi futtatas

1. MongoDB inditasa:

```powershell
docker compose up database mongo-express
```

2. Backend inditasa:

```powershell
cd backend
dotnet run
```

3. Frontend inditasa masik terminalban:

```powershell
cd frontend
npm install
npm start
```

Az Angular fejlesztoi szerver a `proxy.conf.json` alapjan a `/api` kereseket a helyi backend fele tovabbitja.

## Ellenorzes

Backend build:

```powershell
dotnet build massage-project.sln
```

Frontend build:

```powershell
cd frontend
npm run build
```

## Projektstruktura

- `backend/` - ASP.NET Core REST API, kontrollerek, service reteg, modellek, Mongo repository
- `frontend/` - Angular kliens alkalmazas es GUI CRUD feluletek
- `database/` - MongoDB Docker image, inicializalo script es tesztadat seed fajl
- `docs/` - szoftveres dokumentacio
- `prompts/` - AI-hasznalati elemzes es exportalt prompt/beszelgetes anyagok

## Fo funkciok

- Regisztracio, belepes, JWT alapu munkamenet es automatikus kijelentkeztetes lejart tokennel.
- Szerepkorok: `admin`, `masseur`, `customer`.
- Admin GUI: masszorok, masszazstipusok, cikkek es alkalmazasbeallitasok kezelese.
- Masszor GUI: sajat profil, vallalt tipusok, elerhetosegi idosavok es naptar kezelese.
- Vendeg GUI: foglalas, sajat foglalasok es ertekelesek kezelese.
- MongoDB demo adatok: demo felhasznalok, masszor profil, masszazstipusok, cikkek es ertekelesek.

Reszletes beadando dokumentacio: `docs/software-documentation.md`.
