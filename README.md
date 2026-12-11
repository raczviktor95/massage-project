# Masszazs projekt

Teljes web-rendszer masszazs idopontfoglalashoz: MongoDB adatbazis, ASP.NET Core REST API, Angular webalkalmazas, demo adatokkal es szerepkor alapu jogosultsagkezelessel.

## Technologia

- Backend: ASP.NET Core 8 Web API, JWT Bearer autentikacio, Swagger
- Frontend: Angular 22, Angular Material, Bootstrap, SCSS
- Adatbazis: MongoDB 8
- Kontenerizalas: Docker Compose

## Gyors inditas Dockerrel

Elso inditas a repository gyokerebol:

```powershell
pwsh -File scripts/Initialize-LocalSecrets.ps1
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
pwsh -File scripts/Initialize-LocalSecrets.ps1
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
$env:Jwt__SecretKeyFile = (Resolve-Path .secrets/jwt-signing-key).Path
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

## DevOps – foglalások háttérfeldolgozása

A lejárt, vissza nem igazolt foglalásokat külön háttérfolyamat kezeli, API-kérés nélkül. Működés, beállítások és korlátok: [háttérfeldolgozás](docs/background-expiry.md).

Automatizált ellenőrzés külön MongoDB-vel:

```powershell
pwsh -File scripts/Test-AppointmentExpiry.ps1
```

A futás eredménye az evidence/day01 mappába kerül. Az AI-val végzett munkát a [DevOps AI-audit](docs/devops-ai-audit.md) dokumentálja.

## Foglalási unit tesztek

A repository gyökeréből a `dotnet test tests/MassageProject.UnitTests -c Release` parancs futtatja őket. A tesztek memóriában ellenőrzik, hogy a teljes kezelés belefér-e a kiválasztott masszőr szabad idősávjába. Docker és MongoDB nélkül futnak.

## Helyi indítás és adatmegmaradás

A projekt gyökeréből a `docker compose up -d --build` indítja a rendszert. A MongoDB-t a Compose a szolgáltatás hálózati címén pingeli. Az API a sikeres adatbázis-ellenőrzés után indul. A webfelület a http://localhost:3000 címen érhető el. Az API állapotát a http://localhost:5000/healthz mutatja, a http://localhost:5000/readyz pedig az alkalmazás saját MongoDB-kapcsolatát is kipróbálja. A normál leállítás parancsa `docker compose down`. A `-v` kapcsoló törli a volume-ot és a benne tárolt adatokat.

### Automatikus helyreállítási próba

Docker Compose 2.24.4 vagy újabb, Git és PowerShell 7 szükséges. A projekt gyökeréből:

```powershell
pwsh -File scripts/Test-ComposeRecovery.ps1
```

A szkript új könyvtárba másolja a munkapéldány buildhez szükséges fájljait, és saját Compose-projektet indít üres MongoDB-volume-mal. A masszőr egy szabad időpontot hoz létre, a vendég pedig a frontend proxyján keresztül lefoglalja. A teszt leállítja a saját adatbázisát, ellenőrzi a 200-as liveness és az 503-as readiness választ, majd visszaindítja a MongoDB-t, és megvárja a readiness 200-at.

Ezután a teszt megtartja a volume-ot, újraépíti és létrehozza a konténereket. A vendég újra belép, és visszaolvassa a foglalását. Az ellenőrzés összeveti az azonosítót, a vendéget, a masszőrt, a típust, az időpontot és a státuszt. Az [eredményfájl](evidence/day01/compose-recovery.json) a két adatbázis-konténer azonosítóját is tartalmazza. A próba végén a saját tesztkörnyezetét takarítja el. Ez a próba a meglévő volume megőrzését vizsgálja; biztonsági mentés visszatöltését külön kell tesztelni.

## Folyamatos integráció

A GitHub Actions CI minden push és pull request esetén fut, és az Actions felületéről kézzel is indítható. A workflow a .github/workflows/ci.yml fájlban található.

A unit job .NET 8 SDK-val visszaállítja a függőségeket, lefordítja a solutiont és futtatja a unit teszteket. Sikeres unit job után párhuzamosan indul a MongoDB-s lejáratfeldolgozási teszt és a teljes Compose-próba. A Compose-próba lefordítja az Angular frontendet és a backendet, majd API-n keresztül foglalást hoz létre, kiesést és helyreállítást vizsgál.

Mindhárom job hibánál megbuktatja a pipeline-t. A futás végén a rendelkezésre álló teszteredményeket akkor is megpróbálja feltölteni, ha egy ellenőrzés hibázott. A GitHub Actions futás oldalán az Artifacts résznél a unit-tests, mongodb-expiry és compose-recovery csomagok tölthetők le. A megőrzési idő 14 nap, ezért a beadáshoz kiválasztott végső bizonyítékokat tartósan is el kell menteni.

Az Ubuntu 24.04 runner Dockerét használjuk. Az evidence/ci mappa a futás közben keletkezik. A workflow csak olvasási jogosultságot kér a repositoryhoz. A helyi parancsokat és a workflow szintaxisát ellenőriztem, az első GitHubon futó pipeline eredményét a változtatások feltöltése után lehet ellenőrizni.

A 2026. december 7-i automatikus GitHubos ellenőrzésben mindhárom job sikerült, és mindhárom artifact feltöltődött. A vizsgált forráscommit 25705264. [Sikeres CI-futás](https://github.com/raczviktor95/massage-project/actions/runs/47904921310). Az összefoglaló az evidence/day02/github-ci-success.json fájlban található.

## Biztonsági vizsgálat és helyi kiadás

A JWT-kulcs külön, Gitből kizárt fájlban van. Az első Compose-indítás előtt futtatom a scripts/Initialize-LocalSecrets.ps1 parancsot. A biztonsági kapuk, SBOM-ok és helyi kiadások leírása a [biztonsági dokumentációban](docs/security-and-artifacts.md) található.

## Kubernetes-környezetek

A staging webfelület a http://localhost:18080 címen, a production-like környezet a http://localhost:18081 címen érhető el a külön kind-klaszter indítása után. Saját adatbázisuk, PVC-jük és JWT-kulcsuk van. A chart, a helyi telepítés és az automatizált hibás kiadás/rollback próba a [telepítési leírásban](docs/kubernetes-environments.md) található.
