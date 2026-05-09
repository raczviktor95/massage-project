# AI-hasznalat es promptelemzes

## Osszefoglalo

A fejlesztes soran AI-t hasznaltam tervezeshez, hibakereseshez, backend es frontend kodreszletek kiegeszitesehez, valamint dokumentacios vazlatok osszerendezesehez. A tenyleges kodot a projektben ellenoriztem builddel es futtatassal, a generalt megoldasokat pedig a meglevo projektstrukturahoz igazitottam.

A kapcsolodo exportalt anyagok ebben a mappaban talalhatok:

- `conversation-log.md`
- `prompts.md`
- `prompts.json`
- `prompts-2026-05-06.md`
- `prompts-2026-05-06.json`

## Mely fazisokban segitett az AI

- **Kovetelmenyek ertelmezese:** a beadando reszeinek listazasa, hianyzo mappak es dokumentumok azonositasa.
- **Backend fejlesztes:** REST endpointok, jogosultsagi korlatok, service reteg es MongoDB kapcsolatok atnezese.
- **Frontend fejlesztes:** szerepkor alapu navigacio, urlapok, CRUD feluletek es hibauzenetek finomitasa.
- **Hibakereses:** route-utkozesek, 400/404 hibak, token/session kezeles es build hibak vizsgalata.
- **Dokumentacio:** README, szoftveres dokumentacio es beadando struktura osszeallitasa.

## Jol mukodo promptok

### 1. Konkret funkcio szerepkorrel

> Keszits masszor menuoldalt, ahol a masszor vagy admin masszazstipusokat tud letrehozni, modositani es torolni. A backend vegpontok legyenek JWT-vel vedve.

Miert mukodott jol: pontosan megadta a szerepkort, a CRUD feladatot es azt is, hogy backend es frontend oldalon is kell valtozas.

### 2. Hibajelenseg statuszkoddal

> A bemutatkozas mentese 404-et ad. Nezd meg, hogy route-utkozes vagy hianyzo masszor profil okozza-e, es javitsd ugy, hogy a bejelentkezett masszor sajat profilja stabilan lekerheto legyen.

Miert mukodott jol: tartalmazta a konkret hibakodot, a valoszinusitett okokat es az elvart stabil viselkedest.

### 3. Beadando szerinti audit

> Vesd ossze a projektet a beadando kovetelmenyeivel, es potold a hianyzo README, docs es prompts elemeket.

Miert mukodott jol: nem csak kodot kert, hanem a repository strukturajat is a beadando formai kovetelmenyeihez kototte.

## Kevesbe jol mukodo promptok

### 1. Tul altalanos keres

> Csinald meg a CRUD-ot.

Mi volt vele a gond: nem derult ki, melyik entitasra, melyik szerepkorre es milyen feluletre vonatkozik. Ilyenkor sok visszakerdezesre vagy utolagos javitasra volt szukseg.

### 2. Kontextus nelkuli hibajavitas

> Nem mukodik a mentes, javitsd.

Mi volt vele a gond: nem tartalmazott endpointot, komponensnevet, konzolhibat vagy HTTP statuszt, ezert a hiba keresese tobb idot vett igenybe.

### 3. Egy lepesben tul nagy atalakitas

> Alakitsd at az egesz appot, legyen szebb es teljes.

Mi volt vele a gond: tul nagy es homalyos cel volt. Jobban mukodott, amikor kisebb feladatokra bontottam: profil oldal, naptar, idosav modositas, admin cikk CRUD.

## Tanulsagok

A legjobb eredmenyt azok a promptok adtak, amelyek tartalmaztak:

- az erintett szerepkort,
- az erintett entitast vagy oldalt,
- a vart backend endpointot vagy GUI viselkedest,
- hiba eseten a statuszkodot vagy a pontos tunetet,
- azt, hogy a meglevo projektstrukturahoz kell illeszkedni.

Az AI hasznos gyorsito volt, de a vegso donteseket es ellenorzeseket a projekt kovetelmenyei, a build eredmenyek es a kezi atnezes alapjan vegeztem.
