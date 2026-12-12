# Masszázs-időpontfoglaló – egyéni DevOps-projekt

Angular webfelület, ASP.NET Core API és tartós MongoDB-adatbázis. A vendég időpontot foglal, a masszőr idősávokat és foglalásokat kezel, az admin pedig alapadatokat módosít. A lejárt, vissza nem igazolt foglalásokat külön háttérfolyamat mondja le és teszi újra foglalhatóvá.

A DevOps-beadás áttekintése: [követelmények és bizonyítékok](docs/submission-map.md). A rendszer és négy folyamat leírása: [architektúra és döntések](docs/architecture-and-flows.md).

## Gyors indítás

Szükséges: működő Docker és Docker Compose 2.24.4 vagy újabb, Git, PowerShell 7, internetkapcsolat. A scriptek x64 Windows és Linux rendszerhez készültek. A Dockeres buildhez nem kell a gépre külön Angular vagy MongoDB.

```powershell
git clone https://github.com/raczviktor95/massage-project.git
cd massage-project
pwsh -File scripts/Initialize-LocalSecrets.ps1
docker compose up -d --build --wait --wait-timeout 180
```

| Belépési pont | Cím |
| --- | --- |
| Webalkalmazás | http://localhost:3000 |
| API / Swagger | http://localhost:5000/swagger |
| Readiness, MongoDB-ellenőrzéssel | http://localhost:5000/readyz |
| Liveness | http://localhost:5000/healthz |

A portok a helyi gép 127.0.0.1 címére vannak kötve. A frontend csak a kész API után indul. A kezdeti build a MongoDB-segédprogramok újrafordítása miatt több percig tarthat.

| Demószerepkör | Email | Jelszó |
| --- | --- | --- |
| Admin | admin@example.com | Admin123! |
| Masszőr | masszor@example.com | Masszor123! |
| Vendég | customer@example.com | Customer123! |

Ezek szándékosan létrehozott demóadatok. Új vendég a Regisztráció oldalon is létrehozható. A valódi JWT-aláírókulcsot a script generálja a Gitből kizárt .secrets mappába; meglévő kulcsot megőriz.

A Mongo Express adatbázis-kezelő csak külön kérésre indul, http://localhost:8081 címen:

```powershell
docker compose --profile tools up -d mongo-express
```

Normál leállítás, az adatok megőrzésével:

```powershell
docker compose down
```

A docker compose down -v törli a MongoDB-volume-ot és az adatait. Ezt csak szándékos demóadat-törlésre használom; mentés helyett nem.

## Automatizált ellenőrzések

A hoston futó tesztekhez .NET 8 futtatókörnyezet és .NET 8 vagy újabb SDK is szükséges. A repository gyökeréből:

```powershell
# 16 unit teszt, adatbázis nélkül.
dotnet test tests/MassageProject.UnitTests -c Release

# Valódi, külön MongoDB: lejárat, hiba és újrapróbálkozás.
pwsh -File scripts/Test-AppointmentExpiry.ps1

# Üres volume, bejelentkezés, foglalás, kiesés és adatmegmaradás.
pwsh -File scripts/Test-ComposeRecovery.ps1

# A beadandó forrás tiszta másolatából mindhárom fenti ellenőrzés.
pwsh -File scripts/Test-CleanCheckout.ps1
```

A Compose-próba saját nevű projektet, véletlen loopback-portokat és friss volume-ot használ. Nem állítja le a normál demót. A végén a saját konténereit és volume-ját eltávolítja. A frontend readiness-válaszának JSON-tartalmát is ellenőrzi, hogy egy SPA HTML-oldal ne számítson tévesen egészséges API-nak.

## CI és ellenőrzött image-ek

A .github/workflows/ci.yml push, pull request és kézi indítás esetén fut. Unit teszt, MongoDB-integráció, Compose-foglalás és helyreállítás, függőségi kapu, három image-vizsgálat, Helm-ellenőrzés, monitoring-szabályteszt és pozitív kontrollal védett history-titokkeresés tartozik hozzá. Az eredményeket artifactként menti; a kiválasztott beadási eredmények az evidence mappában is megtalálhatók.

A HIGH/CRITICAL függőségi és image-találat megbuktatja a kaput. Az image-ekhez CycloneDX SBOM és tartalmi azonosító készül. A frontend lockfájljához külön forrás-SBOM is tartozik. A választásom szerint nincs registry-publikálás; a kiadás helyi image-eket használ.

```powershell
pwsh -File scripts/Build-LocalRelease.ps1 -Version SAJAT-EGYEDI-VERZIO
```

A kiadási mappa ugyanazzal a verzióval nem írható felül. Részletek: [artifactok, biztonság és titkok](docs/security-and-artifacts.md).

## Két környezet, GitOps és monitoring

| Funkció | Elérés a megfelelő labor indítása után | Leírás |
| --- | --- | --- |
| Staging | http://localhost:18080 | [Kubernetes és rollback](docs/kubernetes-environments.md) |
| Production-like | http://localhost:18081 | Saját adatbázis, PVC és JWT-kulcs |
| Argo CD Core | kubectl, nincs külön webes adminfelület | [GitOps és selfHeal](docs/gitops.md) |
| Grafana | http://localhost:13000/d/massage-readiness | [Mérések és riasztás](docs/observability.md) |
| Prometheus | http://localhost:19090 | Szintetikus readiness-mérés és SLI/SLO |

A külön kind-klaszter nem kötelező a gyors Compose-indításhoz. A részletes leírások tartalmazzák az image-előkészítés, a telepítés és a kipróbált hibaútvonalak parancsait. Argo-vezérlés alatt a verzióváltás Gitben történik, nem közvetlen Helm upgrade-del.

## Mentés és visszatöltés

```powershell
pwsh -File scripts/Test-BackupRestore.ps1
```

A próba működő GitOps-labort igényel. Rövid írásszünettel mentést készít, új namespace-be és PVC-re visszatölti, majd külön API-val lekéri a foglalást. Az összes gyűjteményt és indexet összehasonlítja, a sérült archívumot pedig elutasítja. Az eredeti adatbázis megmarad. A mentés a Gitből kizárt .local/backups mappában van. [Eljárás, RPO/RTO és korlátok](docs/backup-and-recovery.md).

## Helyi fejlesztés

Backendhez előbb az adatbázist és a titkot készítem elő:

```powershell
pwsh -File scripts/Initialize-LocalSecrets.ps1
docker compose up -d database
$env:Jwt__SecretKeyFile = (Resolve-Path .secrets/jwt-signing-key).Path
$env:MongoDb__ConnectionString = 'mongodb://127.0.0.1:27017'
dotnet run --project backend --urls http://localhost:5000
```

Másik terminálban, Node 24.15.0 és npm használatával:

```powershell
cd frontend
npm ci
npm start
```

A fejlesztői felület http://localhost:4200 címen fut, /api kéréseit a proxy a localhost:5000 API-hoz irányítja. A Dockeres backend/frontend ugyanazokat a portokat ne foglalja közben.

## Repository és dokumentáció

- backend, frontend, database: alkalmazás és demóinicializálás.
- tests, scripts, tooling: ellenőrzések és helyi üzemeltetési parancsok.
- deploy: kind, Helm, GitOps és monitoring kívánt állapota.
- docs: [háttérfeldolgozó](docs/background-expiry.md), üzemeltetési leírások, [AI-audit](docs/devops-ai-audit.md), korábbi [szoftverdokumentáció](docs/software-documentation.md).
- evidence/day01–day08: kiválasztott, ellenőrizhető eredmények.
- .local, .secrets, evidence/ci: helyi állapot és munkafájlok, nem beadási anyagok.

A [tiszta reprodukció és titokellenőrzés](docs/reproduction.md) a vizsgálat pontos hatókörét és eredményeit is leírja.

A teljes repository és Git-history a beadás része. A rendszer egy főre méretezett helyi labor; a dokumentáció külön leírja az egypéldányos működés, a szintetikus mérés és a helyi mentés határait.
