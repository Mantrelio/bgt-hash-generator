# Maišos generatorius

Mokomoji C# programa, skirta .NET 8. Savas `SimpleHash` algoritmas iš
kintamo ilgio baitų sekos apskaičiuoja 256 bitų maišą. Rezultatas pateikiamas
64 mažaisiais šešioliktainiais skaitmenimis, išsaugant pradinius nulius.

## Paleidimas

Reikalingas .NET 8 SDK. Projekto kataloge vykdykite:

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

Tai mokomasis algoritmas, kurio kriptografinis saugumas neįrodytas.
