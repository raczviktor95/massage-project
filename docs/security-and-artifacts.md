# Image-ek, biztonsági kapu és titokkezelés

## Indítás

A helyi JWT-aláírókulcsot egyszer hozom létre, a repository gyökeréből:

```powershell
pwsh -File scripts/Initialize-LocalSecrets.ps1
docker compose up -d --build
```

A generátor 48 véletlen bájtból készít kulcsot a Gitből kizárt .secrets/jwt-signing-key fájlban. Meglévő kulcsot megőriz. A Compose ezt külön secretként csatolja a backendbe, a Jwt__SecretKeyFile beállítás pedig megadja az elérési útját. A kulcs nincs az appsettings fájlokban vagy az image-ben. A backend hiányzó vagy túl rövid kulccsal nem indul el.

Linuxon a titkok könyvtára 700-as jogosultságú. A külön csatolt fájl olvasható a konténer nem root felhasználójának. A fájl ettől még nem titkosított. A helyi demókörnyezethez készült, a későbbi telepítési környezet saját titkot igényel.

Helyi dotnet run előtt a gyökérből beállítom a fájl útvonalát:

```powershell
$env:Jwt__SecretKeyFile = (Resolve-Path .secrets/jwt-signing-key).Path
```

Kulcscsere után a korábbi JWT-tokenek érvénytelenné válnak. A kulcsot megőrzöm a szokásos újraindítások között.

## Mit frissítettem?

Az Angular 18-ról 22.3.3-ra váltottam, Node 24.15.0 és TypeScript 6 használatával. A buildhez npm ci telepít, a lockfájl alapján. Az Angular hivatalos migrációit futtattam, és megtartottam a Zone-alapú frissítést. Az Eager változáskövetés beállítása szükséges volt a korábbi, feliratkozásban mezőket frissítő komponensekhez.

A JWT Bearer csomag 8.0.34-re, a MongoDB-driver 3.14.1-re frissült. Az API Alpine-alapú image-ben, nem root felhasználóval fut. Az ICU és az időzónaadatok biztosítják a magyar nyelvi és Europe/Budapest időzóna-működést.

A MongoDB segédprogramjait a hivatalos mongo-tools 100.20.1 és gosu 1.19 kiadások rögzített forráscommitjaiból újrafordítom Go 1.27.3-mal. A mongo-tools hálózati könyvtárát v0.62.0-ra javítom. Az image-ben lévő külön js-yaml csomagot 3.15.2-re frissítem. A kiinduló, gyártói binárisok puszta apt-frissítése nem szüntette meg az összes találatot, ezért ezekre a célzott javításokra is szükség volt.

## Ellenőrzések

```powershell
pwsh -File scripts/Test-Dependencies.ps1
pwsh -File scripts/Test-ContainerImage.ps1 -Service backend -Image massage-backend:check
pwsh -File scripts/Build-LocalRelease.ps1 -Version local-example-1
```

A függőségi kapu npm és NuGet auditot futtat. A konténeres vizsgálat rögzített Trivy 0.77.0 scanner-image-et használ digest alapján. Az adatbázisa a futáskor frissül. A scanner hiánya vagy hibája sikertelen ellenőrzést jelent. A HIGH és CRITICAL találatok blokkolják a kiadást, figyelmen kívül hagyási lista nincs.

A JSON-jelentést és a CycloneDX SBOM-ot a helyi image azonosítójából állítom elő. A frontendhez külön, a lockfájlból készült forrás-SBOM is tartozik, mert az összeállított JavaScript csomagjait az image operációsrendszer-SBOM-ja önmagában nem sorolja fel. A forrás-SBOM mellett a lockfájl lenyomata és az image azonosítója is szerepel.

A helyi kiadási parancs közös verzióval készít három image-et, elmenti az azonosítóikat és a buildforrások SHA-256 lenyomatait. Egy már használt helyi verziót nem ír felül. Csak sikeres kapuk után készít használható compose.images.yml fájlt. A felülíró fájl az image-ek tartalmi azonosítóját használja.

A saját gépen készült kiadás indításának mintája:

```powershell
docker compose -f docker-compose.yml -f evidence/ci/local-release/local-example-1/compose.images.yml up -d --no-build
```

A CI külön dependency jobban és három image jobban is futtatja a vizsgálatokat. A jelentések GitHub Actions artifactként elérhetők. A választásom szerint az image-ek helyben maradnak. Másik gépre átvitelükhöz Docker save/load vagy egy később külön engedélyezett registry szükséges.

## Eredmények és bizonyítékok

A 2026. december 10-i kiinduló npm audit 87 találatot jelzett, köztük 6 kritikusat. A frissítés utáni npm és NuGet audit nullát jelzett. A kiinduló image-kapukban a backend 25, a frontend 3, az adatbázis 39 HIGH/CRITICAL találatot adott. A javítások után mindhárom image-ben nulla ilyen találat maradt.

A kiválasztott JSON-jelentések, SBOM-ok, kiadási jegyzék és helyreállítási eredmény az evidence/day03 mappában vannak. A teljes Trivy-cache és a JWT-kulcs nincs a bizonyítékok között. Az eredmény a vizsgált image-azonosítókra és a használt sérülékenységi adatbázisra vonatkozik. A későbbi buildeket és kiadásokat újra ellenőrizni kell.

Az AI a böngészőben egy ideiglenes Angular 22 frontenddel, a futó helyi demó-API ellen ellenőrizte a belépést, a kezeléstípus, nap és időpont kiválasztását, a masszőrválasztást és az összesítőt. Az ideiglenes idősávot és tesztkonténert eltakarította. A teljes új backenddel és adatbázissal a külön automatizált Compose-próba hozott létre és olvasott vissza foglalást.

Források: [Angular kompatibilitási táblázat](https://angular.dev/reference/versions), [Trivy image-vizsgálat](https://trivy.dev/docs/latest/target/container_image/), [Trivy SBOM](https://trivy.dev/docs/latest/supply-chain/sbom/).
