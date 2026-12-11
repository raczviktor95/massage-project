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
