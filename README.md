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

`Hex16` pateikia 16 hex skaitmenų su pradiniais nuliais, o `||` sujungia dalis.

### v0.1.1 algoritmo pakeitimai nuo v0.1

v0.1 būseną sudarė keturios 64 bitų dalys. Įvesties baitas tiesiogiai veikė
pirmąją dalį, o kitos jo įtaką gaudavo per jau atnaujintą ankstesnę dalį.
v0.1.1 maišymas pakeistas taip:

- Būsena padidinta iki aštuonių 64 bitų dalių, kurių pradinės reikšmės yra
  `1, 3, 5, 7, 9, 11, 13, 15`.
- Kiekvienas baitas išplečiamas iki 64 bitų žodžio pagal formulę
  `(baitas + 1) × 0x9E3779B97F4A7C15`, leidžiant daugybos persipildymą.
- Šis žodis kiekvienai būsenos daliai cikliškai pasukamas per `7 × i` bitų
  ir tiesiogiai įmaišomas į tą dalį. Taip baitas tiesiogiai veikia visas dalis.
- Po visų baitų atliekami du papildomi maišymo raundai: su įvesties ilgiu ir
  su nuliu. Jie leidžia paskutinių baitų įtakai toliau plisti po būseną.

v0.1.1 galutinei 256 bitų maišai išveda pirmąsias keturias būsenos dalis.
Pakeitimų tikslas – tolygesnis įvesties pokyčių pasklidimas išvestyje,
ypač trumpoms įvestims. Išmatuotas poveikis pateiktas lavinos efekto ir
versijų palyginimo rezultatuose.

### v0.2 algoritmo pakeitimai nuo v0.1.1

Baitų maišymo ciklas liko toks pats. Pakeistas galutinis rezultato sudarymas:
būsenos dalys suporuotos `(0,4)`, `(1,5)`, `(2,6)`, `(3,7)`. Kiekvienai porai
taikomas XOR, ciklinis poslinkis, daugyba iš 31, suporuotos dalies pridėjimas
ir liekana pagal pirminį modulį `2^64 − 59`, kaip parodyta pseudokode.

Tarpinis daugybos ir sudėties rezultatas skaičiuojamas `UInt128`, kad prieš
modulo nebūtų prarasti aukštesnieji bitai. Galimos liekanos apima beveik visą
64 bitų žodžio reikšmių intervalą. Visos aštuonios būsenos dalys dabar tiesiogiai
dalyvauja išvestyje. Šis galutinio maišymo pakeitimas priimtas padedant DI.
Pasikeitė maišos reikšmės, todėl ankstesnių versijų išsaugotas maišas reikia
perskaičiuoti.

## Eksperimentai ir rezultatai (v0.2)

Matavimai atlikti 2026-12-17. Versijoms palyginti naudotos tos pačios įvestys,
eksperimentų parametrai ir vykdymo aplinka.

Duomenų kopijos: [v0.1 CSV](experiments/comparison/v0.1) · [v0.1.1 CSV](experiments/comparison/v0.1.1) · [v0.2 CSV](experiments/comparison/v0.2)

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

| Patikra | v0.1 | v0.1.1 | v0.2 |
| --- | --- | --- | --- |
| Formato ir UTF-8 testai | 55/55 | 55/55 | 55/55 |
| Determinizmo testai | 81/81 | 81/81 | 81/81 |
| Visi vienetiniai testai | 136/136 | 136/136 | 136/136 |
| Vienodos teksto ir failo maišos | 23/23 | 23/23 | 23/23 |
| Skirtingos 27 failų maišos | 27 | 27 | 27 |

Keturi 65 537 baitų failai tikrinti tik failo režimu dėl „Windows“ argumentų ilgio
ribos. Testų suvestinės yra `correctness.csv`, o tikslios įvestys, baitų dydžiai,
abiejų režimų maišos ir praleistos patikros – `input-modes.csv` kiekvienos versijos
palyginimo kataloge. Įvestį `ąčęėįšųūž` sudaro 9 simboliai ir 18 UTF-8 baitų.

### 4. Sparta

Matuotos tos pačios failo `konstitucija.txt` pradžios ištraukos. Po apšilimo
matuotos penkios grupės po 10 000 maišų, įskaitant hex formatavimą ir neįskaitant
failo skaitymo bei išvedimo. Lentelėje – vidutinis vienos maišos laikas ir
grupių vidurkių min.–maks. intervalas, µs. Visi grupių laikai – `effectiveness.csv`.

| Eilutės | Baitai | v0.1, µs | v0.1.1, µs | v0.2, µs |
| --- | --- | --- | --- | --- |
| 1 | 70 | 0,462 (0,383–0,637) | 0,880 (0,797–1,065) | 0,896 (0,819–1,083) |
| 2 | 123 | 0,630 (0,602–0,679) | 1,301 (1,297–1,308) | 1,339 (1,333–1,353) |
| 4 | 205 | 0,941 (0,930–0,974) | 2,116 (2,082–2,175) | 2,135 (2,130–2,140) |
| 8 | 362 | 1,654 (1,562–1,893) | 3,721 (3,573–3,988) | 3,670 (3,652–3,706) |
| 16 | 996 | 4,401 (4,186–4,580) | 9,771 (9,656–9,841) | 9,980 (9,799–10,457) |
| 32 | 1841 | 7,790 (7,548–8,183) | 18,203 (17,691–18,675) | 18,315 (18,043–18,745) |
| 64 | 3712 | 15,273 (15,080–15,636) | 35,852 (35,621–36,224) | 36,746 (36,333–37,206) |
| 128 | 9155 | 37,793 (37,346–38,117) | 88,904 (87,237–90,051) | 90,570 (90,266–90,876) |
| 256 | 20409 | 83,047 (82,824–83,328) | 196,796 (195,087–198,466) | 202,608 (201,004–204,976) |
| 512 | 47434 | 194,045 (193,309–195,521) | 456,753 (453,633–458,957) | 468,069 (465,726–472,031) |
| 789 | 75595 | 310,861 (308,531–313,701) | 741,683 (730,464–766,509) | 750,172 (742,402–774,544) |

![Maišos laikas pagal įvesties dydį; juostelės rodo grupių intervalą](experiments/comparison/effectiveness.png)

Laikas didėjant įvesčiai augo beveik tiesiškai. Tai vienos sesijos matavimas;
nedidelius skirtumus gali veikti JIT, matavimo tvarka ir sistemos apkrova.

### 5. Kolizijos

Kiekvienam ilgiui naudota po 100 000 skirtingų ASCII įvesčių porų. Tikrintos
kolizijos porų viduje ir tarp visų to ilgio įvesčių. Papildomai tikrinti šeši
šablonai kiekvienam ilgiui: `a`, `b`, `ab`, `ba` kartojimai ir `a` bei `b` blokai
abiem tvarkomis. Kiekvienai versijai naudotas tas pats `System.Random(5)`.

| Baitai | Atsitiktinės poros | v0.1: porų kolizijos / grupės | v0.1.1: porų kolizijos / grupės | v0.2: porų kolizijos / grupės |
| --- | --- | --- | --- | --- |
| 10 | 100000 | 0 / 0 | 0 / 0 | 0 / 0 |
| 100 | 100000 | 0 / 0 | 0 / 0 | 0 / 0 |
| 500 | 100000 | 0 / 0 | 0 / 0 | 0 / 0 |
| 1000 | 100000 | 0 / 0 | 0 / 0 | 0 / 0 |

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

| Baitai | v0.1 | v0.1.1 | v0.2 |
| --- | --- | --- | --- |
| 10 | 45,895 (4,297–62,109) | 50,030 (37,891–63,672) | 50,030 (38,672–61,719) |
| 100 | 49,622 (8,203–64,062) | 50,059 (36,328–63,281) | 50,054 (38,672–61,328) |
| 500 | 49,938 (4,688–62,500) | 49,981 (36,328–63,281) | 49,986 (37,500–62,500) |
| 1000 | 49,970 (9,766–66,016) | 49,960 (37,500–63,672) | 49,994 (37,500–63,281) |
| all | 48,856 (4,297–66,016) | 50,008 (36,328–63,672) | 50,016 (37,500–63,281) |

**Hex skaitmenų skirtumas, %.**

| Baitai | v0.1 | v0.1.1 | v0.2 |
| --- | --- | --- | --- |
| 10 | 86,368 (15,625–100,000) | 93,765 (79,688–100,000) | 93,756 (79,688–100,000) |
| 100 | 93,039 (20,312–100,000) | 93,763 (79,688–100,000) | 93,784 (78,125–100,000) |
| 500 | 93,600 (17,188–100,000) | 93,736 (78,125–100,000) | 93,732 (79,688–100,000) |
| 1000 | 93,689 (23,438–100,000) | 93,740 (76,562–100,000) | 93,747 (79,688–100,000) |
| all | 91,674 (15,625–100,000) | 93,751 (76,562–100,000) | 93,755 (78,125–100,000) |

![Bitų skirtumo histograma; dažnių skalė ties nuliu tiesinė, aukščiau logaritminė](experiments/comparison/avalanche-histogram.png)

Dažniai išsaugoti `avalanche-histogram.csv`. Bendras vidurkis gali paslėpti silpną
maišymą konkrečiose įvesties pozicijose, todėl svarbios ir mažiausios reikšmės.

### 7. Spėjimas ir vieša druska

Perrinkti visi 10 000 ASCII kandidatų `0000`–`9999`, ieškant `7319` maišos.
Su druska maišoma `kandidatas || druska`. Vieša 16 baitų druska iš
`System.Random(7)` yra `4b6304f69562e168ff4199ea1fb201b0`.
Laikas apima kodavimą, maišymą ir palyginimą. Tikslinės maišos – `guessing.csv`.

| Būdas | Bandymai | v0.1, ms | v0.1.1, ms | v0.2, ms |
| --- | --- | --- | --- | --- |
| Be druskos | 10 000 | 6,190 | 9,533 | 13,614 |
| Su vieša druska | 10 000 | 11,186 | 19,882 | 23,906 |

Visais atvejais vienintelis sutapęs kandidatas buvo `7319`. Vieša druska
nepadidino kandidatų skaičiaus, tik vienos maišos įvestį nuo 4 iki 20 baitų.
Ji riboja iš anksto apskaičiuotų lentelių pakartotinį naudojimą skirtingoms
druskoms. Slaptas `k` bitų priedas tiesioginės paieškos erdvę padidintų iki
`10 000 × 2^k` porų; šiame eksperimente jis netirtas. Tai duotos maišos
pirmavaizdžio paieška, o darbo įrodyme būtų ieškoma `nonce`, tenkinančio sąlygą.

### 8. Pakeitimai ir išvados

**v0.1 → v0.1.1.** Algoritmo pakeitimai aprašyti skyriuje „Algoritmas“.

Išmatuotas pagerėjimas: 10 baitų bitų skirtumo vidurkis padidėjo nuo 45,895 %
iki 50,030 %, o mažiausias skirtumas – nuo 4,297 % iki 37,891 %.
Visos imties bitų vidurkis pakito nuo 48,856 % iki 50,008 %, hex vidurkis –
nuo 91,674 % iki 93,751 %. Tai geresnis maišymas išbandytoje imtyje.
Kolizijų ir korektiškumo patikros papildomo pranašumo neparodė: abi versijos
praėjo testus ir kolizijų neaptikta. Viso failo maišymas v0.1.1 užtruko
2,386 karto ilgiau už v0.1; geresnis lavinos efektas kainavo spartos.

Taip pat programa perkelta į `src/`, pridėti testai ir keturi eksperimentai.
Pradinis interaktyvus režimas pašalintas, o failas skaitomas visas į atmintį
vietoj 64 KiB dalių. Šie sąsajos pakeitimai atskiri nuo maišymo pagerėjimo.
Šakose suvienodinta pradinių nulių patikra: tikrinamos visos vieno baito
įvestys, nes konkreti nuliu prasidedanti maiša priklauso nuo algoritmo versijos.

**v0.1.1 → v0.2.** Galutinio maišymo pakeitimai aprašyti skyriuje „Algoritmas“.

Bitų vidurkis pasikeitė nuo 50,008 % iki 50,016 %, hex – nuo 93,751 % iki
93,755 %. Skirtumai maži ir neįrodo patikimo lavinos efekto ar kriptografinio
saugumo pagerėjimo. Kolizijų nerasta abiem versijoms. Šioje sesijoje v0.2
viso failo maišymas truko 1,1 % ilgiau už v0.1.1;
trumpų kandidatų paieškų laikai pateikti atskirai. Išvesties konstrukcijos
pakeitimas savaime negarantuoja geresnės spartos ar atsparumo kolizijoms.

### DI pagalba v0.2

„OpenAI Codex“ padėjo rengti eksperimentus, vienetinius testus, README ir
pasiūlė galutinį maišymą su modulo.
Priimtas pakeitimas panaudoja visas aštuonias būsenos dalis tiesiogiai išvestyje;
tai konkretus konstrukcijos pokytis, kurį galima paaiškinti iš kodo.
DI taip pat padėjo pakeisti su viena konkrečia maiša susietą pradinių nulių
testą į visoms versijoms tinkamą patikrą.

DI taip pat padėjo parengti pakartojamą rezultatų surinkimą ir versijų
palyginimą. Tos pačios įvestys, sėklos, testai, .NET vykdymo aplinka ir
išsaugoti CSV leidžia atskirti išmatuotą naudą nuo prielaidų. Matavimai
nepatvirtino reikšmingo v0.2 lavinos efekto pagerėjimo prieš v0.1.1, todėl
DI pasiūlymas nevadinamas įrodytu kriptografinio saugumo pagerinimu.

Šie eksperimentai apibūdina tik išbandytą imtį. Blokų susiejimui, Merkle
įrodymams ar įsipareigojimo slėpimo bei susiejimo savybėms reikėtų atskiro
atsparumo pagrindimo. Mažą kandidatų aibę galima greitai perrinkti ir su druska.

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
python scripts/run-experiments.py v0.2
```

Jis perrašo šios versijos CSV ir jos kopijas `experiments/comparison/v0.2/`.
Ankstesnių versijų palyginimo kopijos paliekamos. Jas atnaujinant reikia iš
atitinkamos šakos perkelti naują tos versijos katalogą, nemaišant sesijų.
Atskiras komandas vykdykite repozitorijos šaknyje:

```sh
dotnet test tests/HashGenerator.Tests.csproj -c Release
dotnet run --project src -c Release -- --experiment effectiveness
dotnet run --project src -c Release -- --experiment collisions
dotnet run --project src -c Release -- --experiment avalanche
dotnet run --project src -c Release -- --experiment guessing
```

Grafikams atkurti iš CSV reikia tik papildomo Python paketo `matplotlib`:

```sh
python -m pip install matplotlib
python scripts/plot-results.py
```
