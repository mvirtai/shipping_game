# Pelin Yksityiskohtainen ja Opetuksellinen Toteutussuunnitelma

Tämä dokumentti toimii **ShippingGame**-merenkulkusimulaattorin yksityiskohtaisena toteutussuunnitelmana ja opetusoppaana. Dokumentissa käydään läpi jokainen kehitysvaihe (PR 1 – PR 5), arkkitehtuuriset valinnat, C#-kielen keskeiset rakenteet sekä kunkin ratkaisun perustelut oppimisen tueksi.

---

## Sisällysluettelo

1. [Johdanto ja Tavoite](#1-johdanto-ja-tavoite)
2. [C#-Kielen Keskeiset Konseptit ja Valintaperustelut](#2-c-kielen-keskeiset-konseptit-ja-valintaperustelut)
   - [Record vs. Class vs. Enum](#record-vs-class-vs-enum)
   - [Kapselointi ja Ominaisuudet (Properties)](#kapselointi-ja-ominaisuudet-properties)
   - [Tyhjä-arvoturvallisuus (Nullable Reference Types)](#tyhjä-arvoturvallisuus-nullable-reference-types)
   - [LINQ ja Kokoelmien Hallinta](#linq-ja-kokoelmien-hallinta)
3. [Arkkitehtuuri ja Kerrosjako](#3-arkkitehtuuri-ja-kerrosjako)
4. [Vaiheittainen Kehityssuunnitelma](#4-vaiheittainen-kehityssuunnitelma)
   - [Vaihe 1: Satama- ja Geometriajärjestelmä (PR #1)](#vaihe-1-satama--ja-geometriajärjestelmä-pr-1)
   - [Vaihe 2: Laivasto ja Varustamon Talous (PR #2)](#vaihe-2-laivasto-ja-varustamon-talous-pr-2)
   - [Vaihe 3: Rahtimarkkinat ja Sopimusgeneraattori (PR #3)](#vaihe-3-rahtimarkkinat-ja-sopimusgeneraattori-pr-3)
   - [Vaihe 4: Simulaatiomoottori ja Vuorosilmukka (PR #4)](#vaihe-4-simulaatiomoottori-ja-vuorosilmukka-pr-4)
   - [Vaihe 5: Käyttöliittymä ja Vuorovaikutus (PR #5)](#vaihe-5-käyttöliittymä-ja-vuorovaikutus-pr-5)
5. [Verifiointi- ja Testaussuunnitelma](#5-verifiointi--ja-testaussuunnitelma)

---

## 1. Johdanto ja Tavoite

Projektin tavoitteena on rakentaa C#-kielellä toteutettu merenkulun ja rahtilogistiikan konsolisimulaatiopeli. Pelaaja toimii varustamon toimitusjohtajana, hallinnoi laivastoa, vastaanottaa rahtisopimuksia satamien välillä, optimoi polttoainetta ja miehistökustannuksia sekä pyörittää liiketoimintaa voitollisesti.

Dokumentin erityistehtävä on opastaa **C#-kielen parhaisiin käytäntöihin** uuden C#-kehittäjän näkökulmasta.

---

## 2. C#-Kielen Keskeiset Konseptit ja Valintaperustelut

### Record vs. Class vs. Enum

C#:ssa on useita tapoja mallintaa tietoa. Oikean tyypin valinta parantaa suorituskykyä ja koodin selkeyttä.

| Tyyppi | Mitä se tekee? | Miksi käytetään pelissämme? |
| :--- | :--- | :--- |
| **`record`** | Muuttumaton (*immutable*) dataolio, jossa on sisäänrakennettu arvo-pohjainen vertailu (`Equals`). | **`Port`**: Sataman tiedot (nimi, koordinaatit, maa) eivät muutu kesken pelin. `record` takaa, ettei kukaan vahingossa muuta Lontoon leveysastetta. |
| **`class`** | Tilallinen, muuttuva (*mutable*) viitetyyppi omien metodien ja kapseloinnin kera. | **`Ship`**, **`Company`**, **`GameEngine`**: Laivan sijainti, polttoaine ja varustamon saldo muuttuvat jatkuvasti pelisilmukan aikana. |
| **`enum`** | Nimettyjen vakiotyyppien kokoelma (*Tyyppiturvallisuus*). | **`ShipStatus`**, **`ContractStatus`**: Estää merkkijonovirheet (kuten `"AtSea"` vs `"at_sea"`). |

#### Perustelu: Miksi C# 10 File-Scoped Namespaces?

Käytämme muodossa `namespace ShippingGame.Models;` (ilman kaarisulkeita kooditiedoston ympärillä). Tämä vähentää turhaa sisennystä ja tekee C#-tiedostoista siistejä.

---

### Kapselointi ja Ominaisuudet (Properties)

C#:ssa muuttujia ei altisteta suoraan julkisiksi (`public double Balance`), eikä niille kirjoiteta manuaalisia getter/setter-metodeja (`getBalance()`). Sen sijaan käytetään **Properties**-ominaisuuksia:

```csharp
// Esimerkki kapseloinnista Company-luokassa:
public class Company
{
    public string Name { get; init; } // Asetetaan vain oliota luotaessa
    public double Balance { get; private set; } // Luettavissa ulkoa, muokattavissa vain Company-luokan sisältä

    public bool TryDeductCash(double amount)
    {
        if (amount < 0 || amount > Balance) return false;
        Balance -= amount;
        return true;
    }
}
```

**Perustelu:** Luokan tila pysyy aina validina, eikä mikään ulkopuolinen komponentti voi asettaa saldoa negatiiviseksi ilman tarkistusta.

---

### Tyhjä-arvoturvallisuus (Nullable Reference Types)

C# 8+ mahdollistaa kääntäjätasoisen nollaviitevirheiden (*NullReferenceException*) ehkäisyn.

- `Port CurrentPort`: Laivalla **täytyy** aina olla nykyinen satama (ei voi olla `null`).
- `Port? DestinationPort`: Laivan kohdesatama voi olla `null`, jos laiva on ankkurissa eikä sillä ole aktiivista reittiä.

**Perustelu:** Kääntäjä huomauttaa automaattisesti, jos koodissa yritetään lukea `DestinationPort.Name` ilman `null`-tarkistusta (`DestinationPort?.Name`).

---

### LINQ ja Kokoelmien Hallinta

**LINQ** (*Language Integrated Query*) tarjoaa deklaratiivisen tavan käsitellä dataa.

```csharp
// Haetaan kaikki satamassa vapaana olevat laivat
var availableShips = Ships
    .Where(s => s.Status == ShipStatus.InPort)
    .OrderBy(s => s.Name)
    .ToList();
```

**Perustelu:** LINQ korvaa monimutkaiset `for`- ja `foreach`-silmukat yhdellä luettavalla ja tyyppiturvallisella lausekkeella.

---

## 3. Arkkitehtuuri ja Kerrosjako

Sovellus noudattaa puhtaan kerrosarkkitehtuurin (*Layered Architecture*) periaatteita:

```mermaid
graph TD
    UI[ConsoleUI - Käyttöliittymä & Valikot] --> Engine[GameEngine - Pelisilmukka & Logiikka]
    Engine --> Services[Domain Services - DistanceCalculator, ContractGenerator]
    Engine --> Models[Domain Models - Ship, Port, CargoContract, Company]
    Services --> Data[Data Access - PortRepository]
```

1. **`Models`**: Pelin ydinentiteetit (`Port`, `Ship`, `Company`, `CargoContract`). Ei riippuvuuksia UI:hin tai dataan.
2. **`Data`**: Datan lataaminen ja tallentaminen (`PortRepository`).
3. **`Services`**: Matemaattiset ja generaatiopalvelut (`DistanceCalculator`, `ContractGenerator`).
4. **`Engine`**: Pelin tila, ajan edistäminen ja sääntömoottori (`GameEngine`).
5. **`UI`**: Tekstipohjainen syöte/tuloste -rajapinta (`Program.cs`, `ConsoleUI.cs`).

---

## 4. Vaiheittainen Kehityssuunnitelma

Kehitys jaetaan **viiteen selkeään Pull Request (PR) -vaiheeseen**.

---

### Vaihe 1: Satama- ja Geometriajärjestelmä (PR #1)

#### Vaiheen 1 Tavoite

Määritellä maailmankartta, satamat ja toteuttaa täsmällinen merimailietäisyyksien laskenta maapallon kaarevuus huomioiden.

#### Vaiheen 1 Tiedostorakenteet

- `Models/Port.cs` (Täydennys / tarkistus)
- `Data/PortRepository.cs` (Kattavan satamalistan luonti)
- `Services/DistanceCalculator.cs` (Haversine-laskennan varmistus ja integrointi)

#### Vaiheen 1 Kooditoteutus

**`PortRepository.cs`**:

```csharp
namespace ShippingGame.Data;

using System;
using System.Collections.Generic;
using System.Linq;
using ShippingGame.Models;

public static class PortRepository
{
    private static readonly List<Port> PortsList = new()
    {
        new Port("ROT", "Rotterdam", "Hollanti", 51.95, 4.14),
        new Port("HAM", "Hampuri", "Saksa", 53.55, 9.99),
        new Port("HEL", "Helsinki", "Suomi", 60.16, 24.94),
        new Port("NYC", "New York", "Yhdysvallat", 40.71, -74.00),
        new Port("SIN", "Singapore", "Singapore", 1.35, 103.82),
        new Port("SHA", "Shanghai", "Kiina", 31.23, 121.47),
        new Port("SUE", "Suez", "Egypti", 29.97, 32.55)
    };

    public static IReadOnlyList<Port> GetAllPorts() => PortsList.AsReadOnly();

    public static Port? GetById(string id) => 
        PortsList.FirstOrDefault(p => p.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
}
```

#### Vaiheen 1 Oppimissuositukset

- **`IReadOnlyList<T>`**: Palautetaan satamalista lukumuodossa. Tämä estää sovelluksen muita osia lisäämästä tai poistamasta satamia kesken ajon.
- **`static class`**: `PortRepository` ja `DistanceCalculator` eivät pidä yllä tilapäistä olion tilaa, joten niistä tehdään staattisia apuluokkia (`static class`).

---

### Vaihe 2: Laivasto ja Varustamon Talous (PR #2)

#### Vaiheen 2 Tavoite

Luoda laivojen tilakone (`ShipStatus`), yksittäisen aluksen toiminnallisuus (`Ship`) sekä varustamon talouden hallinta (`Company`).

#### Vaiheen 2 Tiedostorakenteet

- `Models/ShipStatus.cs` (Enum: `InPort`, `AtSea`, `Maintenance`)
- `Models/Ship.cs` (Laivan suorituskyky, polttoainekulutus, sijainti ja liike)
- `Models/Company.cs` (Varustamo, raha, laivaston omistus)

#### Vaiheen 2 Kooditoteutus

**`ShipStatus.cs`**:

```csharp
namespace ShippingGame.Models;

public enum ShipStatus
{
    InPort,
    AtSea,
    Maintenance
}
```

**`Ship.cs`**:

```csharp
namespace ShippingGame.Models;

public class Ship
{
    public string Id { get; }
    public string Name { get; }
    public double CapacityTons { get; }
    public double SpeedKnots { get; }
    public double FuelConsumptionLitersPerNm { get; }
    public double DailyCrewCost { get; }

    public Port CurrentPort { get; private set; }
    public Port? DestinationPort { get; private set; }
    public double RemainingDistanceNm { get; private set; }
    public ShipStatus Status { get; private set; }

    public Ship(string id, string name, double capacityTons, double speedKnots, double fuelPerNm, double dailyCrewCost, Port startingPort)
    {
        Id = id;
        Name = name;
        CapacityTons = capacityTons;
        SpeedKnots = speedKnots;
        FuelConsumptionLitersPerNm = fuelPerNm;
        DailyCrewCost = dailyCrewCost;
        CurrentPort = startingPort;
        Status = ShipStatus.InPort;
    }

    public bool StartJourney(Port destination, double distanceNm)
    {
        if (Status != ShipStatus.InPort || destination == CurrentPort) return false;
        
        DestinationPort = destination;
        RemainingDistanceNm = distanceNm;
        Status = ShipStatus.AtSea;
        return true;
    }

    public void AdvanceTravel(double hours)
    {
        if (Status != ShipStatus.AtSea || DestinationPort == null) return;

        double distanceTraveled = SpeedKnots * hours;
        RemainingDistanceNm -= distanceTraveled;

        if (RemainingDistanceNm <= 0)
        {
            CurrentPort = DestinationPort;
            DestinationPort = null;
            RemainingDistanceNm = 0;
            Status = ShipStatus.InPort;
        }
    }
}
```

#### Vaiheen 2 Oppimissuositukset

- **Tilamuutosten kapselointi**: Laivan tila (`Status`, `RemainingDistanceNm`) muuttuu vain metodien `StartJourney()` ja `AdvanceTravel()` kautta.
- **`SpeedKnots` & Merimailit**: 1 solmu = 1 merimaili tunnissa. Vuorokauden (24 h) aikana alus kulkee $\text{Nopeus} \times 24 \text{ NM}$.

---

### Vaihe 3: Rahtimarkkinat ja Sopimusgeneraattori (PR #3)

#### Vaiheen 3 Tavoite

Luo rahtisopimusmalli (`CargoContract`) ja dynaaminen generaattori (`ContractGenerator`), joka arpoo satamien välille järkeviä kuljetussopimuksia.

#### Vaiheen 3 Tiedostorakenteet

- `Models/ContractStatus.cs` (Enum: `Available`, `Accepted`, `InTransit`, `Delivered`, `Expired`)
- `Models/CargoContract.cs` (Rahtisopimuksen data)
- `Services/ContractGenerator.cs` (Sopimusten satunnaisgeneraattori)

#### Vaiheen 3 Kooditoteutus

**`CargoContract.cs`**:

```csharp
namespace ShippingGame.Models;

public record CargoContract(
    Guid Id,
    string CargoType,
    Port Origin,
    Port Destination,
    double WeightTons,
    double Reward,
    int DeadlineDays,
    ContractStatus Status
);
```

**`ContractGenerator.cs`**:

```csharp
namespace ShippingGame.Services;

using System;
using System.Collections.Generic;
using ShippingGame.Models;

public static class ContractGenerator
{
    private static readonly Random Rnd = new();
    private static readonly string[] CargoTypes = { "Konteittain elektroniikkaa", "Raakaöljyä", "Viljaa", "Puutavaraa", "Autojen varaosia" };

    public static CargoContract GenerateContract(IReadOnlyList<Port> ports)
    {
        Port origin = ports[Rnd.Next(ports.Count)];
        Port destination;
        do
        {
            destination = ports[Rnd.Next(ports.Count)];
        } while (destination == origin);

        double distanceNm = DistanceCalculator.CalculateDistanceNm(origin, destination);
        double weightTons = Rnd.Next(50, 500) * 10; // 500 - 5000 tonnia
        
        // Palkkio peruskertoimella + etäisyys & paino
        double baseRatePerTonNm = 0.15;
        double reward = weightTons * distanceNm * baseRatePerTonNm + Rnd.Next(5000, 15000);
        
        // Arvioitu kesto (15 solmun nopeudella) + 5 vrk marginaali
        int estimatedDays = (int)Math.Ceiling(distanceNm / (15 * 24)) + 5;

        return new CargoContract(
            Guid.NewGuid(),
            CargoTypes[Rnd.Next(CargoTypes.Length)],
            origin,
            destination,
            weightTons,
            Math.Round(reward, 2),
            estimatedDays,
            ContractStatus.Available
        );
    }
}
```

#### Vaiheen 3 Oppimissuositukset

- **`Guid.NewGuid()`**: Luo globaalisti uniikin 128-bittisen tunnisteen sopimukselle (esim. `c9bf9e57-1685-4c89-bafb-ff5af830be8a`).
- **`record` sopimukselle**: Sopimuksen ehdot (paino, lähtöpaikka, kohde, palkkio) ovat kiinteitä. Sopimuksen tilamuutos voidaan toteuttaa C#:n `with`-syntaksilla: `contract = contract with { Status = ContractStatus.Accepted };`.

---

### Vaihe 4: Simulaatiomoottori ja Vuorosilmukka (PR #4)

#### Vaiheen 4 Tavoite

Simulaatiomoottori (`GameEngine`) pyörittää peliaikaa päivä kerrallaan (`Tick()`), laskee päivittäiset kulut, päivittää laivojen matkaa, tarkistaa perille pääsyn sekä hallinnoi rahtien luovutusta ja palkkioiden maksua.

#### Vaiheen 4 Tiedostorakenteet

- `Engine/GameEngine.cs` (Pelitilan keskitetty hallinta)

#### Vaiheen 4 Kooditoteutus

```csharp
namespace ShippingGame.Engine;

using System;
using System.Collections.Generic;
using System.Linq;
using ShippingGame.Models;
using ShippingGame.Services;
using ShippingGame.Data;

public class GameEngine
{
    public Company PlayerCompany { get; }
    public List<CargoContract> MarketContracts { get; } = new();
    public DateTime CurrentDate { get; private set; }

    public GameEngine(string companyName, double initialCash)
    {
        var ports = PortRepository.GetAllPorts();
        var startingPort = ports.First(p => p.Id == "HEL");

        PlayerCompany = new Company(companyName, initialCash);
        
        // Lisätään aloituslaiva
        var initialShip = new Ship("SHIP-01", "MS Merikarhu", 2000, 14, 12.5, 400, startingPort);
        PlayerCompany.Ships.Add(initialShip);

        CurrentDate = new DateTime(2026, 1, 1);
        
        // Generoidaan alkusopimukset
        RefillMarketContracts();
    }

    public void AdvanceTime(int days)
    {
        for (int i = 0; i < days; i++)
        {
            TickOneDay();
        }
    }

    private void TickOneDay()
    {
        CurrentDate = CurrentDate.AddDays(1);

        // 1. Siirretään merellä olevia laivoja 24h eteenpäin ja vähennetään miehistökulut
        foreach (var ship in PlayerCompany.Ships)
        {
            PlayerCompany.TryDeductCash(ship.DailyCrewCost);

            if (ship.Status == ShipStatus.AtSea)
            {
                // Lasketaan polttoainekulutus 24 tunnilta
                double distanceToday = ship.SpeedKnots * 24;
                double fuelUsed = distanceToday * ship.FuelConsumptionLitersPerNm;
                double fuelCost = fuelUsed * 1.2; // 1.2 €/litra
                
                PlayerCompany.TryDeductCash(fuelCost);
                ship.AdvanceTravel(24);

                // Tarkistetaan saapumishetki
                if (ship.Status == ShipStatus.InPort)
                {
                    OnShipArrived(ship);
                }
            }
        }

        // 2. Täydennetään markkinoita tarvittaessa
        if (MarketContracts.Count < 5)
        {
            RefillMarketContracts();
        }
    }

    private void OnShipArrived(Ship ship)
    {
        // Rahdin purku ja palkkion maksu
        var deliveredContracts = ship.LoadedCargo
            .Where(c => c.Destination == ship.CurrentPort)
            .ToList();

        foreach (var cargo in deliveredContracts)
        {
            PlayerCompany.AddCash(cargo.Reward);
            ship.LoadedCargo.Remove(cargo);
        }
    }

    private void RefillMarketContracts()
    {
        var ports = PortRepository.GetAllPorts();
        while (MarketContracts.Count < 8)
        {
            MarketContracts.Add(ContractGenerator.GenerateContract(ports));
        }
    }
}
```

#### Vaiheen 4 Oppimissuositukset

- **Pelisilmukan deterministisyys**: Jokainen päivä (`TickOneDay()`) suorittaa asiat täsmällisessä järjestyksessä: Aika -> Kulut -> Liike -> Saapumiset -> Markkinat.
- **Tilaikkuna & Tapahtumat**: Tällä rakenteella käyttöliittymä voi kutsua `AdvanceTime(1)` tai `AdvanceTime(7)` ja näyttää sen jälkeen yhteenvedon tapahtumista.

---

### Vaihe 5: Käyttöliittymä ja Vuorovaikutus (PR #5)

#### Vaiheen 5 Tavoite

Toteuttaa selkeä, värikäs ja helppokäyttöinen tekstikäyttöliittymä, jolla pelaaja voi seurata tilaa ja tehdä päätöksiä.

#### Vaiheen 5 Tiedostorakenteet

- `UI/ConsoleUI.cs` (Näkymien tulostus ja valikkokomennot)
- `Program.cs` (Sovelluksen käynnistys ja pääsilmukka)

#### Vaiheen 5 Kooditoteutus

**`ConsoleUI.cs`**:

```csharp
namespace ShippingGame.UI;

using System;
using ShippingGame.Engine;
using ShippingGame.Models;

public class ConsoleUI
{
    private readonly GameEngine _engine;

    public ConsoleUI(GameEngine engine)
    {
        _engine = engine;
    }

    public void Run()
    {
        bool running = true;
        while (running)
        {
            Console.Clear();
            RenderHeader();
            RenderFleetStatus();
            RenderMenu();

            string? input = Console.ReadLine();
            switch (input)
            {
                case "1":
                    _engine.AdvanceTime(1);
                    break;
                case "2":
                    _engine.AdvanceTime(7);
                    break;
                case "3":
                    ShowMarketContracts();
                    break;
                case "4":
                    running = false;
                    break;
            }
        }
    }

    private void RenderHeader()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("====================================================");
        Console.WriteLine($"  SHIPPING GAME - {_engine.PlayerCompany.Name}");
        Console.WriteLine($"  Päivämäärä: {_engine.CurrentDate:yyyy-MM-dd} | Saldo: {_engine.PlayerCompany.Balance:N2} €");
        Console.WriteLine("====================================================");
        Console.ResetColor();
    }

    private void RenderFleetStatus()
    {
        Console.WriteLine("\nLAIVASTO:");
        foreach (var ship in _engine.PlayerCompany.Ships)
        {
            string statusStr = ship.Status switch
            {
                ShipStatus.InPort => $"⚓ Satamassa: {ship.CurrentPort.Name}",
                ShipStatus.AtSea => $"🌊 Merellä -> {ship.DestinationPort?.Name} ({ship.RemainingDistanceNm:N0} NM jäljellä)",
                _ => "Tuntematon"
            };

            Console.WriteLine($" - {ship.Name} [{ship.CapacityTons} t] | Tila: {statusStr}");
        }
    }

    private void RenderMenu()
    {
        Console.WriteLine("\nVALIKKO:");
        Console.WriteLine("1) Etene 1 päivä");
        Console.WriteLine("2) Etene 1 viikko (7 päivää)");
        Console.WriteLine("3) Selaa rahtimarkkinoita");
        Console.WriteLine("4) Lopeta peli");
        Console.Write("\nValinta: ");
    }

    private void ShowMarketContracts()
    {
        Console.Clear();
        Console.WriteLine("SAATAVILLA OLEVAT RAHTISOPIMUKSET:\n");
        for (int i = 0; i < _engine.MarketContracts.Count; i++)
        {
            var c = _engine.MarketContracts[i];
            Console.WriteLine($"{i + 1}. {c.CargoType} | {c.Origin.Name} -> {c.Destination.Name} | {c.WeightTons} t | Palkkio: {c.Reward:N0} €");
        }
        Console.WriteLine("\nPaina mitä tahansa näppäintä palataksesi...");
        Console.ReadKey();
    }
}
```

#### Vaiheen 5 Oppimissuositukset

- **Muotoilu**: `{_engine.PlayerCompany.Balance:N2}` muotoilee luvun tuhaterottimin ja 2 desimaalilla (esim. `150 000.00 €`).
- **Väritys**: `Console.ForegroundColor` ja `Console.ResetColor()` antavat ammattimaisen visuaalisen ilmeen ilman ulkoisia kirjastoja.

---

## 5. Verifiointi- ja Testaussuunnitelma

Jokainen kehitysvaihe varmistetaan ennen seuraavaan siirtymistä:

1. **Kääntäminen**: Varmistetaan koodin kääntyminen käskyllä `dotnet build`.
2. **Yksikkötestaus / Konsolikokeilu**:
   - PR1: Varmistetaan `DistanceCalculator`: Helsinki–Rotterdam etäisyyden sijoittuminen n. $700\dots 800 \text{ NM}$ välille.
   - PR2: Varmistetaan laivan liike ja polttoaineen kuluminen `AdvanceTravel()`-kutsun jälkeen.
   - PR3: Generoidaan 100 sopimusta ja varmistetaan ettei mikään sopimus osoita satamasta itseensä.
   - PR4: Simuloidaan 30 vuorokautta ja tarkistetaan, että saldo muuttuu oikein ja laivat saapuvat satamaan.
   - PR5: Manuaalinen pelitestaus konsoliliittymässä.

---

*Tämä suunnitelmadokumentti toimii toteutuksen ohjenuorana. Voit palata siihen jokaisessa toteutusvaiheessa!*
