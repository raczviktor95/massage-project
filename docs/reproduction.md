# Tiszta forráspéldány és végső reprodukció

```powershell
pwsh -File scripts/Test-CleanCheckout.ps1
```

A script a Gitben tárolt alapállapotból és a kész DevOps-fájlokból külön indexben állít össze egy forrásfát. Az eredeti Git-indexet nem módosítja. A külön frontend- és AdminMasseurService-szerkesztések munkapéldánybeli változásait nem veszi át; ezekből a Gitben lévő verziót használja. Az elkészült fákat Git tree-azonosító rögzíti.

A forrást új könyvtárba exportálja. Induláskor nem lehet benne node_modules, dist, .angular, bin, obj, .secrets vagy .local. Egy külön helyi Git-index lehetővé teszi, hogy a meglévő tesztscriptek pontosan a tiszta fájlokat sorolják fel.

Ezután 16 unit tesztet, a valódi MongoDB tíz integrációs ellenőrzését, az izolált Compose-próbát és a függőségi auditot futtatja. A Compose-próba friss volume-ból indul, a frontend proxyján keresztül foglal, kiesést és helyreállítást vizsgál, majd újralétrehozott konténerekből olvassa vissza a foglalást. A frontend /readyz válaszának JSON-tartalmát is ellenőrzi.

A 2026. december 12-i próba sikerült. A foglalás azonosítója és hét mezője megmaradt, az API liveness 200-at, az adatbázis-kiesés alatti readiness 503-at, helyreállás után 200-at adott. Az npm audit minden súlyosságnál nulla találatot jelzett; a NuGet kapu is sikeres volt. A script a saját Compose-erőforrásait eltakarította.

A tiszta forrás nem jelent új operációs rendszert vagy üres Docker-cache-t. A telepített Docker, PowerShell, .NET és a letöltési/buildcache újra használható. A bizonyíték az alkalmazás friss forrásmásolatból és üres adatbázisból történő indítására vonatkozik. A teljes kind/GitOps-laborra külön bootstrap- és működési bizonyítékok vannak; ez a script nem hoz létre egy második Kubernetes-klasztert.

Az eredmények az evidence/day08 mappában vannak. A clean-reproduction.json tartalmazza az alapcommitot, a vizsgált forrásfa azonosítóját, az eszközverziókat és a pontos hatókört. A végleges dokumentáció vagy további ellenőrzőscript későbbi módosítása nem írja át visszamenőleg ezt az eredményt.

## Titokellenőrzés

```powershell
# Az összes helyben elérhető Git-history vizsgálata.
pwsh -File scripts/Test-RepositorySecrets.ps1
```

A scanner Gitleaks 8.30.1, a Windows/Linux csomagok hivatalos SHA-256 lenyomatát a tooling/gitleaks-lock.json rögzíti. A CI teljes historyt tölt le, és ugyanezt a scriptet futtatja. Külön -Directory kapcsolóval egy tiszta forráskönyvtár is ellenőrizhető.

Az alapdetektor először 36 forrásfájlbeli és 34 historybeli találatot adott. Ezek forrásfájlok SHA-256 lenyomatai, illetve a közzétett szintetikus demóvendég pontos jelszóhashe voltak. Nem tiltottam le a generikus API-kulcs szabályt, és nem hagytam ki teljes bizonyítékfájlokat. A .gitleaks.toml kizárólag a meghatározott fájlok meghatározott hash-soraira és az egyetlen pontos demóhashre ad szabályszintű kivételt.

A globális kivétel első változatát elvetettem: a pozitív kontroll megmutatta, hogy az egész érintett fájlt kihagyhatta. A szabályszintű megoldásnál a véletlen, ki nem adott tesztkulcs ugyanilyen nevű bizonyítékfájlban továbbra is megbukik. Minden titokellenőrzés futtatja ezt a pozitív kontrollt.

A javított konfigurációval a tiszta forrás és a Git-history vizsgálata is nulla fennmaradó találatot adott. Ez az eszköz szabályai szerinti eredmény, nem matematikai garancia minden lehetséges titok felismerésére. A nyers helyi jelentés maszkolt, és .local alatt marad; a beadási összefoglaló csak darabszámot és helyadatot tartalmaz.

Forrás: [Gitleaks konfiguráció és szabályszintű kivételek](https://github.com/gitleaks/gitleaks#configuration).
