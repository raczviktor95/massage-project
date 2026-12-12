> Ez az alkalmazás korábbi funkcionális dokumentációja. Az aktuális verziók, indítási parancsok és DevOps-ellenőrzések a [README-ben](../README.md) szerepelnek.

# Szoftveres dokumentacio

## Projekt celja

A projekt egy masszazs idopontfoglalasi web-rendszer. A latogatok megtekinthetik a szolgaltatasokat es a cikkeket, a regisztralt vendegek idopontot foglalhatnak, a masszor kezeli az idosavokat es a naptarat, az admin pedig karbantartja a torzsadatokat.

## Valasztott technologiai stack

- **Adatbazis:** MongoDB 8.
- **Backend:** ASP.NET Core 8 Web API.
- **Frontend:** Angular 18, Angular Material, Bootstrap, SCSS.
- **Autentikacio/session:** JWT Bearer token, kliens oldali session tarolassal es lejaratfigyelessel.
- **Kontenerizalas:** Docker Compose kulon `database`, `backend`, `frontend` es `mongo-express` szolgaltatassal.

## Technologiai dontesek indoklasa

Az ASP.NET Core Web API eros tipusrendszert, beepitett middleware lancot, egyszeru dependency injectiont es jol dokumentalhato REST kontrollereket ad. A MongoDB rugalmas dokumentummodellt biztosit, ami jol illik a masszor profilokhoz, cikkekhez, idosavakhoz es foglalasokhoz. Az Angular komponensalapu felepitese alkalmas tobb szerepkoros, urlapokban gazdag GUI-ra. A Docker Compose azert kerult be, hogy a teljes rendszer egy paranccsal indithato legyen, es az adatbazis se legyen kezzel telepitendo feltetel.

## Architektura

A rendszer harom fo retegre oszlik:

- **Frontend:** Angular komponensek, route guardok, HTTP service-ek es auth interceptor. A felulet REST hivasokat indit a `/api` utvonalon.
- **Backend:** ASP.NET Core kontrollerek, service reteg, Mongo repository, JWT token generalas es validacio.
- **Adatbazis:** MongoDB kollekciok validacios szabalyokkal, indexekkel es demo adatokkal.

A backend indulaskor futtatja a `SeedData.EnsureDemoDataAsync` folyamatot, igy a demo adatok akkor is rendelkezesre allnak, ha nem a Docker init script hozta letre az adatbazist.

A repository tartalmaz egy kulon futtathato seed fajlt is: `database/seed-test-data.js`. Ez a MongoDB-be tolti az alap tesztadatokat akkor is, ha kezzel szeretnenk ujra letrehozni vagy frissiteni a demo adatokat. A Docker image ezt a fajlt is bemasolja a `/docker-entrypoint-initdb.d/` mappaba, ezert teljesen uj Mongo volume eseten automatikusan lefut.

## Adatmodell es kapcsolatok

A kovetkezo entitasok/kollekciok vannak megvalositva:

- `users`: felhasznalok, email, jelszo hash, szerepkor.
- `customers`: vendeg profilok, `userId` kapcsolattal a `users` kollekciohoz.
- `masseur`: masszor profilok, `userId` kapcsolattal a `users` kollekciohoz.
- `massagetypes`: masszazstipusok, ar, idotartam, aktiv allapot.
- `availability`: masszor elerhetosegi idosavok, `masseurId` kapcsolattal.
- `appointment`: foglalasok, `customerId`, `masseurId`, `massageTypeId` kapcsolatokkal.
- `articles`: publikus es adminisztralhato cikkek.
- `masseurreviews`: vendegek masszor ertekelesei, `customerId` es `masseurId` kapcsolattal.
- `applicationsettings`: rendszerbeallitasok, peldaul minimum elore foglalasi ido.

Kapcsolatkezeles:

- Egy `user` lehet vendeg, masszor vagy admin.
- A vendeg profil egy `customers.userId` mezon keresztul kapcsolodik a felhasznalohoz.
- A masszor profil egy `masseur.userId` mezon keresztul kapcsolodik a felhasznalohoz.
- Egy masszor tobb masszazstipust vallalhat a `masseur.massageTypeIds` listan keresztul.
- Egy foglalas egy vendeghez, egy masszorhoz es egy masszazstipushoz kapcsolodik.
- Az ertekeleseknel egyedi index biztositja, hogy ugyanaz a vendeg ugyanazt a masszort csak egyszer ertekelje.

## REST API

Fobb vegpontcsoportok:

- `POST /api/auth/register` - regisztracio.
- `POST /api/auth/login` - belepes, JWT session adatok visszaadasa.
- `GET /api/masseurs` - publikus aktiv masszor lista.
- `POST/PUT/DELETE /api/masseurs/admin...` - admin masszor CRUD.
- `GET/POST/PUT/DELETE /api/massage-types...` - masszazstipus lista es admin CRUD.
- `GET/POST/PUT/DELETE /api/availability...` - masszor idosav kezeles.
- `GET/POST/PUT/DELETE /api/appointments...` - foglalas kezeles.
- `GET/POST/PUT/DELETE /api/articles...` - cikk lista es admin CRUD.
- `GET/POST /api/masseur-reviews...` - ertekelesek listazasa es rogzitese.
- `GET/PUT /api/admin/settings` - rendszerbeallitasok.

A publikus katalogus jellegu `GET` vegpontok bejelentkezes nelkul is hasznalhatok. A letrehozas, modositas es torles vegpontok JWT autentikaciohoz es szerepkorhoz vannak kotve.

## Autentikacio es session-kezeles

A felhasznalo belepeskor JWT tokent kap. A token tartalmazza a felhasznalo azonositojat, emailjet es szerepkoret. A backend a `JwtBearer` middleware-rel minden vedett keresen ellenorzi:

- a token alairasat,
- az issuer/audience erteket,
- a lejarati idot,
- a szerepkor alapu jogosultsagot.

A frontend az auth sessiont `localStorage` alatt tarolja, az `auth.interceptor` minden REST kereshez hozzaadja az `Authorization: Bearer ...` fejlecet. A kliens figyeli a `expiresAtUtc` erteket, lejart session eseten kijelentkezteti a felhasznalot.

## Megvalositott funkcionalis kovetelmenyek

- Regisztracio es belepes.
- Szerepkor alapu hozzaferes: admin, masszor, vendeg.
- REST API CRUD muveletek MongoDB adatbazissal.
- Vedett letrehozas/modositas/torles muveletek.
- GUI-n keresztuli CRUD:
  - admin: masszorok, masszazstipusok, cikkek, beallitasok;
  - masszor: profil, idosavok, vallalt tipusok, foglalasi naptar;
  - vendeg: foglalasok, ertekelesek.
- Demo adatok automatikus letrehozasa.
- Swagger dokumentacio backend oldalon.

## Megvalositott nem-funkcionalis kovetelmenyek

- **Biztonsag:** PBKDF2 alapu jelszo hashing, JWT alairas, szerepkor alapu autorizacio.
- **Validacio:** adatannotaciok, MongoDB JSON schema validatorok, egyedi indexek.
- **Futtathatosag:** Docker Compose alapu teljes rendszerinditas.
- **Karbantarthatosag:** kontrollerek, service-ek, repository es modellek kulon mappakban.
- **Felhasznaloi elmeny:** szerepkoronkent kulon navigacio, urlapvalidacio es visszajelzes snackbar uzenetekkel.
- **Hibaturo mukodes:** demo seed fut backend indulaskor is, nem csak Mongo initkor.

## Demo adatok

A rendszer alapbol tartalmaz:

- demo admin felhasznalot,
- demo masszor felhasznalot es profilt,
- masszazstipusokat kepekkel,
- cikkeket,
- ertekeles demo adatokat,
- alap alkalmazasbeallitasokat.

Demo belepesek:

- Admin: `admin@example.com` / `Admin123!`
- Masszor: `masszor@example.com` / `Masszor123!`

Vendeg felhasznalo a webes regisztracios feluleten hozhato letre.

## Kezi tesztadat generalas

A `database/seed-test-data.js` fajl idempotens MongoDB seed script. Letrehozza vagy frissiti a legfontosabb alap adatokat:

- admin, masszor es vendeg teszt felhasznalok,
- vendeg es masszor profilok,
- teszt masszazstipusok,
- masszor elerhetosegi idosavok,
- fuggo es visszaigazolt foglalas,
- publikus cikkek,
- masszor ertekelesek,
- alkalmazasbeallitasok es indexek.

Docker Compose adatbazis hasznalata eseten:

```powershell
docker compose exec database mongosh /docker-entrypoint-initdb.d/seed-test-data.js
```

Helyi `mongosh` hasznalata eseten:

```powershell
mongosh "mongodb://localhost:27017" database/seed-test-data.js
```

A seed fajl tobbszori futtatasa nem duplikalja a rekordokat, mert fix azonositokkal, emaillel es nevvel vegez `upsert` muveleteket.

Seedelt teszt belepesek:

- Admin: `admin@example.com` / `Admin123!`
- Masszor: `masszor@example.com` / `Masszor123!`
- Vendeg: `customer@example.com` / `Customer123!`

## Telepites es futtatas

A telepitesi es futtatasi lepeseket a gyokerben talalhato `README.md` tartalmazza. A teljes rendszer Dockerrel a kovetkezo paranccsal indithato:

```powershell
docker compose up --build
```

## Ellenorzes

Backend ellenorzes:

```powershell
dotnet build massage-project.sln
```

Frontend build ellenorzes:

```powershell
cd frontend
npm run build
```

## Beadando mappak

- Szoftveres dokumentacio: `docs/software-documentation.md`
- AI prompt elemzes es exportok: `prompts/`
- Futtatasi segedlet: `README.md`
