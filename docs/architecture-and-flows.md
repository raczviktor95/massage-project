# Rendszer, felhasználói folyamatok és döntések

## Mire való a rendszer?

A vendég masszázst és szabad időpontot választ, majd foglal. A masszőr kezeli az idősávokat és a foglalásokat. Az admin a szolgáltatás alapadatait tartja karban. A vissza nem igazolt foglalásokat háttérfeldolgozó mondja le, és a felszabadult intervallum újra foglalható lesz.

```mermaid
flowchart LR
  V[Vendég / masszőr / admin] --> F[Angular webfelület / Nginx]
  F --> A[ASP.NET Core API / JWT és szerepkörök]
  A --> M[(MongoDB / tartós kötet)]
  W[AppointmentExpiryWorker / időzített feldolgozás] --> M
  A --- W
  G[GitHub / chart és környezeti values] --> C[Argo CD]
  C --> K[staging és production-like]
  P[Prometheus / blackbox] --> F
  P --> D[Grafana / SLI és riasztás]
```

A helyi Compose a gyors indításhoz és a CI foglalási próbájához kell. A külön kind-klaszterben staging és production-like namespace fut. Ezek külön adatbázist, PVC-t és JWT-kulcsot kapnak. A monitoring egy harmadik namespace-ben van. A névterek elkülönítik az erőforrásokat és az alkalmazásadatokat; ebben a laborban nem jelentenek hálózati biztonsági határt.

## 1. folyamat: a masszőr szabad időpontot hirdet

1. A masszőr bejelentkezik a /api/auth/login végponton.
2. Lekéri a saját kezeléstípusait: GET /api/massage-types/mine.
3. A POST /api/availability kéréssel létrehoz egy jövőbeli idősávot.
4. A rendszer a masszőrhöz rendeli, ellenőrzi az időintervallumot, majd MongoDB-ben tárolja.

A vendég nem kap masszőri jogosultságot. A szerepkör- és hozzáférési szabályokat a unit tesztek is vizsgálják. A teljes időpontlétrehozást a Compose-próba valódi bejelentkezéssel végzi.

## 2. folyamat: a vendég foglal

1. A vendég regisztrál vagy bejelentkezik, kezelést és megfelelő hosszúságú szabad időpontot választ.
2. POST /api/appointments kérést küld a frontend proxyján keresztül.
3. Az API ellenőrzi a jogosultságot, a kezelés időtartamát és a szabad intervallumot.
4. A pending foglalás MongoDB-be kerül, a felület pedig vissza tudja olvasni.
5. A masszőr visszaigazolhatja a foglalást. A határidő után megváltozott rekordot az állapotellenőrzés nem engedi csendben felülírni.

Az automatizált Compose-próba ezt üres adatbázissal, HTTP-n keresztül végzi el. Újralétrehozza a konténereket a megőrzött volume-mal, újra bejelentkezik, és összehasonlítja a foglalás hét mezőjét.

## 3. folyamat: lejárat, félbeszakadás és újrapróbálkozás

A vissza nem igazolt foglalás a létrehozástól számított 24 óra után jár le. A külön háttérszolgáltatás HTTP-kérés nélkül is dolgozik. Lemondja a pending foglalást, tartós ExpiryReleasePending jelölést ír, upserttel visszaadja a szabad intervallumot, majd törli a jelölést.

Ha a felszabadítás közben adatbázishiba történik, a jelölés megmarad. Az intervallum addig nem válik kettősen foglalhatóvá. A következő feldolgozási kör folytatja a műveletet. A felszabadított intervallum azonosítója a foglalásé, ezért az ismétlés nem készít újabb szabad rekordot.

Ezt a MongoDB-s integrációs teszt valódi validációs hibával és újrapróbálkozással ellenőrzi. Az időzített worker tesztje HTTP-forgalom nélkül várja meg a feldolgozást. Részletek: [háttérfeldolgozás](background-expiry.md).

## 4. folyamat: üzemeltetési hiba és helyreállítás

Adatbázis-kiesésnél a liveness még jelezheti, hogy az API-folyamat él, a readiness viszont hibás. A readiness-próbák alapján a Prometheus riaszt. A működés helyreállása után a readiness újra sikeres, a riasztás megszűnik, a foglalás pedig megmarad.

Verzióhiba esetén Git-reverttel visszaállítható a korábbi kívánt állapot. Adatvesztési helyzetre külön mongodump-mentés és új PVC-re történő visszatöltési próba van. A visszaállított adatbázist külön API-val is ellenőrzöm. Ezek külön esetek: a verzió-rollback nem adatbázis-backup.

## Fontos döntések

| Döntés | Indok és következmény |
| --- | --- |
| Meglévő Angular + ASP.NET Core alkalmazás | A foglalási rendszer már ad valódi felhasználói folyamatokat; a DevOps-folyamatot ehhez építettem. |
| MongoDB tartós kötetben | Illeszkedik a meglévő adattárolási modellhez. A konténer cseréjét a volume/PVC átvészeli; a gép elvesztését önmagában nem. |
| Beépített háttérszolgáltatás | Egy rendszeres lejárati feladathoz nem kell külön üzenetsor és feldolgozó alkalmazás. |
| Egy API-példány, Recreate telepítés | A worker nem használ elosztott zárolást. Verzióváltáskor nincs két párhuzamos feldolgozó; rövid leállást vállalok. |
| Helyi, ellenőrzött image-ek | A választásom szerint nincs registry-publikálás. A jóváhagyott image-eket azonosító-ellenőrzés után töltöm kindba. |
| Helm és Argo CD | A kívánt állapot Gitben van. A két környezet külön values fájlt kap, a selfHeal pedig javítja a kézi eltérést. |
| Kind-konfiguráció és Kubernetes-leírások mint helyi IaC | A node-verzió, portok, hálózat, erőforrások és tárolóigény fájlban szerepelnek. Nincsenek külön felhő-erőforrások, amelyekhez OpenTofu-provider kellene. |
| Konfigurációkezelés ConfigMap + checksum | A megváltozott konfiguráció új podot indít. A JWT és a Grafana adminjelszava ettől külön Secret. |
| Szintetikus readiness-mérés | Az API–adatbázis útvonal hibája terhelés nélkül is észlelhető. Nem helyettesíti a valódi foglalási kérések metrikáit vagy a böngészőtesztet. |
| Rövid írásszünet a mentéshez | A standalone MongoDB-ben nincs replica set oplog. Az API és worker szüneteltetése után ellenőrizhető, stabil mentés készül. |

A kind létrehozását és a konfigurációk alkalmazását PowerShell-scriptek végzik. A node-konfiguráció nem helyben módosuló felhő-infrastruktúra: változtatásához új klaszter kellhet, előtte mentéssel. A tulajdonosi ellenőrzés megakadályozza, hogy másik munkapéldány véletlenül a meglévő laborra írjon.

A labor nem magas rendelkezésre állású éles rendszer. Nincs több node, elosztott worker-zár, központi logtároló vagy külső riasztásküldés. Az elvárt képességeket a repositoryban megadott, egy főre méretezett helyi folyamatokkal és konkrét tesztekkel igazolom.
