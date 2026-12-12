# GitOps: a Gitben leírt állapot automatikus alkalmazása

## Mit állítottam be?

Az Argo CD Core a saját massage-devops kind-klaszteremben fut. A nyilvános GitHub-repository main ágából olvassa a deploy/chart mappát. A két Application külön values fájlt használ. A staging és a production-like így külön kiadást követhet.

```mermaid
flowchart LR
  G[GitHub: main / deploy/chart] --> A[Argo CD: egyeztetés]
  A --> S[staging]
  A --> P[production-like]
  L[Ellenőrzött helyi image-ek] --> K[kind node]
  K --> S
  K --> P
```

Az Argo CD a Helm-chartot rendereli, majd saját maga alkalmazza az erőforrásokat. A workloadokat ettől kezdve nem a Helm upgrade kezeli. A Deploy-Environment.ps1 ezért megáll, ha már létezik az adott Argo Application. A korábbi Helm-revíziók megmaradnak, de GitOps alatt visszaállításhoz Git-revertet használok.

A selfHeal javítja a kézzel létrehozott eltéréseket. A laborban 30 másodperces, legfeljebb 5 másodperc jitterrel kiegészített Git-lekérdezés van. A teljes telepítés ideje ezen felül a podok indulásától is függ. A prune kikapcsolt: egy Gitből kivett erőforrás nem törlődik automatikusan. Törlést külön ellenőrzés után végzek; a database és a PVC véletlen eltávolítását így kerülöm el.

Az AppProject csak ezt a repositoryt és a két alkalmazás-namespace-t engedi. Deployment, StatefulSet, Service és ConfigMap lehet az alkalmazásokban. Namespace-t, JWT Secretet vagy klaszterszintű objektumot az alkalmazás nem hozhat létre. Maga az Argo telepítő a hivatalos vezérlőhöz szükséges klaszterjogokat kapja a saját laborban. A Core telepítéshez nincs webes adminfelület vagy külső port.

## Indítás friss munkapéldányban

Docker, Git és PowerShell 7 szükséges. A labor eszközeit és node-image-ét a Kubernetes-leírás rögzíti. A telepítés a GitHub main ágát olvassa, ezért a helyi chart módosítását előbb commitolni és pusholni kell. Az inicializáló a még nem commitolt chartmódosítást elutasítja.

```powershell
# A Gitben kiválasztott két verziót egyszer készítem el és vizsgálom meg.
pwsh -File scripts/Build-LocalRelease.ps1 -Version local-20261210-r3
pwsh -File scripts/Build-LocalRelease.ps1 -Version local-20261211-r1
pwsh -File scripts/Initialize-Kubernetes.ps1
pwsh -File scripts/Initialize-GitOps.ps1 `
  -StagingManifest evidence/ci/local-release/local-20261211-r1/release.json `
  -ProductionManifest evidence/ci/local-release/local-20261210-r3/release.json
```

A verziónevek a values-staging.yaml és values-production-like.yaml aktuális imageVersion mezőjével egyezzenek. Már elkészített kiadást nem építek felül ugyanazzal a verzióval. A telepítő az approved jegyzékhez hasonlítja az image-ek azonosítóját, és csak utána tölti be őket kindba. A JWT-kulcsok helyi fájlban keletkeznek; nem kerülnek Gitbe vagy a bizonyítékokba. A nyilvános forráshoz az Argo CD-nek nem kell GitHub-token.

Az Argo CD verziója v3.6.6. A hivatalos core-install.yaml URL-jét és SHA-256 lenyomatát az install-lock.json rögzíti. Eltérő letöltést a telepítő nem alkalmaz.

## Új kiadás és visszaállítás

1. Új, egyedi verzióval futtatom a Build-LocalRelease.ps1 scriptet. Megnézem a teszteket, a biztonsági kaput és az approved jegyzéket.
2. A Prepare-Environment.ps1 segítségével betöltöm az ellenőrzött image-eket. Ez a script még nem telepít workloadot.
3. A staging values fájljában átírom az imageVersion mezőt, majd commit és push következik. Az Argo CD automatikusan alkalmazza a változást.
4. A staging ellenőrzése után külön commitban ugyanígy módosíthatom a production-like verzióját.
5. Visszaállításhoz revertálom a verzióváltó commitot és pusholok. Az Argo CD a korábbi Git-állapotot alkalmazza.

```powershell
pwsh -File scripts/Prepare-Environment.ps1 -Environment staging -ReleaseManifest evidence/ci/local-release/UJ-VERZIO/release.json
# Ezután a values fájl módosítása, ellenőrzése, commit és push.
```

A CI a forrást és az image-eket vizsgálja, registrybe nem publikál. A kiadás jóváhagyása és a helyi image-ek előkészítése kezelői lépés. A CD a Gitben megváltoztatott kívánt állapot alkalmazását és az eltérés javítását automatizálja. A rendszer nem állítja, hogy az Argo CD önállóan ellenőrzi a Trivy-jegyzéket, vagy megvárja az adott push GitHub CI-futását. Csak előzetesen ellenőrzött kiadást választok a values fájlban.

## Mit ellenőriztem?

A Test-GitOps.ps1 külön gitops-validation-* ágat készít egy elkülönített, .local alatti klónban. Ezen kizárólag a staging imageVersion mezője változik; a main munkapéldányát nem írja át. A tesztágon előbb az alapkiadás, majd az új kiadás, végül valódi Git-revert szerepel. A teszt a változásokat a GitHubra pusholja, ezért külön -PublishValidationBranch kapcsoló szükséges.

```powershell
pwsh -File scripts/Test-GitOps.ps1 `
  -BaselineManifest evidence/ci/local-release/local-20261210-r3/release.json `
  -CandidateManifest evidence/ci/local-release/local-20261211-r1/release.json `
  -PublishValidationBranch
```

A promóciónál és a revertnél nincs kézi sync vagy refresh: a vezérlő Git-lekérdezése fedezi fel az új commitot. A teszt ezután a frontend példányszámát kézzel 2-re állítja, és megvárja, hogy a selfHeal visszaállítsa 1-re. Stagingben előtte tényleges API-foglalás készül; az ellenőrzés hét mezőt hasonlít össze a verzióváltások után. A production-like image és PVC változatlan marad. A finally blokk a staging Application forrását visszaállítja mainre, és megvárja a Synced / Healthy állapotot. A tesztág Git-historyja megmarad bizonyítéknak.

Az eredmények az evidence/day05 mappában vannak. A PVC megtartása továbbra sem adatbázis-backup: külön mentési és visszatöltési próba is szükséges.

Források: [Argo CD Core](https://argo-cd.readthedocs.io/en/stable/operator-manual/core/), [automatikus sync és self-heal](https://argo-cd.readthedocs.io/en/stable/user-guide/auto_sync/), [Helm a GitOps folyamatban](https://argo-cd.readthedocs.io/en/stable/user-guide/helm/).
