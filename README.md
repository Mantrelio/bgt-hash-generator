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
    grąžinti Hex16(s[0]) || Hex16(s[1]) || Hex16(s[2]) || Hex16(s[3])
```

`Hex16` pateikia 16 hex skaitmenų su pradiniais nuliais, o `||` sujungia dalis.

## Eksperimentų rezultatai

### 1–3. Įvestys, formatas ir determinizmas

[27 įvesčių rinkinyje](tests/fixtures/fixtures.zip) yra tuščių ir vieno baito įvesčių, ilgesnių nei 1 000 baitų ASCII failų su vieno baito pakeitimais pradžioje, viduryje ir gale, pasikartojimų, perstatymų, tarpų, LF bei CRLF ir lietuviško UTF-8 teksto.

| Patikra | Sėkmingos patikros |
| --- | ---: |
| Fiksuotas hex formatas, pradinis nulis ir UTF-8 baitai | 55/55 |
| Vienodi teksto ir failo režimų rezultatai | 23/23 |
| Kartotiniai kvietimai, atskiri paleidimai ir A–B–A | 81/81 |

Keturi 65 537 baitų failai tikrinti tik failo režimu dėl „Windows“ komandų eilutės ilgio ribos. Įvestį `ąčęėįšųūž` sudaro 9 simboliai ir 18 UTF-8 baitų.

### 4. Sparta

Skaičiavimo laikas augo beveik tiesiškai. Nuo maždaug 1 000 baitų vienam baitui teko 10,0–10,5 ns. 70 baitų įvesties santykinai didesnę trukmę gali paaiškinti kvietimo ir hex išvesties formatavimo sąnaudos. [Pradiniai matavimai](experiments/effectiveness/results.csv)

| Eilutės | Baitai | Vidurkis, µs | Min., µs | Maks., µs |
| ---: | ---: | ---: | ---: | ---: |
| 1 | 70 | 1,026 | 0,928 | 1,313 |
| 2 | 123 | 1,490 | 1,468 | 1,518 |
| 4 | 205 | 2,265 | 2,191 | 2,366 |
| 8 | 362 | 3,770 | 3,708 | 3,898 |
| 16 | 996 | 10,448 | 10,196 | 10,787 |
| 32 | 1 841 | 19,369 | 18,962 | 19,937 |
| 64 | 3 712 | 38,040 | 37,256 | 39,099 |
| 128 | 9 155 | 92,909 | 91,254 | 95,291 |
| 256 | 20 409 | 206,444 | 202,222 | 211,128 |
| 512 | 47 434 | 473,070 | 468,982 | 477,307 |
| 789 | 75 595 | 767,113 | 753,226 | 794,199 |

![Vidutinis vienos maišos skaičiavimo laikas pagal įvesties dydį baitais](experiments/effectiveness/effectiveness.png)

### 5. Kolizijos

Nė vienoje iš 400 000 atsitiktinių porų maišos nesutapo. Kolizijų taip pat nerasta tikrinant visus kiekvieno ilgio skirtingus įvesties variantus ir 24 struktūruotas įvestis. Idealios 256 bitų maišos atveju iš 200 000 įvesčių susidaro apie 20 mlrd. galimų porų, o tikėtinas kolizijų skaičius tesiekia apie `1,7 × 10^-67`. [Rezultatų CSV](experiments/collisions/results.csv) · [Pavyzdžių CSV](experiments/collisions/examples.csv)

| Ilgis, baitais | Porų kolizijos | Skirtingos atsitiktinės įvestys | Jų kolizijų grupės | Struktūruotos įvestys | Jų kolizijų grupės |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 10 | 0 / 100 000 | 200 000 | 0 | 6 | 0 |
| 100 | 0 / 100 000 | 200 000 | 0 | 6 | 0 |
| 500 | 0 / 100 000 | 200 000 | 0 | 6 | 0 |
| 1 000 | 0 / 100 000 | 200 000 | 0 | 6 | 0 |

### 6. Lavinos efektas

Pakeitus vieną ASCII simbolį, vidutiniškai skyrėsi 50,008 % bitų ir 93,751 % hex skaitmenų. Abiejų rodiklių vidurkiai visais keturiais ilgiais buvo arti orientacinių 50 % ir 93,75 %. Dažniausias skirtumas buvo 128 bitai (5 061 pora). [Rezultatų CSV](experiments/avalanche/results.csv) · [Histogramos dažniai](experiments/avalanche/histogram.csv)

| Ilgis, baitais | Poros | Bitų min., % | Bitų maks., % | Bitų vid., % | Hex min., % | Hex maks., % | Hex vid., % |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 10 | 25 000 | 37,891 | 63,672 | 50,030 | 79,688 | 100,000 | 93,765 |
| 100 | 25 000 | 36,328 | 63,281 | 50,059 | 79,688 | 100,000 | 93,763 |
| 500 | 25 000 | 36,328 | 63,281 | 49,981 | 78,125 | 100,000 | 93,736 |
| 1 000 | 25 000 | 37,500 | 63,672 | 49,960 | 76,563 | 100,000 | 93,740 |
| Iš viso | 100 000 | 36,328 | 63,672 | 50,008 | 76,563 | 100,000 | 93,751 |

![Bitų skirtumo histograma, porų skaičius logaritminėje skalėje](experiments/avalanche/histogram.png)

### 7. Spėjimas ir vieša druska

Perrinkus `0000`–`9999`, abiem atvejais vienintelis rastas pirmavaizdis šiame rinkinyje buvo `7319`. Su vieša druska patikrinta tiek pat kandidatų, vienai maišai apdorota 20 baitų vietoj 4, o paieška truko beveik dvigubai ilgiau. Jei tą pačią maišą duotų keli kandidatai, vien maiša neleistų nustatyti, kuris buvo pradinė įvestis. [Tikslinės maišos ir matavimai](experiments/guessing/results.csv)

| Būdas | Bandymai | Laikas, ms | Sutapimai |
| --- | ---: | ---: | --- |
| Be druskos | 10 000 | 10,429 | `7319` |
| Su vieša druska | 10 000 | 20,623 | `7319` |

Be druskos iš anksto apskaičiuotų maišų lentelę galima naudoti keliems taikiniams. Kiekvienai skirtingai viešai druskai reikia atskiros lentelės. Slaptas `k` bitų priedas `r` išplečia tiesioginės paieškos erdvę iki `10 000 × 2^k` porų. Atskleidus įvestį ir `r`, galima perskaičiuoti maišą ir patikrinti įsipareigojimą. Konstrukcijos slėpimo ir susiejimo savybes reikėtų pagrįsti atskirai. Darbo įrodyme ieškoma `nonce`, kurio maiša tenkina sąlygą. Šiame eksperimente ieškota jau duotos maišos pirmavaizdžio.

### 8. Išvados

Geras vidutinis lavinos efektas gali slėpti nejautrumą konkrečiai įvesties pozicijai. Tokią silpnybę atskleistų kolizijų patikra, jei rinkinyje būtų dvi įvestys, besiskiriančios tik toje pozicijoje. Nulis rastų kolizijų ir matuotas lavinos efektas apibūdina išbandytą imtį. Blokų susiejimui ir Merkle įrodymams reikia pagrįsto atsparumo kolizijoms. Spėjimo eksperimentas parodė, kad nedidelę pirmavaizdžių kandidatų aibę galima greitai perrinkti net ir naudojant viešą druską.

## Matavimų atkūrimas

Aplinka: AMD Ryzen 5 5500, „Windows“ 10.0.26200 x64, C# ir .NET SDK 10.0.404, .NET 10.0.15, `Release`.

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

Eksperimentų komandos perrašo atitinkamus CSV failus.
