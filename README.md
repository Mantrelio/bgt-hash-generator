# Maišos generatorius

Mokomoji C# programa, skirta .NET 10. Savas `SimpleHash` algoritmas iš
kintamo ilgio baitų sekos apskaičiuoja 256 bitų maišą. Rezultatas pateikiamas
64 mažaisiais šešioliktainiais skaitmenimis, išsaugant pradinius nulius.

## Paleidimas

Reikalingas .NET 10 SDK. Projekto kataloge vykdykite:

```sh
dotnet build
dotnet run -- --text "Labas, pasauli!"
dotnet run -- --file "kelias/iki/failo.txt"
dotnet run
```

`--text` apdoroja pateiktą tekstą, `--file` – failo turinį. Be argumentų
prašoma ranka įvesti vieną eilutę. Pagalbai naudokite `--help` arba `-h`.
Pasirinkite vieną režimą; tekstą ir kelius su tarpais rašykite kabutėse.
Programa nurodo režimą (`Input mode`) ir išveda maišą (`Hash`). Netinkami
argumentai ar neperskaitomas failas sukelia klaidą; baigimo kodas yra `1`,
o sėkmės atveju – `0`.

## Įvesties taisyklės

- Tekstas koduojamas UTF-8 be BOM. Tarpai ir raidžių registras išsaugomi,
  tekstas nenormalizuojamas.
- Įvedant ranka, Enter sukurtas eilutės pabaigos skirtukas neįtraukiamas.
  Tuščia eilutė tinkama; EOF negavus eilutės laikoma klaida.
- Failas skaitomas kaip tiksli baitų seka, įskaitant BOM ir eilučių pabaigas.
  Tuščias failas tinkamas. Vienodi teksto ir failo baitai duoda vienodą maišą.
- Failai skaitomi 64 KiB dalimis, todėl viso failo atmintyje laikyti nereikia.
  Praktines ribas lemia failų sistema ir apdorojimo trukmė. Teksto dydį riboja
  atmintis, .NET ir komandų eilutės argumentų ilgio apribojimai.

## Algoritmas

Būseną sudaro keturi 64 bitų skaičiai, kurių pradinės reikšmės yra
`1`, `3`, `5` ir `7`. Kiekvienas baitas įmaišomas naudojant XOR, ciklinį
poslinkį į kairę per 5 bitus ir daugybą iš 31. Būsenos dalys atnaujinamos
paeiliui, todėl naudojamos jau atnaujintos ankstesnių dalių reikšmės.

```text
Maišyti(x, y):
    grąžinti (CiklinisPoslinkisKairėn64(x XOR y, 5) * 31) mod 2^64

Maiša(baitai):
    s0, s1, s2, s3 = 1, 3, 5, 7
    kiekvienam baitui b:
        s0 = Maišyti(s0, s3 XOR b)
        s1 = Maišyti(s1, s0)
        s2 = Maišyti(s2, s1)
        s3 = Maišyti(s3, s2)
    grąžinti Hex16(s0) || Hex16(s1) || Hex16(s2) || Hex16(s3)
```

`Hex16` – 16 šešioliktainių skaitmenų užrašas su pradiniais nuliais,
`||` – dalių sujungimas. Daugybos persipildymas leidžiamas (`unchecked`).
Keturi būsenos skaičiai sudaro 256 bitų rezultatą; nuoseklus maišymas skirtas
baito įtakai perduoti per visas dalis. Pastovios pradinės reikšmės užtikrina
determinizmą. Parametrai 5 ir 31 pasirinkti pradinei realizacijai, jų poveikį
reikia įvertinti eksperimentais.

## Eksperimentai ir rezultatai (v0.1)

Matavimai atlikti 2026-12-17. Šioje šakoje išsaugotas v0.1 maišos algoritmas;
eksperimentų infrastruktūra ir dokumentacija papildytos po pradinės žymos.
Git žymos `v0.1`, `v0.11` (v0.1.1) ir `v0.2` paliktos nepakeistos.

Pridėti tokie patys eksperimentai ir testai kaip v0.1.1. `SimpleHash.cs` nepakeistas.
Kad palyginimą veiktų ta pati vykdymo aplinka, projekto tikslas pakeistas iš .NET 8
į .NET 10; tai nėra pradinės .NET 8 realizacijos spartos matavimas.
Išsaugoti pradinis interaktyvus režimas ir failo skaitymas 64 KiB dalimis.
Eksperimentų kodas yra `ExperimentRunners/`, o duomenys – `experiments/`.

Duomenų kopijos: [v0.1 CSV](experiments/comparison/v0.1)

### 1–3. Įvestys, formatas ir determinizmas

[27 failų rinkinys](tests/fixtures/fixtures.zip) apima tuščią failą, vieno baito
įvestis, 1 024, 4 096 ir 65 537 baitų ASCII failus bei jų variantus su pakeistu
vienu baitu pradžioje, viduryje arba gale. Taip pat tikrinami pasikartojimai,
perstatymai, tarpai, LF, CRLF ir lietuviškas UTF-8 tekstas.

Formato testai tikrina 27 failus ir visas 256 vieno baito reikšmes, įskaitant
pradinių nulių išsaugojimą. UTF-8 baitų atkūrimas tikrinamas 27 failams.
Determinizmui kiekvienas failas maišomas penkis kartus, tikrinama A–B–A seka
ir du atskiri programos paleidimai. Visoms versijoms naudojamas tas pats
nuo konkrečių maišos reikšmių nepriklausantis testų kodas.

| Patikra | v0.1 |
| --- | --- |
| Formato ir UTF-8 testai | 55/55 |
| Determinizmo testai | 81/81 |
| Visi vienetiniai testai | 136/136 |
| Vienodos teksto ir failo maišos | 23/23 |
| Skirtingos 27 failų maišos | 27 |

Keturi 65 537 baitų failai tikrinti tik failo režimu dėl „Windows“ argumentų ilgio
ribos. Testų suvestinės yra `correctness.csv`, o tikslios įvestys, baitų dydžiai,
abiejų režimų maišos ir praleistos patikros – `input-modes.csv` kiekvienos versijos
palyginimo kataloge. Įvestį `ąčęėįšųūž` sudaro 9 simboliai ir 18 UTF-8 baitų.

### 4. Sparta

Matuotos tos pačios failo `konstitucija.txt` pradžios ištraukos. Po apšilimo
matuotos penkios grupės po 10 000 maišų, įskaitant hex formatavimą ir neįskaitant
failo skaitymo bei išvedimo. Lentelėje – vidutinis vienos maišos laikas ir
grupių vidurkių min.–maks. intervalas, µs. Visi grupių laikai – `effectiveness.csv`.

| Eilutės | Baitai | v0.1, µs |
| --- | --- | --- |
| 1 | 70 | 0,462 (0,383–0,637) |
| 2 | 123 | 0,630 (0,602–0,679) |
| 4 | 205 | 0,941 (0,930–0,974) |
| 8 | 362 | 1,654 (1,562–1,893) |
| 16 | 996 | 4,401 (4,186–4,580) |
| 32 | 1841 | 7,790 (7,548–8,183) |
| 64 | 3712 | 15,273 (15,080–15,636) |
| 128 | 9155 | 37,793 (37,346–38,117) |
| 256 | 20409 | 83,047 (82,824–83,328) |
| 512 | 47434 | 194,045 (193,309–195,521) |
| 789 | 75595 | 310,861 (308,531–313,701) |

![Maišos laikas pagal įvesties dydį; juostelės rodo grupių intervalą](experiments/comparison/effectiveness.png)

Laikas didėjant įvesčiai augo beveik tiesiškai. Tai vienos sesijos matavimas;
nedidelius skirtumus gali veikti JIT, matavimo tvarka ir sistemos apkrova.

### 5. Kolizijos

Kiekvienam ilgiui naudota po 100 000 skirtingų ASCII įvesčių porų. Tikrintos
kolizijos porų viduje ir tarp visų to ilgio įvesčių. Papildomai tikrinti šeši
šablonai kiekvienam ilgiui: `a`, `b`, `ab`, `ba` kartojimai ir `a` bei `b` blokai
abiem tvarkomis. Kiekvienai versijai naudotas tas pats `System.Random(5)`.

| Baitai | Atsitiktinės poros | v0.1: porų kolizijos / grupės |
| --- | --- | --- |
| 10 | 100000 | 0 / 0 |
| 100 | 100000 | 0 / 0 |
| 500 | 100000 | 0 / 0 |
| 1000 | 100000 | 0 / 0 |

Kiekvienam ilgiui buvo 200 000 skirtingų atsitiktinių įvesčių ir šešios
struktūruotos įvestys. Struktūruotų įvesčių kolizijų taip pat nerasta.
`collisions.csv` pateikia skaičius, o `collision-examples.csv` turi tik antraštę,
nes pavyzdžių nerasta. Nulis rastų kolizijų šioje imtyje neįrodo atsparumo kolizijoms.

### 6. Lavinos efektas

Kiekvienam ilgiui naudota po 25 000 porų (`System.Random(6)`). Vienas atsitiktinai
parinktas ASCII simbolis pakeistas kitu tos pačios abėcėlės simboliu. Bitai
lyginami dekodavus hex į baitus; hex skaitmenų pozicijos lyginamos atskirai.
Lentelėse – vidurkis ir min.–maks. intervalas procentais. Orientyrai yra 50 %
bitams ir 93,75 % hex skaitmenims. Visi duomenys – `avalanche.csv`.

**Bitų skirtumas, %.**

| Baitai | v0.1 |
| --- | --- |
| 10 | 45,895 (4,297–62,109) |
| 100 | 49,622 (8,203–64,062) |
| 500 | 49,938 (4,688–62,500) |
| 1000 | 49,970 (9,766–66,016) |
| all | 48,856 (4,297–66,016) |

**Hex skaitmenų skirtumas, %.**

| Baitai | v0.1 |
| --- | --- |
| 10 | 86,368 (15,625–100,000) |
| 100 | 93,039 (20,312–100,000) |
| 500 | 93,600 (17,188–100,000) |
| 1000 | 93,689 (23,438–100,000) |
| all | 91,674 (15,625–100,000) |

![Bitų skirtumo histograma; dažnių skalė ties nuliu tiesinė, aukščiau logaritminė](experiments/comparison/avalanche-histogram.png)

Dažniai išsaugoti `avalanche-histogram.csv`. Bendras vidurkis gali paslėpti silpną
maišymą konkrečiose įvesties pozicijose, todėl svarbios ir mažiausios reikšmės.

### 7. Spėjimas ir vieša druska

Perrinkti visi 10 000 ASCII kandidatų `0000`–`9999`, ieškant `7319` maišos.
Su druska maišoma `kandidatas || druska`. Vieša 16 baitų druska iš
`System.Random(7)` yra `4b6304f69562e168ff4199ea1fb201b0`.
Laikas apima kodavimą, maišymą ir palyginimą. Tikslinės maišos – `guessing.csv`.

| Būdas | Bandymai | v0.1, ms |
| --- | --- | --- |
| Be druskos | 10 000 | 6,190 |
| Su vieša druska | 10 000 | 11,186 |

Visais atvejais vienintelis sutapęs kandidatas buvo `7319`. Vieša druska
nepadidino kandidatų skaičiaus, tik vienos maišos įvestį nuo 4 iki 20 baitų.
Ji riboja iš anksto apskaičiuotų lentelių pakartotinį naudojimą skirtingoms
druskoms. Slaptas `k` bitų priedas tiesioginės paieškos erdvę padidintų iki
`10 000 × 2^k` porų; šiame eksperimente jis netirtas. Tai duotos maišos
pirmavaizdžio paieška, o darbo įrodyme būtų ieškoma `nonce`, tenkinančio sąlygą.

### 8. Pakeitimai ir išvados

v0.1 yra pradinė keturių 64 bitų būsenos dalių realizacija. Įvesties baitas
tiesiogiai įmaišomas tik į pirmąją dalį, likusios jį gauna per atnaujintą
ankstesnę dalį. Papildomų baigiamųjų raundų nėra. Ypač trumpoms įvestims
užfiksuotas silpnesnis lavinos efektas: 10 baitų porų bitų vidurkis 45,895 %,
o minimumas – 4,297 %. Bendras 48,856 % vidurkis šį trūkumą iš dalies paslepia.
Šie rezultatai yra pagrindas v0.1.1 patobulinimams vertinti.

Šie eksperimentai apibūdina tik išbandytą imtį. Blokų susiejimui, Merkle
įrodymams ar įsipareigojimo slėpimo bei susiejimo savybėms reikėtų atskiro
atsparumo pagrindimo. Mažą kandidatų aibę galima greitai perrinkti ir su druska.

## DI naudojimas

„OpenAI Codex“ padėjo rašyti eksperimentų kodą ir README dokumentaciją,
įskaitant eksperimentų metodikos, išmatuotų rezultatų ir išvadų aprašymą.

## Matavimų atkūrimas

Aplinka: AMD Ryzen 5 5500, „Windows“ 10.0.26300 x64, .NET SDK 10.0.404,
.NET 10.0.15, `Release`. Versijos matuotos paeiliui v0.1, v0.1.1, v0.2;
toje pačioje mašinoje eksperimentai vienu metu nevykdyti. Dėl Git pakeistų
eilučių pabaigų v0.1.1 sparta pakartotinai pamatuota su tais pačiais LF baitais.
`.gitattributes` išsaugo benchmarko failo baitus klonuojant.

Benchmarko failo SHA-256:
`ccd6bc7bf8bf3da26fc2a75a90360fea8f18b4770470fe5c298e64a1a4d7a633`.
Kiekvienam atsitiktiniam eksperimentui kuriamas naujas `System.Random`.
Kolizijų ir lavinos abėcėlė: `ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789`.
Spėjimo paieška yra vienkartinis matavimas be atskiro apšilimo, todėl jos
laikas jautresnis JIT ir jo negalima laikyti stabilios spartos įverčiu.

Visus testus, režimų patikras ir keturis eksperimentus pakartoja Python 3
skriptas (tik standartinė biblioteka):

```sh
python scripts/run-experiments.py v0.1
```

Jis perrašo šios versijos CSV ir jos kopijas `experiments/comparison/v0.1/`.
Ankstesnių versijų palyginimo kopijos paliekamos. Jas atnaujinant reikia iš
atitinkamos šakos perkelti naują tos versijos katalogą, nemaišant sesijų.
Atskiras komandas vykdykite repozitorijos šaknyje:

```sh
dotnet test tests/HashGenerator.Tests.csproj -c Release
dotnet run --project . -c Release -- --experiment effectiveness
dotnet run --project . -c Release -- --experiment collisions
dotnet run --project . -c Release -- --experiment avalanche
dotnet run --project . -c Release -- --experiment guessing
```

Grafikams atkurti iš CSV reikia tik papildomo Python paketo `matplotlib`:

```sh
python -m pip install matplotlib
python scripts/plot-results.py
```
