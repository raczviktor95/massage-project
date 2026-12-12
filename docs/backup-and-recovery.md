# Adatbázis-mentés és kipróbált visszatöltés

## Mit mentek?

A massage_project adatbázist mongodump --archive --gzip formában mentem. A dokumentumok mellett a gyűjtemények beállításai és az indexek is bekerülnek. A mentés a .local/backups mappában van, tehát a kind-klaszteren kívül, a saját gépemen marad. A Git kizárja ezt a mappát.

A mentés tartalmazhat jelszóhasheket és felhasználói adatokat, ezért magát az archívumot nem teszem a repositoryba. A beadási bizonyíték csak darabszámokat, SHA-256 lenyomatokat, időket és teszteredményeket tartalmaz. A JWT-kulcs nincs az adatbázismentésben; külön, a Gitből kizárt .secrets mappában marad.

## Konzisztencia

A labor önálló MongoDB-példányt használ, nem replica setet. Ezért nem állítom, hogy a futó írások közben készült dump több gyűjteményre kiterjedő pillanatkép lenne.

A mentőscript ideiglenesen szünetelteti az adott Argo Application automatikus egyeztetését, majd 0 példányra állítja a backendet. Ezzel az API és a benne futó lejáratfeldolgozó is leáll. Az adatbázis és a PVC közben megmarad. A laborban az alkalmazás az egyetlen író; a mentés közben nem indítok külön kézi adatbázis-módosítást.

A script a dump előtt és után összehasonlítja az összes gyűjtemény dokumentumszámát és adathashét, az indexeket és a gyűjteménybeállításokat. Eltérésnél a mentés nem kap verified jegyzéket. A finally blokk hiba esetén is megpróbálja visszaállítani a backendet és az eredeti Argo-beállítást. Ez rövid karbantartási szünettel jár.

## Mentés

A Kubernetes- és GitOps-laborból, a repository gyökeréből futtatom:

```powershell
pwsh -File scripts/Backup-Database.ps1 -Environment staging
```

A script egyedi nevű mappát készít; meglévő mentést nem ír felül. A mappában database.archive.gz és manifest.json van. A jegyzék tartalmazza az archívum SHA-256 lenyomatát, a forrás image-eket, a mentési időpontot és a gyűjtemények ellenőrzőadatait. A scriptek közvetlen, ugyanabban a PowerShellben történő meghívása a további lépésekhez egyszerűbb:

```powershell
$backup = & ./scripts/Backup-Database.ps1 -Environment staging
$restored = & ./scripts/Restore-Backup.ps1 -BackupDirectory $backup
$restored.namespace
```

A Restore-Backup.ps1 kizárólag új, recovery-* nevű namespace-be dolgozik. Az archívum lenyomatát még erőforrás-létrehozás előtt ellenőrzi. Nem fogad el meglévő céladatbázist, nem használ --drop kapcsolót, és nem ír a staging vagy production-like adatbázisába.

A cél külön, friss 2 GiB PVC-t kap. Ugyanazt a MongoDB-image-et használja, mint a mentés forrása; a futó image-azonosítót is összehasonlítja. A MongoDB-t a demóinicializáló belépési pont nélkül indítja, hogy a cél először tényleg üres legyen.

A visszatöltés után a teljes adatbázist ellenőrzi. A tooling/database-snapshot.js _id szerint rendezve járja be a dokumentumokat, és BSON-adattípusokat megőrző EJSON-ból számol SHA-256 lenyomatot. Az indexdefiníciókat név szerint rendezi; az összetett index kulcssorrendjét megtartja. A gyűjteménybeállításokat, például a validátort is összehasonlítja.

A külön visszatöltött környezet a kézi Restore-Backup futás után megmarad ellenőrzésre. Csak a saját, címkézett cél eltávolítása engedélyezett:

```powershell
. ./tooling/Backup.ps1
Remove-RecoveryNamespace $restored.namespace $restored.ownerId
```

Ez a külön helyreállítási másolatot és annak PVC-jét törli. Az eredeti adatbázist és a gépen tárolt mentést nem érinti.

## Automatizált helyreállítási próba

```powershell
pwsh -File scripts/Test-BackupRestore.ps1
```

A teszt:

1. A valódi staging API-n bejelentkezik a demófiókokkal, időpontot készít és foglal.
2. Ellenőrzött mentést készít a rövid írásszünet alatt.
3. Egy külön másolat egyetlen bájtját elrontja. A visszatöltőnek ezt még új namespace létrehozása előtt el kell utasítania.
4. A jó mentést új adatbázisba és új PVC-re tölti vissza, és összehasonlítja az összes gyűjteményt és indexet.
5. Külön API-példányt indít a visszaállított adatbázishoz. Csak ehhez az ideiglenes próbához átmásolja a staging JWT Secretet, anélkül, hogy kiírná.
6. A visszaállított API-ból lekéri a foglalást, és hét mezőjét összehasonlítja. Az eredeti foglalásnak is elérhetőnek kell maradnia.
7. A finally blokk leállítja a saját ideiglenes porttovábbítást, és tulajdonosi címke alapján eltávolítja a külön próbakörnyezetet.

A teljes gyűjtemény-összehasonlítás az API elindítása előtt történik. Ennek oka, hogy a meglévő demóinicializálás minden API-induláskor frissíti néhány demórekord UpdatedAt mezőjét. Az API indulása után a visszaállított foglalás működését és mezőit ellenőrzöm; nem állítom, hogy a demóseed miatt az egész adatbázis hash-e változatlan marad.

Az eredmény az evidence/day07 mappában található. Az archívum és a valódi titok nem kerül a bizonyítékok közé.

## Helyreállítási cél és korlátok

Kiadás előtt és a laboradatok fontos módosítása után készítek kézi mentést. Az RPO az utolsó sikeres mentés óta eltelt idő: az utána felvett adatok ebben a mentésben még nincsenek benne. Nincs folyamatos replikáció vagy automatikus napi mentési garancia.

A helyreállítási próba célja, hogy 5 percen belül új adatbázisból kiszolgálható legyen a mentett foglalás. A teszt a külön cél létrehozásától a sikeres API-lekérésig méri az időt. Ez a laborban mért helyreállítási idő, nem teljes éles rendszerre vállalt RTO. A forrás rövid mentési szünete külön szerepel a bizonyítékban.

A próba új, izolált célból történő kiszolgálást igazol; nem kapcsolja át automatikusan a működő weboldal forgalmát. Valós kiesésnél előbb ellenőrzöm a helyreállított adatokat és az image-eket, majd külön, ellenőrzött telepítési változtatással választok célt.

A mostani mentés helyi és nincs titkosítva. Klasztertörlés ellen véd, a teljes gép elvesztése ellen nem. Valós felhasználói adatokhoz külön hozzáférésvédett, titkosított és másik helyen tárolt mentés is kell. A GitOps és a PVC-megőrzés önmagában nem helyettesíti az adatbázismentést.

Források: [mongodump](https://www.mongodb.com/docs/database-tools/mongodump/), [mongorestore](https://www.mongodb.com/docs/database-tools/mongorestore/).
