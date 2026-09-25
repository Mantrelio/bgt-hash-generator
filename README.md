# Maišos generatorius

Mokomoji C# programa, skirta .NET 10. Savas `SimpleHash` algoritmas iš
kintamo ilgio baitų sekos apskaičiuoja 256 bitų maišą. Rezultatas pateikiamas
64 mažaisiais šešioliktainiais skaitmenimis, išsaugant pradinius nulius.

## Paleidimas

Reikalingas .NET 10 SDK. Repozitorijos šakniniame kataloge vykdykite:

```sh
dotnet build
dotnet run --project src -- --text "Labas, pasauli!"
dotnet run --project src -- --file "kelias/iki/failo.txt"
```

`--text` apdoroja pateiktą tekstą, `--file` – failo turinį.
Pasirinkite vieną režimą ir tekstą bei kelius su tarpais rašykite kabutėse.
Programa nurodo režimą (`Input mode`) ir išveda maišą (`Hash`). Klaida
pranešama, jei trūksta argumentų, jie netinkami arba failas neperskaitomas.
Baigimo kodas yra `1` klaidos atveju ir `0` sėkmės atveju.

## Įvesties taisyklės

- Tekstas koduojamas UTF-8 be BOM. Tarpai ir raidžių registras išsaugomi,
  tekstas nenormalizuojamas. Tuščias `--text` argumentas tinkamas.
- Failas skaitomas kaip tiksli baitų seka, įskaitant BOM ir eilučių pabaigas.
  Tuščias failas tinkamas. Vienodi teksto ir failo baitai duoda vienodą maišą.
- Visas failas įkeliamas į atmintį prieš skaičiuojant maišą. Failo dydį
  riboja laisva atmintis ir .NET baitų masyvo dydis. Teksto dydį riboja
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

Tai mokomasis algoritmas, kurio kriptografinis saugumas neįrodytas.


## 1 eksperimentas: testiniai duomenys

Versijai v0.1.1 paruoštas 27 failų rinkinys archyve
[`tests/fixtures/fixtures.zip`](tests/fixtures/fixtures.zip). Jame yra tuščia ir vieno
baito įvestis, atsitiktiniai ASCII failai ir jų kopijos su vienu pakeistu
baitu, pasikartojantys bei perstatyti simboliai, tarpai, LF / CRLF eilučių
pabaigos ir UTF-8 tekstas su lietuviškomis raidėmis.

Kompiliuojant testus, archyvas išskleidžiamas į testų išvesties katalogo
`fixtures/` pakatalogį. Peržiūrai archyvą galima išskleisti bet kuria ZIP
programa. Failai saugomi be BOM. Redaguojant būtina išsaugoti tikslius
baitus. Lyginant algoritmo versijas naudojamas tas pats rinkinys; šiame
etape paruoštos tik įvestys, o maišų ir matavimų rezultatai bus tikrinami
kituose eksperimentuose.

## 2 eksperimentas: išvesties formatas

Formato testai vykdomi naudojant xUnit ir .NET 10:

```sh
dotnet test --configuration Release
```

Visoms 27 įvestims tikrinamas 64 mažųjų hex skaitmenų formatas. Atskiras
testas tikrina tuščios įvesties pradinius nulius. Taip pat tikrinama, ar
kiekvieno failo UTF-8 tekstą iškodavus ir vėl užkodavus gaunami tie patys
baitai.

## 3 eksperimentas: determinizmas

Ta pačia `dotnet test` komanda vykdomas 81 determinizmo testas: po tris
testus kiekvienam iš 27 failų. Maišos funkcija kviečiama penkis kartus, o
rezultatai lyginami su pradine maiša. A–B–A sekoje B gaunama prie A baitų
pridėjus `0xFF`. Tikrinama, kad po B apdorojimo A maiša nepasikeičia.
Skirtingų A ir B maišų nereikalaujama, nes determinizmas neįrodo atsparumo
kolizijoms. Galiausiai kiekvienam failui du kartus paleidžiamas atskiras CLI
procesas su `--file`; abiejų procesų išvestis turi sutapti tarpusavyje ir su
teste apskaičiuota maiša. Tikrinamas nulinis baigimo kodas, tuščias klaidų
srautas ir 10 sekundžių vykdymo riba.

## 4 eksperimentas: efektyvumas

Eksperimentas paleidžiamas per maišos generatoriaus komandų eilutės sąsają.
Paleiskite iš repozitorijos šakninio katalogo:

```sh
dotnet run --project src --configuration Release -- --experiment effectiveness
```

Atsisiųskite konstitucijos tekstą iš [užduoties nuorodos](https://bit.ly/33nYy2v)
ir išsaugokite jį kaip `experiments/effectiveness/konstitucija.txt` prieš
paleisdami eksperimentą. Rezultatai įrašomi į
`experiments/effectiveness/results.csv`.
Lyginant algoritmo versijas naudojamas tas pats failas; atsitiktiniai duomenys
negeneruojami, todėl seed netaikomas.

Programa prieš matavimus apšildo maišos funkciją penkiomis grupėmis po 1000
viso failo maišų. Tada ima 1, 2, 4, 8, …, 512 eilučių ir visą failą,
išsaugodama originalius baitus bei eilučių skirtukus. Kiekvienam dydžiui
`Stopwatch` matuoja penkias grupes po 10 000 kvietimų. Grupės trukmė dalijama
iš 10 000. Matuojamas pats maišos skaičiavimas su hex formatavimu;
failų skaitymas, ištraukų kūrimas ir rezultatų rašymas nematuojami.
Rezultatas panaudojamas per `GC.KeepAlive` už matuojamos atkarpos ribų.
