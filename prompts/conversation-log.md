# Beszelgetesi naplo

Ez a dokumentum a massage-project fejlesztese kozben tortent beszelgetesek, keresek, hibajelentesek es megvalosult modositasok osszefoglalasa.

## Masszazstipusok kezelese

- Keres: keszuljon masszor menu, ahol a masszazs tipusait lehet torolni, modositani es ujat letrehozni.
- Megvalosult:
  - Uj masszor oldal: `/masseur/massage-types`.
  - A masszor tud uj masszazstipust letrehozni.
  - Meglevo tipust tud modositani.
  - Tipust tud torolni.
  - Aktiv/inaktiv allapot is kezelheto.
  - A navigacioba bekerult a `Masszazstipusok` menupont.
  - Backend oldalon a masszazstipusok letrehozasa/modositasa/torlese masszor vagy admin jogosultsaghoz lett kotve.

## Login jelszo megjelenitese

- Keres: login oldalon a jelszo mezonel legyen szem gomb, ami megjeleniti/elrejti a jelszot.
- Megvalosult:
  - A login komponens kapott `showPassword` allapotot.
  - A jelszo input tipusa valt `password` es `text` kozott.
  - Material iconos szem gomb kerult a mezobe.

## Idosavok modositasa es torlese

- Keres: az idosavokat lehessen modositani es torolni.
- Megvalosult:
  - Az idosav szolgaltatas kapott `update` es `delete` metodusokat.
  - Az idosav oldalon minden idosav mellett van `Modositas` es `Torles` gomb.
  - Modositasnal az idosav adatai betoltodnek az urlapba.
  - Az urlap szerkesztes kozben `Modositas mentese` allapotba valt.
  - Van `Megse` gomb.

## Masszor bemutatkozas

- Keres: a fooldalon legyen rovid leiras a masszorokrol, amit a masszorok tudnak modositani.
- Megvalosult:
  - A `Masseur` modell kapott `Description` mezot.
  - A foglalasi/fooldali masszor kartyakon megjelenik a bemutatkozas.
  - Letrejott masszor profil oldal: `/masseur/profile`.
  - A masszor sajat bemutatkozasat tudja szerkeszteni.
  - A navigacioba bekerult a `Bemutatkozas` menupont.

## Bemutatkozas endpoint hibak

- Hiba: bemutatkozas mentesenel 400-as hiba.
- Javitas:
  - A backend leiras frissito endpoint toleransabb lett ures vagy hianyos body eseten.

- Hiba: bemutatkozas mentesenel 404-es hiba.
- Feltetelezett ok:
  - A bejelentkezett userhez nem talalt masszor profilt.
- Javitasok:
  - A masszor profil keresese `UserId` vagy email alapjan tortenik.
  - Ha hianyzik a `UserId`, a backend automatikusan beallitja.
  - Ha nincs masszor profil, a backend minimalis profilt hoz letre.

- Hiba: a `/api/masseurs/me` endpoint 404-et adott.
- Ok:
  - Route-utkozes tortent a generikus `/api/masseurs/{id}` endpointtal.
- Vegleges irany:
  - Stabil endpointok:
    - `GET /api/masseurs/profile/current`
    - `PUT /api/masseurs/profile/current/description`
  - A frontend ezekre lett atallitva.

## Masszor naptar

- Keres: a masszor naptarat napokra kell bontani, magyar datumformazassal, idosorrendben.
- Megvalosult:
  - A foglalasok napokra csoportositva jelennek meg.
  - A nap cime magyar teljes datumformatum.
  - Napon belul idorendben jelennek meg az idopontok.
  - A kartyakon az ido `HH:mm - HH:mm` formatumban latszik.

- Keres: a masszor mozgathassa a foglalast olyan idopontra is, ami nem esik bele az idosavjaba.
- Megvalosult:
  - A backend `Move` logikajabol kikerult az idosavba illeszkedes ellenorzese.
  - Megmaradt ellenorzes:
    - csak jovobeli idopontra lehet mozgatni,
    - nem utkozhet masik aktiv foglalassal,
    - a masszor csak sajat foglalasat mozgathatja.

- Keres: az allapotok magyarul jelenjenek meg.
- Megvalosult allapotcimkek:
  - `pending` -> `Fuggoben`
  - `confirmed` -> `Elfogadva`
  - `cancelled` -> `Elutasitva`
  - `completed` -> `Teljesitve`

## Design es szinek

- Elso keres: a hatter legyen `#F4E1C0`, majd tobbszori pontositas utan csak a hatter maradt ilyen, a toolbar feher.
- Kesobb komplex design feladat jott: masszazshoz illo szinekre kellett atdolgozni az egesz feluletet.
- Megvalosult vegso irany:
  - meleg, spa hangulatu paletta,
  - bezses nagy hatter,
  - kremes kartyak,
  - tompa agyag keretek,
  - zsalya zold fo akcioszin,
  - barna, puha szovegszinek,
  - statusz chipek is ehhez igazodnak.

- Keres: az `assets/hatter.png` legyen az oldal hattere.
- Megvalosult:
  - A `frontend/src/assets/hatter.png` globalis oldalhatter lett.
  - `cover`, kozepre igazitott, fix hatter.
  - Finom kremes overlay kerult ra az olvashatosag miatt.

- Keres: a stepper stepjelzo hatterei is illeszkedjenek a temahoz.
- Megvalosult:
  - Aktiv/kesz step ikon: zsalya zold.
  - Inaktiv step ikon: tompa kremes/szurkes.
  - Osszekoto vonal: temas keretszin.

- Keres: stepper ugrasnal ne legyen kijelolve a step.
- Megvalosult:
  - A step header fokusz/selected hatterkiemelese el lett tavolitva.
  - Ripple hatas el lett tuntetve.
  - A step label nem ugrik ki eros kijeloleskent.

- Hiba: visszalepes utan pipa maradt, majd a vissza gomb sem mukodott es nem a masszorvalasztasnal indult.
- Ok:
  - A `[editable]="false"` tul sokat tiltott a stepper mukodesen.
  - A booking draft localStorage-bol visszatoltotte az elozo lepest.
- Javitas:
  - Az `[editable]="false"` kikerult.
  - Csak `[completed]="false"` maradt a pipak ellen.
  - A foglalasi oldal nyitaskor reseteli a draftot es mindig a masszorvalasztasnal indul.

## Fooldal

- Keres: kell egy Fooldal, ahova kijelentkezes utan es oldal meglatogatasakor kerul a vendeg vagy nem regisztralt felhasznalo.
- Megvalosult:
  - Uj publikus Fooldal komponens.
  - A `/` route a Fooldal.
  - Kijelentkezes utan a felhasznalo a Fooldalra kerul.
  - A logo a Fooldalra visz.
  - A navigacioba bekerult a `Fooldal` link.
  - Ismeretlen URL a Fooldalra iranyit.
  - A Fooldalon megjelennek:
    - rovid hero resz,
    - CTA a foglalashoz,
    - masszor bemutatkozasok,
    - nehany masszazstipus.

## Build es ellenorzesek

A modositasok utan rendszeresen futtatva volt:

```bash
npm run build
dotnet build
```

Tobb alkalommal a frontend build sikeres volt egy ismert, nem ehhez kapcsolodo Bootstrap selector warning mellett:

```text
1 rules skipped due to selector errors:
.form-floating>~label -> Did not expect successive traversals.
```

## Fontos erintett fajlok

- `frontend/src/app/features/home/*`
- `frontend/src/app/features/booking/*`
- `frontend/src/app/features/masseur/calendar/*`
- `frontend/src/app/features/masseur/availability/*`
- `frontend/src/app/features/masseur/massage-types/*`
- `frontend/src/app/features/masseur/profile/*`
- `frontend/src/app/features/auth/login/*`
- `frontend/src/app/app.routes.ts`
- `frontend/src/app/app.component.*`
- `frontend/src/styles.scss`
- `frontend/src/app/core/services/catalog.service.ts`
- `frontend/src/app/core/services/availability.service.ts`
- `frontend/src/app/core/services/appointment.service.ts`
- `backend/Controllers/MassageTypesController.cs`
- `backend/Controllers/AvailabilitiesController.cs`
- `backend/Controllers/AppointmentsController.cs`
- `backend/Controllers/MasseursController.cs`
- `backend/Models/Masseur.cs`
- `backend/Contracts/Masseurs/UpdateMasseurDescriptionRequest.cs`
- `backend/Data/SeedData.cs`
