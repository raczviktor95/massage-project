# Két helyi telepítési környezet és rollback

## Architektúra

Egy külön kind-klasztert használok, staging és production-like namespace-szel. Mindkét namespace-ben frontend Deployment, backend Deployment és MongoDB StatefulSet fut. A két adatbázis külön PVC-t és külön JWT-kulcsot kap.

```mermaid
flowchart LR
  S["localhost:18080"] --> SF["staging frontend"]
  SF --> SA["staging API"]
  SA --> SD["staging MongoDB"]
  SD --> SV["staging PVC"]
  P["localhost:18081"] --> PF["production-like frontend"]
  PF --> PA["production-like API"]
  PA --> PD["production-like MongoDB"]
  PD --> PV["production-like PVC"]
```

A portok a helyi gép 127.0.0.1 címére vannak kötve. A namespace-ek ugyanazon a kind-node-on futnak, közös klaszterhálózattal. A mostani elkülönítés erőforrás-, adatbázis- és alkalmazástoken-szintű. A teszt nem állít hálózati biztonsági határt a namespace-ek között.

A backend egy példányban fut, Recreate stratégiával. Így frissítéskor sem indul egyszerre két lejáratfeldolgozó. Ez rövid leállással jár. A frontend readiness az API és az adatbázis elérhetőségét is vizsgálja, liveness ellenőrzése a statikus oldalt kéri le. A MongoDB startup-próbája a pod saját hálózati címét használja, ezért az inicializálás ideiglenes, localhoston figyelő adatbázisát még nem tekinti kész szolgáltatásnak.

## Reprodukálás

Docker, Git, PowerShell 7 és x64 Windows vagy Linux szükséges. A parancsokat a repository gyökeréből futtatom. A helyi eszközök kind 0.33.0, kubectl 1.34.11 és Helm 4.3.0 verziók. A script hivatalos forrásból tölti le őket és SHA-256 ellenőrzést végez. A klaszter Kubernetes 1.34.11 node-image-ét digest rögzíti.

Friss munkapéldányban két ellenőrzött helyi kiadást készítek, majd telepítek:

```powershell
pwsh -File scripts/Build-LocalRelease.ps1 -Version lab-v1
pwsh -File scripts/Build-LocalRelease.ps1 -Version lab-v2
pwsh -File scripts/Initialize-Kubernetes.ps1
pwsh -File scripts/Deploy-Environment.ps1 -Environment staging -ReleaseManifest evidence/ci/local-release/lab-v1/release.json
pwsh -File scripts/Deploy-Environment.ps1 -Environment production-like -ReleaseManifest evidence/ci/local-release/lab-v1/release.json
pwsh -File scripts/Test-KubernetesDeployment.ps1 -BaselineManifest evidence/ci/local-release/lab-v1/release.json -CandidateManifest evidence/ci/local-release/lab-v2/release.json
```

A verzió a backend lefordított AssemblyInformationalVersion értékébe és az image OCI-címkéjébe is bekerül. A /release végpont a beépített verziót és a telepítési környezet nevét mutatja. Két külön verzió így akkor is külön azonosítható, ha ugyanazt a forrást fordítom le.

A telepítő az approved kiadási jegyzéket, a biztonsági kaput és a helyi image-ek tartalmi azonosságát is ellenőrzi. Ezután kind load segítségével a saját klaszterbe tölti az image-eket. Az imagePullPolicy Never beállítás helyi image-et követel meg. A namespace saját titka a .secrets/staging vagy .secrets/production-like mappában keletkezik, megőrződik a telepítések között, és Kubernetes Secretként kerül a podba.

A kind konfiguráció, a Helm-chart és a környezetenkénti values fájlok Gitben vannak. A Helm tartalmazza a telepítések előzményeit és a rollback célrevízióját. Ez a helyi infrastruktúra deklaratív leírása. A Gitből végzett automatikus egyeztetés az elkészült [GitOps-lépésben](gitops.md) található. Az Argo CD átvétele után a közvetlen Helm-telepítő megáll, és a kiadást Git-módosítással kezelem.

## Ellenőrzés és adatok

A teszt mindkét környezetben a masszőr API-ján vesz fel szabad időpontot, majd vendégként foglal. A két PVC kötetazonosítójának különböznie kell. A staging tokenje a production-like API-ban 401-et kap. A staging foglalásának lekérése a másik adatbázisból 404-et ad.

Ezután stagingbe telepíti az új, ellenőrzött kiadást. Ellenőrzi a /release válaszát és a pod tényleges image-azonosítójának változását. Production-like környezetben eközben az eredeti image marad.

A hibaútvonalban ugyanennek az új kiadásnak szándékosan rossz MongoDB-címet adok. A Helm-várakozás meghiúsul, a backend nem válik elérhetővé. A teszt finally blokkja visszaállítja a korábbi működő Helm-revíziót. A visszaállítás után az eredeti image-nek és ugyanannak a PVC-nek kell futnia. Mindkét korábban létrehozott foglalás minden vizsgált mezőjét újra lekéri és összehasonlítja.

A teszt demófoglalásai a helyi környezetben megmaradnak. A bizonyíték az evidence/day04 mappába kerül. A tényleges 2026. december 11-i próba a local-20261210-r3 alapkiadást és a local-20261211-r1 új kiadást használta. A teszt végén stagingben az új kiadás, production-like környezetben a visszaállított alapkiadás fut. A korábbi alapkiadás még nem tartalmazza a /release végpontot, a /readyz mindkét környezetben használható.

A teljes klaszter törlése a kind-node-on tárolt helyi adatokat is törli. A saját labor eltávolítása külön, név szerinti megerősítéssel történik:

```powershell
pwsh -File scripts/Remove-KubernetesLab.ps1 -Confirm massage-devops
```

A parancs a repository útvonalát, a Docker daemon azonosítóját és a node-konténer azonosítóját ellenőrzi. A PVC megőrzése frissítéskor és rollbackkor nem helyettesíti a külön biztonsági mentést és visszatöltési próbát.

Források: [kind útmutató](https://kind.sigs.k8s.io/docs/user/quick-start/), [Helm rollback](https://helm.sh/docs/helm/helm_rollback/), [Kubernetes tartós kötetek](https://kubernetes.io/docs/concepts/storage/persistent-volumes/).
