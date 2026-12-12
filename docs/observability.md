# Readiness-mérések, dashboard és helyreállítási riasztás

## Mit mérek?

A Prometheus 5 másodpercenként a blackbox exporter segítségével kéri le mindkét környezet frontend Service-ének /readyz végpontját. A frontend az API-hoz továbbítja a kérést, az API pedig MongoDB pinget végez. Csak a sikeres HTTP-válasz és a status: ready tartalom számít sikernek.

Ez szintetikus, klaszteren belüli mérés: a frontend, API és adatbázis közös útvonalát ellenőrzi. Nem méri a külső internetet, a böngésző működését vagy a valódi foglalási kérések arányát. A tényleges bejelentkezést és foglalást külön automatizált API-tesztek vizsgálják.

| SLI | Számítás | Helyi labor SLO-ja |
| --- | --- | --- |
| Rendelkezésre állás | Sikeres readiness-próbák aránya az elmúlt 30 percben | Legalább 99% |
| Gyors, sikeres próba | Sikeres és legfeljebb 500 ms-os próbák aránya az összes próbából, 30 perc alatt | Legalább 95% |

A PromQL-szabályok a rules.yml fájlban vannak. A gyors hiba is rossz mintának számít. Az indulás utáni első 30 percben az arányok a ténylegesen rendelkezésre álló rövidebb időszakból számolódnak. Ezek laborcélok, nem igazolt havi rendelkezésreállási vállalások. A dashboard az egyes próbakérések idejét mutatja; ez nem üzleti kérések p95 hisztogramja.

## Indítás és elérés

Előbb a Kubernetes- és GitOps-labort indítom el a hozzájuk tartozó leírás szerint. Ezután:

```powershell
pwsh -File scripts/Initialize-Monitoring.ps1
pwsh -File scripts/Start-MonitoringAccess.ps1
```

- Dashboard: http://localhost:13000/d/massage-readiness
- Prometheus: http://localhost:19090

A helyi porttovábbítás csak a 127.0.0.1 címre figyel. A Grafana anonim Viewer felhasználóval olvasható; módosítani nem lehet, belépés nem szükséges. Az adminjelszó külön, Gitből kizárt fájlban keletkezik. A dashboard és a Prometheus-adatforrás fájlból automatikusan betöltődik.

A Start-MonitoringAccess.ps1 megjegyzi a saját kubectl folyamatainak azonosítóját és indulási idejét a .local mappában. Újra futtatva megtartja a működő saját porttovábbítást. Ha a pod újraindult és a továbbítás megszakadt, újra futtatom a scriptet.

```powershell
# Csak a saját helyi elérést állítja le, a Kubernetes-podokat nem.
pwsh -File scripts/Stop-MonitoringAccess.ps1
```

## Deklaratív beállítások

A deploy/monitoring mappában van a Prometheus-konfiguráció, a szabályok és tesztjeik, a Grafana dashboard és a Kubernetes-leírás. A telepítő a saját klaszter tulajdonosi azonosítóit ellenőrzi. A monitoring külön namespace-ben fut, az alkalmazások adataihoz vagy JWT-kulcsához nem kap hozzáférést. A podok nem root felhasználóval futnak, és nem kapnak Kubernetes API-tokent.

A rögzített verziók Prometheus 3.17.0, blackbox exporter 0.30.0 és Grafana 13.4.0. Az images.lock.json digesttel rögzíti a letöltött upstream image-eket. Ezek eszközimage-ek; az alkalmazásimage-ek kiadási vizsgálata és SBOM-ja továbbra is a külön kiadási folyamat része. A monitoring telepítő promtool-lal ellenőrzi a konfigurációt és a szabályteszteket, mielőtt alkalmazza őket.

A Prometheus külön 2 GiB PVC-t használ, legfeljebb 7 nap / 1 GB mérési adattal. A pod újraindítása nem törli a mérési előzményeket. A kind-klaszter törlése ezt a helyi kötetet is elveszíti. A Grafana állapota újra létrehozható a Gitben tárolt provisioning fájlokból. Ez egy példányos labor, a monitoring frissítése alatt lehet mérési szünet.

A monitoringot jelenleg az Initialize-Monitoring.ps1 alkalmazza a Gitben tárolt leírásból. Az Argo CD a két alkalmazáskörnyezetet kezeli; a monitoringhoz még nincs külön Argo Application. Nem használok ugyanarra az erőforrásra két telepítési vezérlőt.

## Riasztás és hibaelhárítás

A MassageApiUnavailable riasztás akkor firing, ha legalább 20 másodpercig sikertelen a readiness-próba. A mérés, a Kubernetes readiness és a szabálykiértékelés miatt a teljes észlelési idő ennél hosszabb is lehet. A MassageMonitoringTargetMissing a próbamérő scrape-hibáját jelzi. A riasztás a Prometheus /alerts nézetében és a Grafana panelen látható; nincs külső email- vagy chatértesítés.

Hibánál a következőket ellenőrzöm:

```powershell
. ./tooling/LabTools.ps1
Invoke-LabKubectl -n staging get pods
Invoke-LabKubectl -n staging get events --sort-by=.metadata.creationTimestamp
Invoke-LabKubectl -n staging logs deployment/backend --timestamps --tail=100
Invoke-LabKubectl -n staging logs deployment/frontend --timestamps --tail=100
Invoke-LabKubectl -n staging logs database-0 --timestamps --tail=100
```

A backend alkalmazásnaplói és a frontend Nginx hozzáférési naplói stdout-ra kerülnek. A frontend readiness-kéréseinek időpontja és HTTP-státusza összeköthető a riasztással; a próbakérés idejét a metrika mutatja. Az API Microsoft.AspNetCore naplószintje Warning, ezért nem várok tőle Information szintű kérésnaplókat. A megőrzött tesztnapló kizárólag a frontend /readyz kéréseinek szűrt sorait tartalmazza; tokent vagy kérésbodyt nem mentek. Külön központi loggyűjtő jelenleg nincs, a Kubernetes naplómegőrzése korlátozott.

## Kipróbált kiesés és helyreállítás

```powershell
pwsh -File scripts/Test-Monitoring.ps1
```

A teszt először bejelentkezik a demófiókokkal, szabad időpontot hoz létre, majd foglal. A staging Application automatikus egyeztetését csak a hibapróba idejére szünetelteti, hogy a selfHeal ne tüntesse el azonnal a szándékos kiesést. Ezután a staging adatbázis StatefulSetjét 0 példányra állítja, a PVC-t megtartva.

Ellenőrzi a probe_success=0 értéket és a tényleges firing riasztást. Közben a production-like próba sikeres, és a próbamérő mindkét scrape-ja működik: a hibás alkalmazást nem téveszti össze hibás adatgyűjtéssel.

A finally blokk visszaállítja az adatbázist 1 példányra és az eredeti Argo automatikus vezérlést. A teszt megvárja a Synced / Healthy állapotot, a probe_success=1 értéket és az inactive riasztást. Utána a foglalás hét mezőjét és a PVC azonosítóját is ellenőrzi.

A próba után a readiness már lehet jó, miközben a 30 perces SLI még SLO alatt van. Ez helyes: a korábbi kiesés addig benne marad az ablakban. Az eredmény az evidence/day06 mappában található. A szabályok négy determinisztikus promtool tesztjét a CI új monitoring jobja is futtatja.

Források: [Prometheus alerting rules](https://prometheus.io/docs/prometheus/latest/configuration/alerting_rules/), [blackbox exporter](https://github.com/prometheus/blackbox_exporter), [Grafana provisioning](https://grafana.com/docs/grafana/latest/administration/provisioning/).
