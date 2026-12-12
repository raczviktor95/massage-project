# Lejárt foglalások háttérfeldolgozása

Ez a masszázsos alkalmazás érdemi kiegészítő feldolgozása: a vissza nem igazolt, lejárt foglalásokat automatikusan lemondja, és az időpontjukat újra foglalhatóvá teszi.

## Működés

Az ASP.NET Core alkalmazással együtt elindul az `AppointmentExpiryWorker`. Induláskor, majd alapértelmezés szerint 60 másodpercenként feldolgozási kört indít. Ehhez nem kell megnyitni a weboldalt vagy API-kérést küldeni. A korábbi, kérések közben futó lejáratfeldolgozást eltávolítottam.

Csak a `pending` állapotú foglalások járnak le, ha az `ExpiresAtUtc` időpontjuk már elmúlt. A visszaigazolt és a még le nem járt foglalások megmaradnak. A létrehozáskor használt 24 órás határidő nem változott. A határidő és a feldolgozás között alaphelyzetben legfeljebb körülbelül egy perc telhet el; nagyobb sor, leállás vagy adatbázishiba ezt növelheti.

A feldolgozás lépései:

1. Az aktuális státuszt és határidőt újra ellenőrizve lemondja a foglalást, és beállít egy belső `ExpiryReleasePending` jelölést.
2. A foglalás eredeti intervallumát felveszi a szabad időpontok közé. Az azonosítója a foglalás azonosítója, az írás pedig upsert, így az ismétlés ugyanazt a rekordot kezeli.
3. Törli a belső jelölést és a lejárati időt. A jelölés törléséig a foglalási ellenőrzés még foglaltnak tekinti az intervallumot.

Ha az írás hibázik, a jelölés megmarad az adatbázisban. A következő kör először ezeket a félkész felszabadításokat folytatja. A hibát naplózza, de a háttérfolyamat újra próbálkozik. Sikeres feldolgozáskor a felszabadítások számát naplózza, személyes adatot nem ír az új naplóüzenetbe.

A foglalás módosításai állapot- és időbélyeg-ellenőrzéssel írnak. Így egy közben lejárt vagy megváltozott rekordot nem írnak felül csendben; ütközéskor az API 409-et ad. Egy már lejárt foglalást a következő időzített kör előtt sem lehet visszaigazolni.

## Beállítás

Az alapértékek a kódban szerepelnek, ezért új konfiguráció nélkül is elindul:

```text
AppointmentExpiry__IntervalSeconds=60
AppointmentExpiry__BatchSize=100
```

Az intervallum 1–3600 másodperc, a kötegméret 1–500 lehet. A hibás érték miatt az alkalmazás indulása meghiúsul. Egy kör legfeljebb egy köteg félkész felszabadítást és egy köteg új lejáratot kezel.

## Automatizált ellenőrzés

Docker és .NET 8 vagy újabb SDK, valamint PowerShell szükséges. A repository gyökeréből:

```powershell
pwsh -File scripts/Test-AppointmentExpiry.ps1
```

A teszt külön MongoDB-konténert indít véletlen helyi porttal és véletlen nevű tesztadatbázist használ. A kész alkalmazás adatbázisához nem csatlakozik. A végén a saját tesztadatbázisát és konténerét eltakarítja. A tesztprogram hiba esetén nem nulla kilépési kódot ad; ezt a parancsot kell futtatni, nem a `dotnet test` parancsot.

A teszt ellenőrzi a pontos intervallum felszabadítását, az érintetlen foglalásokat, az ismételt hívásokat, az újrafoglalást, a határidő utáni és előtti visszaigazolást, valamint a félkész felszabadítás alatti módosítások tiltását. Valódi MongoDB-validációs hibát idéz elő, majd ellenőrzi az újrapróbálkozást. Az időzített háttérfolyamatot is elindítja, és HTTP-forgalom nélkül megvárja egy foglalás lejáratát.

A futtatás naplója és a vizsgált forrásfájlok SHA-256 lenyomata az `evidence/day01/appointment-expiry.log` és `appointment-expiry.json` fájlokba kerül.

## Döntések és korlátok

Egyelőre egy API-példány és egy háttérfeldolgozó a támogatott felállás. Az egy folyamaton belüli párhuzamos feldolgozásokat zárolás sorosítja. Ez nem elosztott zárolás: több API-példányra skálázás előtt a feldolgozó kijelölését vagy az adatbázis-tranzakciókat külön meg kell oldani és tesztelni. A két gyűjtemény módosítása jelenleg nem egy közös MongoDB-tranzakció.

Az integrációs tesztek a fenti lejárati folyamatot vizsgálják. Nem helyettesítik a teljes webes foglalási folyamat tesztjét, az adatbázismentés visszatöltését vagy a többpéldányos foglalás ütközéskezelésének vizsgálatát. A webes folyamatot a [Compose-próba](reproduction.md), a mentést a [visszatöltési próba](backup-and-recovery.md) egészíti ki; több API-példány továbbra sem támogatott.

Az ASP.NET Core beépített háttérszolgáltatását választottam, mert ehhez az egy rendszeres feladathoz nem szükséges új üzenetsor és külön feldolgozó alkalmazás. Az alapokat a [Microsoft háttérszolgáltatás-dokumentációja](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/host/hosted-services) és a [MongoDB atomikus írásokról szóló dokumentációja](https://www.mongodb.com/docs/manual/core/write-operations-atomicity/) alapján ellenőriztem.
