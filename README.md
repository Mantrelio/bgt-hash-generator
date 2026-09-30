# Maišos generatorius

`SimpleHash` yra mokomasis C# algoritmas, kuris kintamo ilgio baitų seką paverčia 256 bitų maiša. Išvestis visada turi 64 mažuosius hex skaitmenis, įskaitant pradinius nulius.

## Paleidimas ir įvestis

Reikalingas .NET 10 SDK. Komandas vykdykite repozitorijos šakniniame kataloge.

```sh
dotnet build src/HashGenerator.csproj
dotnet run --project src -- --text "Labas, pasauli!"
dotnet run --project src -- --file "kelias/iki/failo.txt"
```

- `--text` argumentas koduojamas UTF-8 be BOM. Komandą paleidžiantis „Enter“ į maišą neįtraukiamas. Tarpai, raidžių registras ir argumente esančios eilučių pabaigos išsaugomi. Tekstas nenormalizuojamas.
- `--file` skaito tikslius failo turinio baitus, įskaitant BOM ir eilučių pabaigas. Tuščias tekstas ir tuščias failas yra tinkamos įvestys.
- Visas failas įkeliamas į atmintį. Dydį riboja laisva atmintis ir .NET baitų masyvo dydis. Teksto argumentą papildomai riboja komandų eilutės ilgis.
- Programa parodo įvesties režimą ir maišą. Dėl netinkamų argumentų ar neperskaitomo failo ji praneša klaidą ir grąžina kodą `1`.

## Algoritmas

Pradinės būsenos reikšmės yra pastovios, todėl tie patys baitai duoda tą pačią maišą. Kiekvienas įvesties baitas išplečiamas iki 64 bitų ir skirtingai pasukamas kiekvienai iš aštuonių būsenos dalių. Taip baitas tiesiogiai veikia visas dalis. Dviem baigiamaisiais raundais įmaišomas įvesties ilgis ir nulis, kad paskutinių baitų pokyčiai toliau sklistų po būseną.

```text
Maišyti(x, y):
    grąžinti (CiklinisPoslinkisKairėn64(x XOR y, 5) * 31) mod 2^64

Maiša(baitai):
    s = [1, 3, 5, 7, 9, 11, 13, 15]
    kiekvienai reikšmei b iš baitai || [BaitųSkaičius(baitai), 0]:
        žodis = ((b + 1) * 0x9E3779B97F4A7C15) mod 2^64
        ankstesnė = s[7]
        kiekvienam i nuo 0 iki 7:
            įvestis = CiklinisPoslinkisKairėn64(žodis, 7 * i)
            s[i] = Maišyti(s[i], ankstesnė XOR įvestis)
            ankstesnė = s[i]
    kiekvienam i nuo 0 iki 3:
        h[i] = (CiklinisPoslinkisKairėn64(s[i] XOR s[i + 4], 5) * 31 + s[i + 4]) mod (2^64 − 59)
    grąžinti Hex16(h[0]) || Hex16(h[1]) || Hex16(h[2]) || Hex16(h[3])
```

`Hex16` pateikia 16 hex skaitmenų su pradiniais nuliais, o `||` sujungia dalis. v0.1.1 (Git žyma `v0.11`, revizija `f7666b7`) išveda pirmąsias keturias būsenos dalis. Kuriant v0.2 su DI priimtas pasiūlymas suporuoti visas aštuonias dalis ir apskaičiuoti liekaną pagal pirminį modulį `2^64 − 59`. Galimos liekanos apima beveik visą 64 bitų žodžio reikšmių intervalą. Tarpinis daugybos ir sudėties rezultatas skaičiuojamas 128 bitų aritmetika, kad liekanos skaičiavime dalyvautų ir aukštesnieji bitai. Atnaujinus versiją, išsaugotas maišas palyginimui reikia perskaičiuoti.

## Eksperimentai ir rezultatai

Eksperimentuose tikrinamas programos veikimas, matuojama sparta ir tiriamos maišos savybės. Abiem versijoms naudoti tie patys testai, įvestys ir eksperimentų parametrai. [v0.1.1 duomenys](experiments/comparison/v0.1.1) · [v0.2 duomenys](experiments/comparison/v0.2)

### 1. Įvestys

Rinkinys apima ribinius įvesties dydžius ir atvejus, jautrius baitų tvarkai bei kodavimui. [27 įvesčių rinkinys](tests/fixtures/fixtures.zip)

- Tuščias failas ir vieno baito failai `a` bei `b` be eilutės pabaigos.
- 1 024, 4 096 ir 65 537 baitų atsitiktinio ASCII turinio failai. Kiekvienam failui paruoštos trys kopijos, kuriose pakeistas tik vienas baitas pradžioje, viduryje arba gale.
- Pasikartojantys šablonai, simbolių perstatymai, tarpai pradžioje bei pabaigoje ir to paties teksto variantai be eilutės pabaigos, su LF ir su CRLF.
- Lietuviškas UTF-8 tekstas. Įvestį `ąčęėįšųūž` sudaro 9 simboliai ir 18 baitų.

Abiejose versijose kiekvienas iš 27 failų davė skirtingą maišą. Maišos ir tikslūs įvesčių dydžiai išsaugoti CSV failuose. [v0.1.1 įvestys](experiments/comparison/v0.1.1/input-modes.csv) · [v0.2 įvestys](experiments/comparison/v0.2/input-modes.csv)

### 2. Išvesties formatas

256 bitų maiša turi tiksliai 64 mažuosius hex skaitmenis. Formatas patikrintas visiems rinkinio failams ir visoms 256 vieno baito įvestims. Pastarojoje patikroje bent viena maiša turi prasidėti nuliu, kad testas patikrintų, ar jis išsaugomas.

Teksto ir failo režimų maišos lygintos perduodant tuos pačius UTF-8 baitus, įskaitant tarpus ir eilučių pabaigas. Keturi 65 537 baitų failai tikrinti failo režimu dėl „Windows“ komandų eilutės ilgio ribos.

| Patikra | v0.1.1 | v0.2 |
| --- | ---: | ---: |
| Failų maišų formatas | 27/27 | 27/27 |
| Vieno baito įvesčių formatas ir pradinių nulių patikra | Praėjo | Praėjo |
| UTF-8 baitų sutapimas nuskaičius ir užkodavus iš naujo | 27/27 | 27/27 |
| Vienodos teksto ir failo maišos, kai sutampa įvesties baitai | 23/23 | 23/23 |

### 3. Determinizmas

Kiekvienos įvesties maiša perskaičiuota penkis kartus tame pačiame procese ir du kartus atskirai paleidus programą. Sekos A–B–A patikroje po pradinės įvesties A maišyta įvestis B, gauta prie A pridėjus baitą `0xFF`. Pakartotinė A maiša turi sutapti su pradine, kad būtų aptikta tarp kvietimų išliekanti būsena.

Visos trys patikros buvo sėkmingos visiems 27 failams. Kiekviena versija išlaikė 81 determinizmo testą. [v0.1.1 testų suvestinė](experiments/comparison/v0.1.1/correctness.csv) · [v0.2 testų suvestinė](experiments/comparison/v0.2/correctness.csv)

### 4. Sparta

Spartai matuoti naudojamos failo `konstitucija.txt` pradžios ištraukos nuo vienos eilutės iki viso failo. Kiekviena ištrauka paruošiama prieš matavimą. Po apšilimo `Stopwatch` matuoja penkias grupes po 10 000 maišų, įskaitant hex formatavimą. Failų skaitymas ir išvedimas į konsolę vyksta už matuojamo intervalo ribų.

Lentelėje pateiktas vidutinis vienos maišos laikas ir grupių vidurkių intervalas skliaustuose. [v0.1.1 matavimai](experiments/comparison/v0.1.1/effectiveness.csv) · [v0.2 matavimai](experiments/comparison/v0.2/effectiveness.csv)

| Eilutės | Baitai | v0.1.1, µs | v0.2, µs |
| ---: | ---: | ---: | ---: |
| 1 | 70 | 0,935 (0,839–1,100) | 0,933 (0,821–1,106) |
| 2 | 123 | 1,383 (1,349–1,411) | 1,343 (1,323–1,364) |
| 4 | 205 | 2,181 (2,164–2,202) | 2,126 (2,091–2,177) |
| 8 | 362 | 3,734 (3,700–3,769) | 3,682 (3,620–3,792) |
| 16 | 996 | 10,116 (9,953–10,406) | 9,817 (9,761–9,897) |
| 32 | 1 841 | 18,641 (18,335–19,175) | 17,998 (17,798–18,206) |
| 64 | 3 712 | 37,492 (36,917–38,359) | 36,340 (36,008–36,641) |
| 128 | 9 155 | 94,542 (90,855–96,845) | 91,588 (88,256–100,254) |
| 256 | 20 409 | 205,040 (202,772–206,637) | 201,880 (198,187–206,746) |
| 512 | 47 434 | 484,584 (471,869–496,352) | 463,989 (458,584–473,256) |
| 789 | 75 595 | 759,772 (751,767–765,359) | 731,993 (727,563–735,330) |

![Vidutinis vienos maišos laikas pagal įvesties dydį, abiejų ašių skalės logaritminės](experiments/comparison/effectiveness.png)

Laikas augo beveik tiesiškai. Nuo maždaug 1 000 baitų vienam baitui teko apie 10 ns. Trumpiausios įvesties apdorojimas truko apie 13 ns vienam baitui. Didesnį laiką gali paaiškinti pastovios kvietimo ir išvesties formatavimo sąnaudos. Šiame matavime v0.2 visą failą apdorojo 3,7 % greičiau.

### 5. Kolizijos

Kolizija įvyksta, kai dvi skirtingos įvestys duoda tą pačią maišą. Kiekvienam ilgiui sugeneruota po 100 000 skirtingų ASCII įvesčių porų. Maišos palygintos kiekvienos poros viduje ir visame to ilgio rinkinyje. Atskirai patikrinti šeši pasikartojantys arba perstatyti šablonai kiekvienam ilgiui.

| Ilgis, baitais | Skirtingos atsitiktinės įvestys vienai versijai | v0.1.1 porų kolizijos | v0.2 porų kolizijos |
| ---: | ---: | ---: | ---: |
| 10 | 200 000 | 0 / 100 000 | 0 / 100 000 |
| 100 | 200 000 | 0 / 100 000 | 0 / 100 000 |
| 500 | 200 000 | 0 / 100 000 | 0 / 100 000 |
| 1 000 | 200 000 | 0 / 100 000 | 0 / 100 000 |

Abiem versijoms kolizijų grupių nerasta nei visame atsitiktinių įvesčių rinkinyje pagal ilgį, nei tarp 24 struktūruotų įvesčių. Iš 200 000 skirtingų įvesčių susidaro apie 20 mlrd. galimų porų. Idealios 256 bitų maišos atveju tokio rinkinio tikėtinas kolizijų skaičius siekia apie `1,7 × 10^-67`, todėl toks rezultatas šioje imtyje yra įprastas. Rezultatai ([v0.1.1](experiments/comparison/v0.1.1/collisions.csv) · [v0.2](experiments/comparison/v0.2/collisions.csv)) ir kolizijų pavyzdžių failai ([v0.1.1](experiments/comparison/v0.1.1/collision-examples.csv) · [v0.2](experiments/comparison/v0.2/collision-examples.csv)).

### 6. Lavinos efektas

Lavinos efektas rodo, kiek pasikeičia maiša pakeitus nedidelę įvesties dalį. Kiekvienoje iš 100 000 porų vienas atsitiktinai parinktas ASCII simbolis pakeistas kitu tos pačios abėcėlės simboliu. Maišos dekoduotos prieš lyginant 256 bitų pozicijas. Atskirai palygintos 64 hex skaitmenų pozicijos. Lentelėje pateiktas skirtingų pozicijų procentinis vidurkis, o skliaustuose – mažiausia ir didžiausia reikšmės.

| Ilgis, baitais | Poros | v0.1.1 bitai, % | v0.2 bitai, % | v0.1.1 hex, % | v0.2 hex, % |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 10 | 25 000 | 50,030 (37,891–63,672) | 50,030 (38,672–61,719) | 93,765 (79,688–100,000) | 93,756 (79,688–100,000) |
| 100 | 25 000 | 50,059 (36,328–63,281) | 50,054 (38,672–61,328) | 93,763 (79,688–100,000) | 93,784 (78,125–100,000) |
| 500 | 25 000 | 49,981 (36,328–63,281) | 49,986 (37,500–62,500) | 93,736 (78,125–100,000) | 93,732 (79,688–100,000) |
| 1 000 | 25 000 | 49,960 (37,500–63,672) | 49,994 (37,500–63,281) | 93,740 (76,562–100,000) | 93,747 (79,688–100,000) |
| Iš viso | 100 000 | 50,008 (36,328–63,672) | 50,016 (37,500–63,281) | 93,751 (76,562–100,000) | 93,755 (78,125–100,000) |

![Bitų skirtumo histograma, porų skaičius logaritminėje skalėje](experiments/comparison/avalanche-histogram.png)

Abiejų versijų vidurkiai buvo arti orientacinių 50 % bitams ir 93,75 % hex skaitmenims. Dažniausiai v0.1.1 maišose skyrėsi 128 bitai (5 061 pora), o v0.2 – 129 bitai (4 884 poros). Rezultatai ([v0.1.1](experiments/comparison/v0.1.1/avalanche.csv) · [v0.2](experiments/comparison/v0.2/avalanche.csv)) ir histogramos dažniai ([v0.1.1](experiments/comparison/v0.1.1/avalanche-histogram.csv) · [v0.2](experiments/comparison/v0.2/avalanche-histogram.csv)).

### 7. Spėjimas ir vieša druska

Pirmavaizdis yra įvestis, duodanti žinomą tikslinę maišą. Ieškant pirmavaizdžio perrinktos visos keturių ASCII skaitmenų eilutės `0000`–`9999`. Paieška atlikta su `H(įvestis)` ir su `H(įvestis || druska)`. Antruoju atveju prie kiekvieno kandidato baitų prijungta ta pati vieša 16 baitų druska. Tikslinės maišos ir matavimai ([v0.1.1](experiments/comparison/v0.1.1/guessing.csv) · [v0.2](experiments/comparison/v0.2/guessing.csv)).

| Būdas | Bandymai vienai versijai | v0.1.1, ms | v0.2, ms | Sutapęs kandidatas |
| --- | ---: | ---: | ---: | --- |
| Be druskos | 10 000 | 10,301 | 13,886 | `7319` |
| Su vieša druska | 10 000 | 20,426 | 24,205 | `7319` |

Vienintelis sutapęs kandidatas šiame rinkinyje buvo `7319`. Jei tą pačią maišą duotų keli kandidatai, vien maišos jiems atskirti nepakaktų. Su vieša druska kandidatų skaičius liko toks pat, o vienai maišai apdorota 20 baitų vietoj 4. Vieša druska riboja iš anksto apskaičiuotų rezultatų panaudojimą. Be druskos vieną lentelę galima naudoti keliems taikiniams, o kiekvienai skirtingai druskai reikia atskiros lentelės.

Slaptas `k` bitų priedas `r` išplečia tiesioginės paieškos erdvę iki `10 000 × 2^k` porų. Atskleidus įvestį ir `r`, galima perskaičiuoti maišą ir patikrinti įsipareigojimą. Konstrukcijos slėpimo ir susiejimo savybes reikėtų pagrįsti atskirai. Darbo įrodyme ieškoma `nonce`, kurio maiša tenkina pasirinktą sąlygą.

### 8. Išvados ir versijų palyginimas

Abi versijos praėjo formato ir determinizmo patikras. v0.2 tiesiogiai panaudoja visas aštuonias būsenos dalis, tačiau matuotas lavinos efektas beveik nepakito ir abiejų versijų imtyse kolizijų nerasta. Šio matavimo metu v0.2 sutrumpino viso failo maišos skaičiavimą, o abi spėjimo paieškos su v0.2 truko ilgiau.

Geras vidutinis lavinos efektas gali slėpti nejautrumą konkrečiai įvesties pozicijai. Tokias įvestis tikslinga tikrinti poromis, kurios skiriasi toje pozicijoje. Blokų susiejimui ir Merkle įrodymams reikia pagrįsto atsparumo kolizijoms. Šie matavimai apibūdina tik išbandytą imtį. Spėjimo eksperimentas parodė, kad nedidelę pirmavaizdžių kandidatų aibę galima greitai perrinkti net ir naudojant viešą druską.

## Matavimų atkūrimas

v0.1.1 pakartokite naudodami žymą `v0.11` ir tą patį `tests/FormatTests.cs` kaip v0.2. v0.2 matuokite su čia aprašytu galutiniu maišymu. Abiem versijoms naudokite tuos pačius įvesties failo baitus ir testų rinkinį. Režimų patikrai perskaitykite kiekvieną trumpesnį testinį failą kaip UTF-8 tekstą, perduokite jį kaip vieną `--text` argumentą ir palyginkite maišą su `--file` išvestimi.

Matavimai atlikti su AMD Ryzen 5 5500, „Windows“ 10.0.26200 x64, .NET SDK 10.0.404 ir .NET 10.0.15, naudojant `Release` konfigūraciją. Kiekviename eksperimente pirmiausia matuota v0.1.1, tada v0.2.

| Eksperimentas | Atkūrimo sąlygos |
| --- | --- |
| Sparta | Kurso failo [konstitucija.txt](experiments/effectiveness/konstitucija.txt) pradžios ištraukos (1, 2, 4, 8, … eilutės) ir visas failas. Po apšilimo `Stopwatch` matuoja 5 grupes po 10 000 maišų su hex formatavimu, be failų I/O. Lentelės min. ir maks. yra grupių vidurkių kraštinės reikšmės. |
| Kolizijos | `System.Random(5)`, po 100 000 skirtingų įvesčių porų kiekvienam ilgiui. Struktūruotos įvestys sudarytos iš `a`, `b`, `ab`, `ba` pasikartojimų ir `a` bei `b` blokų abiem tvarkomis. |
| Lavinos efektas | `System.Random(6)`, po 25 000 porų kiekvienam ilgiui. Pakeičiamas vienas atsitiktinis simbolis. Prieš lyginant bitus, hex išvestis dekoduojama į baitus. |
| Spėjimas | 10 000 ASCII kandidatų. `System.Random(7)` duoda 16 viešos druskos baitų (`4b6304f69562e168ff4199ea1fb201b0`), prijungiamų prie kandidato baitų. `Stopwatch` matuoja kodavimą, maišos skaičiavimą ir palyginimą. |

Kolizijų ir lavinos eksperimentų ASCII abėcėlė yra `ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789`.

```sh
dotnet test tests/HashGenerator.Tests.csproj -c Release
dotnet run --project src -c Release -- --experiment effectiveness
dotnet run --project src -c Release -- --experiment collisions
dotnet run --project src -c Release -- --experiment avalanche
dotnet run --project src -c Release -- --experiment guessing
```

Eksperimentų komandos perrašo CSV failus įprastuose eksperimentų kataloguose. Palyginimo kopijos saugomos atskirai.

## DI naudojimas

„OpenAI Codex“ (GPT-6) padėjo rengti eksperimentus ir vienetinius testus, rašyti README bei tobulinti v0.2 maišos algoritmą.

Priimtas pasiūlymas įtraukti modulo operaciją, kad galutinei maišai būtų panaudotos visos būsenos dalys. Atsisakyta testų, susietų su vienos versijos maišos reikšmėmis, kad abi versijas būtų galima tikrinti vienodai. Pakeitimai įvertinti taikant tuos pačius testus ir eksperimentų sąlygas abiem versijoms.
