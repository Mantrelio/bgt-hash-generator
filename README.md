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
