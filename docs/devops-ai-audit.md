# DevOps AI-audit

## 2026. december 6. – Foglalások lejáratának háttérfeldolgozása

Az AI-t a meglévő kód átnézésére, a háttérfolyamat megírására, a tesztek elkészítésére és futtatására, valamint a dokumentálásra használtam. A kódot és az alábbi ellenőrzéseket az AI eszközökkel végezte el; ezeket nem állítom saját kézi futtatásnak.

| Javaslat / döntés | Elfogadás és ellenőrzés |
| --- | --- |
| A lejáratot külön, időzített háttérszolgáltatás kezelje. | Elfogadtam. A teszt HTTP-kérés nélkül elindítja a workert, és ellenőrzi a foglalás lemondását. |
| Félbeszakadt felszabadításnál maradjon tartós jelölés. | Elfogadtam. Valódi MongoDB-írási hibával megszakított feldolgozás után a következő kör sikeresen befejezi a műveletet. |
| Az újrapróbálkozás ugyanazt a szabad időpontot kezelje. | Elfogadtam. Ismételt futás, már megírt intervallum és újrafoglalás után sem keletkezik plusz időpont a tesztben. |
| A lejáró foglalás és a felhasználói módosítás ne írja felül egymást csendben. | Elfogadtam. A határidő utáni visszaigazolás és a félkész felszabadítás alatti módosítások ütközést adnak, a határidő előtti visszaigazolás működik. |

Az első tesztfuttatásban az AI által készített tesztadatok véletlenül ugyanarra az időpontra tettek egy visszaigazolt és egy lejáró foglalást. Az újrafoglalási ellenőrzés helyesen elbukott. A tesztadatokat külön időpontokra javította; az üzleti ellenőrzést nem kapcsolta ki.

Bizonyítékok: [futási napló](../evidence/day01/appointment-expiry.log), [eredmény és forráshashek](../evidence/day01/appointment-expiry.json). A [működési leírás](background-expiry.md) rögzíti az egypéldányos működés korlátját. A több API-példányos biztonságot vagy a teljes projekt minden beadási feltételének teljesülését ezekből a tesztekből nem állítom.

## 2026. december 6. – Foglalási unit tesztek

Az AI a két foglalási lekérdezés közös feltételét emelte ki és tesztelte xUnittal. A kilenc eset lefedi a pontos illeszkedést, a határokon túlnyúló kezelést és a másik masszőrhöz tartozó időpontot. Az AI futtatásában mind a kilenc teszt sikerült. A MongoDB-s integrációs ellenőrzést is újrafuttatta, így a módosított lekérdezést a tényleges adatbáziskezelővel is kipróbálta.

A jogosultsági unit tesztekhez az AI Moq segítségével helyettesítette az adatbázisréteget. Öt szerepkör- és tulajdonosesetet, valamint két elutasított törlést ellenőrzött. Az utóbbiaknál a teszt azt is vizsgálja, hogy csak olvasás történt. A teljes unit tesztcsomagban mind a 16 eset sikerült.

## 2026. december 6. – Compose és adatmegmaradás

Az AI készítette és futtatta a helyi Compose-próbát. A külön liveness és readiness végpontot az adatbázis leállításával ellenőrizte. Az első foglalási kísérlet HTTP 400-at adott, mert a teszt egyetlen masszázstípus-azonosító helyett listát küldött. A szkript javítása után új, üres volume-mal a vendég sikeresen foglalt. Az újraépítés után másik adatbázis-konténerből ugyanazt a foglalást olvasta vissza. A tényleges státuszkódok és azonosítók a [futási eredményben](../evidence/day01/compose-recovery.json) találhatók.

## 2026. december 6. – CI-pipeline

Az AI elkészítette a GitHub Actions workflow-t. A unit, MongoDB-integrációs és Compose-helyreállítási ellenőrzéseket külön job futtatja. A jobok feltöltik az eredményeket és hiba esetén sikertelennek jelzik a futást.

Az AI a 16 unit tesztet és a 10 MongoDB-s ellenőrzést sikeresen lefuttatta helyben. Az actionlint a workflow-t hibamentesnek találta. A Compose-próbát a CI-hez megadott eredménymappával is ellenőrizte. Ezek helyi ellenőrzések, a GitHub által futtatott pipeline eredménye a feltöltés után vizsgálható.

## 2026. december 7. – GitHubos CI ellenőrzés

Az első GitHub-futásban a unit és MongoDB-integrációs job sikerült. A Compose-jobban a Tee-Object relatív naplóútvonala a teszt ideiglenes munkamappájára oldódott fel. A workflow naplóútvonalát az AI a GITHUB_WORKSPACE alapján abszolút útvonalra javította. Az új futás eredményét külön ellenőrzöm.

A 25705264 commit push eseményére indult új futás mindhárom jobja sikeres lett a GitHub Ubuntu 24.04 runnerén. Mindhárom artifact feltöltődött. A futás URL-jét, a vizsgált commitot, a jobok eredményét és az artifactok lenyomatát az AI elmentette az evidence/day02/github-ci-success.json fájlba. A párhuzamos kézi futást az automatikus push-futás a workflow beállítása szerint megszakította.

## 2026. december 10. – Függőségek, image-ek és titokkezelés

Az AI az npm audit 87 találata alapján javasolta az Angular frissítését, amit engedélyeztem. Az új csomagfeloldás, az npm ci és a build után a böngészős próba észrevette, hogy az Angular 22 alapértelmezett változáskövetése miatt a feliratkozásból betöltött mezők nem jelennek meg. A hivatalos migrációk és a Zone-alapú működés beállítása után a kezeléstípusok és a foglalási összesítő is megjelentek.

Az AI frissítette a backend függőségeit, a futtató image-ek csomagjait és a scanner által jelzett MongoDB-segédprogramokat. A csomagok és image-ek eredményeit tényleges auditokkal és Trivy-vizsgálatokkal ellenőrizte. A kiadási kapu a kezdeti találatoknál valóban megbukott, a célzott javítások után mindhárom image átment. Nem vezetett be kivétellistát.

A JWT-kulcsot helyi generátor állítja elő. Az AI nem írta ki a kulcsot a beszélgetésbe, és a titokfájlt a Git kizárja. A külön secretet és a nem root API-t az új Compose-foglalási és helyreállítási próba ellenőrizte.

Az automatikus jóváhagyási ellenőrzés a GHCR-publikálást beállító workflow-írást elutasította, mert a konkrét cél még nem volt engedélyezve. A megerősítésnél csak vizsgálatot és helyi image-eket választottam. Az elkészült workflow ezt a választást követi.

A futtatásokat, a kódmódosításokat és a dokumentációt az AI készítette eszközökkel. A működés, a pontos verziók, a kiadási kapu és az ellenőrzések korlátai a security-and-artifacts.md fájlban szerepelnek.

## 2026. december 11. – Elkülönített telepítés és rollback

Az AI a külön kind-klasztert, a Helm-chartot és az automatizált telepítési próbát készítette el. Az infrastruktúrát a kind.yaml és a chart írja le. A helyi eszközök hivatalos letöltéseit ellenőrzőösszeggel ellenőrizte.

Az első node-image verzió nem volt publikálva. A kind hivatalos kiadási listája alapján digesttel rögzített Kubernetes 1.34.11-re és azonos verziójú kubectlre javította. A Helm 4 alapértelmezett server-side frissítése ütközött az API Recreate stratégiájával, mert megmaradt egy RollingUpdate-mező. A telepítő explicit client-side Helm-frissítést használ, ezt a sikeres frissítési és rollback-próba is ellenőrizte.

A teszt külön kötetet, tokeneket és foglalásokat igazol a két környezetben. Stagingben a beépített új verzió és a pod tényleges image-azonosítója is változik. A szándékosan hibás production-like adatbáziscím miatt a kiadás nem válik kész állapotúvá. A rollback az eredeti image-et és ugyanazt a kötetet állítja vissza, a foglalások pedig megmaradnak. A végleges bizonyítékok az evidence/day04 mappában találhatók.

A futtatásokat és módosításokat az AI végezte eszközökkel. A helyi klaszter és a namespace-ek működése a kubernetes-environments.md dokumentumban van leírva, a hálózati és adatmegőrzési korlátokkal együtt.

## 2026. december 12. – GitOps és automatikus helyreállítás

Az AI a meglévő Helm-chart elé Argo CD Core vezérlést készített. A nyilvános GitHub-repositoryt token nélkül olvassa. Az alkalmazásimage-ek továbbra is csak helyben készülnek és kerülnek a kind node-ra; registry-publikálás nincs. A hivatalos v3.6.6 telepítési fájl SHA-256 lenyomatát rögzítette, és telepítés előtt ellenőrizte.

A javaslatot működő klaszteren ellenőrizte: külön tesztágon az alapverziót új verzióra váltotta, majd valódi Git-reverttel visszaállította. A verzióváltásoknál nem adott kézi sync parancsot; megvárta az új Git-revízió automatikus alkalmazását. A frontend kézzel 2-re állított példányszámát a selfHeal visszavitte a Gitben megadott 1-re. A teszt API-foglalással és mezőnkénti összehasonlítással vizsgálta az adatmegőrzést. A production-like kiadást nem módosította.

A közvetlen Helm upgrade használatát GitOps alatt elutasítja a telepítő, mert két külön vezérlő egymás módosításait írná felül. A kiadás jóváhagyása és a helyi image-ek betöltése továbbra is kezelői lépés; nem állítom, hogy az Argo CD maga futtat biztonsági vizsgálatot vagy megvárja a GitHub CI-t. A döntések, az indítás és a korlátok a gitops.md fájlban, a futás bizonyítékai az evidence/day05 mappában találhatók. A módosításokat és futtatásokat az AI végezte eszközökkel.

## 2026. december 12. – Readiness-mérések és riasztás

Az AI a meglévő readiness végpont köré Prometheus, blackbox exporter és Grafana alapú mérést készített. A szintetikus próba a frontend, API és adatbázis közös útvonalát ellenőrzi. Nem állítom, hogy ezek valódi foglalási kérések metrikái. A hivatalos upstream image-eket digesttel rögzítette; az alkalmazásimage-ekhez és JWT-kulcsokhoz nem nyúlt.

A PromQL-javaslatokat négy promtool esettel ellenőrizte: egészséges gyors válasz, lassú siker, gyors hiba és scrape-hiba. A valós staging-adatbázis-kiesésnél a riasztás firing lett, helyreállítás után inactive. Közben a másik környezet működött, és a mérések gyűjtése sem állt le. A teszt foglalásának hét mezője és a PVC megmaradt. A finally blokk az Argo automatikus vezérlését is visszaállította.

A böngészőben ellenőrizte a dashboardot. Az ismételt porttovábbítás-indítás próbája hibát talált: a JSON-ból visszaolvasott időpontot a PowerShell dátummá alakította, ezért a szöveges összehasonlítás hibás volt. A javítás UTC időpontértékeket hasonlít össze. A saját folyamatok leállítását, újraindítását és ismételt indítását is ellenőrizte. A mérés határai, a naplózás és az újraindítás módja az observability.md fájlban, a bizonyítékok az evidence/day06 mappában szerepelnek. A munkát az AI végezte eszközökkel.

## 2026. december 12. – Ellenőrzött mentés és visszatöltés

Az AI mongodump/mongorestore alapú mentést és elkülönített visszatöltést készített. A futó írások melletti konzisztenciát nem tekintette bizonyítottnak, mert a labor MongoDB-je nem replica set. A javaslat ezért rövid API- és workerleállást, valamint dump előtti és utáni adat- és index-összehasonlítást használ. A finally blokk visszaállítja a GitOps-vezérlést és a forrás API-t.

A javaslatot valódi archívummal ellenőrizte. A visszatöltés új namespace-ben és új PVC-n történt, az eredeti adatbázis felülírása nélkül. Minden gyűjtemény dokumentumszáma, adattartalma, indexdefiníciója és beállítása egyezett. A külön API-példányból lekért foglalás hét mezője is megmaradt. Egy elrontott archívummásolatot a script még erőforrás-létrehozás előtt elutasított.

A teljes adatbázis-hash ellenőrzése az API indulása előtt történik, mert a meglévő demóseed induláskor módosít demóidőbélyegeket. A későbbi API-ellenőrzés konkrétan a mentett foglalásra vonatkozik. A bizonyíték csak hash-eket, darabszámokat és teszteredményt tartalmaz; adatarchívumot, JWT-kulcsot vagy tokent nem. A futtatásokat és módosításokat az AI végezte eszközökkel. A helyi tárolás, az RPO és a mért próbaidő korlátai a backup-and-recovery.md dokumentumban szerepelnek.

## 2026. december 12. – Tiszta reprodukció és beadási áttekintés

Az AI a kész DevOps-fájlokból külön Git-indexszel, helyi cache-ek és titkok nélküli forráspéldányt exportált. Az eredeti indexet és a három külön alkalmazásszerkesztést megőrizte. Ebből mind a 16 unit teszt, mind a tíz MongoDB-ellenőrzés, a friss volume-os HTTP-foglalás/helyreállítás és a függőségi kapu sikerült. A pontos forrásfa és hatókör az evidence/day08 eredményében szerepel; nem állítom, hogy új operációs rendszert vagy második kind-klasztert hozott létre.

A README indítási leírását a jelenlegi CI-hoz és titokkezeléshez igazította. A Compose-portok csak loopbacken érhetők el, a Mongo Express külön tools profilt kapott, a frontend a kész API után indul. A frontend readiness JSON-tartalmát az automatizált próba ténylegesen ellenőrizte. Az architektúrát, négy folyamatot és a helyi IaC-döntéseket külön dokumentálta.

A Gitleaks a kezdeti forrás- és historyvizsgálatban forráshasheket és egy pontos demóhash-t jelzett. A globális kivételre adott AI-javaslatot a pozitív kontroll elutasította: az teljes fájl kihagyását eredményezhette. A javítás szabályszintű, fájlhoz és sorformához kötött kivétel. Így a mesterséges kulcs ugyanabban a bizonyítékfájl-típusban továbbra is találat, a forrás és a history pedig nulla fennmaradó találatot adott. A generikus szabály és az alapdetektor többi szabálya megmaradt. A munkát és ellenőrzéseket az AI végezte eszközökkel.
