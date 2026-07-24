# Pelin Arkkitehtuuri, Järjestelmät ja C#-Opas

Tämä dokumentti toimii pelin **arkkitehtuurin, suunnittelumallien ja C#-kielen oppimateriaalina**. Se säilyy projektin `docs/`-kansiossa viitedokumenttina, johon voit palata aina kun haluat syventää ymmärrystäsi C#:n rakenteista, pelimekaniikoista ja tulevista kehitysvaiheista.

---

## Sisällysluettelo

1. [Kokonaisarkkitehtuuri ja Dataflow](#1-kokonaisarkkitehtuuri-ja-dataflow)
2. [C#-Kielen Keskeiset Rakenneosat ja Suunnittelumallit](#2-c-kielen-keskeiset-rakenneosat-ja-suunnittelumallit)
   - [Record vs. Class vs. Struct](#record-vs-class-vs-struct)
   - [Kapselointi ja Ominaisuudet (Properties)](#kapselointi-ja-ominaisuudet-properties)
   - [LINQ ja Kokoelmat (List<T>, IReadOnlyList<T>)](#linq-ja-kokoelmat)
   - [Tilakoneet ja Enumit (Enums)](#tilakoneet-ja-enumit)
   - [Switch-Lausekkeet ja Pattern Matching](#switch-lausekkeet-ja-pattern-matching)
3. [Pelin 5 Pääsysteemiä ja Toteutusmallit](#3-pelin-5-pääsysteemiä-ja-toteutusmallit)
   - [Systeemi 1: Satama- ja Geometriajärjestelmä (PR #1)](#systeemi-1-satama--ja-geometriajärjestelmä)
   - [Systeemi 2: Laivasto ja Varustamon Talous (PR #2)](#systeemi-2-laivasto-ja-varustamon-talous)
   - [Systeemi 3: Rahtimarkkinat ja Sopimusgeneraattori (PR #3)](#systeemi-3-rahtimarkkinat-ja-sopimusgeneraattori)
   - [Systeemi 4: Simulaatiomoottori ja Vuorosilmukka (PR #4)](#systeemi-4-simulaatiomoottori-ja-vuorosilmukka)
   - [Systeemi 5: Käyttöliittymä ja Interaktio (PR #5)](#systeemi-5-käyttöliittymä-ja-interaktio)
4. [Sanasto ja Vertailu (TypeScript / Go / C#)](#4-sanasto-ja-vertailu)

---

## 1. Kokonaisarkkitehtuuri ja Dataflow

Peli on jaettu kolmeen pääkerrokseen (*Layered Architecture*):

```mermaid
graph TD
    UI[1. UI Layer / ConsoleUI] --> Engine[2. Simulation Engine / GameEngine]
    Engine --> Models[3. Domain Models: Ship, Port, Cargo, Company]
    Engine --> Services[Domain Services: DistanceCalculator, ContractGenerator]
    Services --> Data[Data Access: PortRepository]
```

### Luokkakaavio ja Riippuvuudet

```mermaid
classDiagram
    class Company {
        +string Name
        +double Balance
        +List~Ship~ Ships
        +List~CargoContract~ ActiveContracts
        +AddCash(amount)
        +DeductCash(amount)
    }

    class Ship {
        +string Id
        +string Name
        +double CapacityTons
        +double SpeedKnots
        +double FuelConsumptionPerNm
        +Port CurrentPort
        +Port? DestinationPort
        +double DistanceRemainingNm
        +ShipStatus Status
        +List~CargoContract~ LoadedCargo
        +AssignDestination(targetPort, distanceNm)
        +AdvanceSeaTravel(hoursAtSea)
    }

    class Port {
        +string Id
        +string Name
        +string Country
        +double Latitude
        +double Longitude
    }

    class CargoContract {
        +Guid Id
        +string Description
        +Port Origin
        +Port Destination
        +double WeightTons
        +double Reward
        +int DeadlineDays
        +ContractStatus Status
    }

    Company "1" *-- "*" Ship : omistaa
    Company "1" *-- "*" CargoContract : hallinnoi
    Ship "*" o-- "1" Port : sijaitsee / matkalla
    Ship "1" *-- "*" CargoContract : kuljettaa
    CargoContract "*" o-- "2" Port : reitti
```

---

## 2. C#-Kielen Keskeiset Rakenneosat ja Suunnittelumallit

### Record vs. Class vs. Struct

C#:ssa on kolme tapaa määritellä omia tietotyyppejä. Jokaisella on tietty rooli pelisuunnittelussa:

| Tyyppi | Arvo/Viite | Immutaapeli? | Käyttökohde pelissämme |
| :--- | :--- | :--- | :--- |
| **`record`** | Viitetyyppi (*Value equality*) | Kyllä (`init`) | **Datan kantajat** kuten `Port`, `CargoContract` |
| **`class`** | Viitetyyppi | Ei (Mutable) | **Tilalliset oliot** kuten `Ship`, `Company`, `GameEngine` |
| **`struct`** | Arvotyyppi (*Value type*) | Voi olla | Pienet matemaattiset arvot (esim. koordinaatti `struct Coordinates`) |

#### Miksi `record` on erinomainen `Port`-luokalle?

```csharp
// Positional record: Luo automaattisesti kentät, konstruktorin ja arvo-pohjaisen Equals()-vertailun
public record Port(string Id, string Name, string Country, double Latitude, double Longitude);

// Nyt kaksi eri oliota, joilla on samat arvot, ovat yhtä suuria (Equal):
var p1 = new Port("ROT", "Rotterdam", "Hollanti", 51.95, 4.14);
var p2 = new Port("ROT", "Rotterdam", "Hollanti", 51.95, 4.14);
bool isEqual = (p1 == p2); // true C#:n recordilla! (tavallisella classilla tämä olisi false)
```

---

### Kapselointi ja Ominaisuudet (Properties)

C#:ssa ei tarvitse kirjoittaa käsin `getAmount()` ja `setAmount()` -metodeja. Sen sijaan käytetään **Properties**-ominaisuuksia:

```csharp
public class Company
{
    // Nimi voidaan asettaa vain luonnissa (get + init)
    public string Name { get; init; }

    // Saldoa voi lukea kuka vain (public get), 
    // mutta muokata vain luokan sisältä käsin (private set)
    public double Balance { get; private set; }

    public Company(string name, double initialBalance)
    {
        Name = name;
        Balance = initialBalance;
    }

    // Hallittu tilanmuutos metodin kautta (Kapselointi)
    public bool TryDeductCash(double amount)
    {
        if (amount > Balance) return false; // Ei riittävästi rahaa
        Balance -= amount;
        return true;
    }
}
```

---

### LINQ ja Kokoelmat

**LINQ** (*Language Integrated Query*) on C#:n tehokkain työkalu tietojen suodattamiseen, hakuun ja muuntamiseen. Se vastaa TypeScriptin `.filter()`, `.map()`, `.reduce()` -metodeja.

#### Esimerkkejä pelistämme

```csharp
using System.Linq;

// 1. Suodatetaan vain vapaana olevat rahtisopimukset (vastaa TS: .filter())
var availableContracts = contracts.Where(c => c.Status == ContractStatus.Available).ToList();

// 2. Haetaan laiva Id:n perusteella (vastaa TS: .find())
var ship = ships.FirstOrDefault(s => s.Id == "SHIP-001");

// 3. Lasketaan laivastossa olevien kaikkien laivojen yhteiskantavuus (vastaa TS: .reduce())
double totalCapacity = ships.Sum(s => s.CapacityTons);

// 4. Järjestetään rahdit palkkion mukaan laskevasti (vastaa TS: .sort())
var lucrativeContracts = contracts.OrderByDescending(c => c.Reward).ToList();
```

---

### Tilakoneet ja Enumit

Laivoilla ja sopimuksilla on selkeät tilat. Enumit tekevät koodista tyyppiturvallisen ilman merkkijonovahinkoja ("in_port" vs "IN_PORT").

```csharp
public enum ShipStatus
{
    InPort,      // Satamassa, valmiina lastattavaksi
    AtSea,       // Merellä matkalla kohdesatamaan
    Maintenance  // Telakalla huollettavana
}

public enum ContractStatus
{
    Available,   // Markkinoilla tarjolla
    Accepted,    // Pelaajan hyväksymä (odotetaan lastausta)
    InTransit,   // Laivassa matkalla
    Delivered,   // Perillä, palkkio maksettu
    Expired      // Myöhästynyt / vanhentunut
}
```

---

### Switch-Lausekkeet ja Pattern Matching

C# 8+ loi tiiviin `switch`-expression-syntaksin, joka toimii erinomaisesti pelimekaniikan tilasiirtymissä ja tekstien muotoilussa:

```csharp
public static string GetStatusBadge(ShipStatus status) => status switch
{
    ShipStatus.InPort => "⚓ Satamassa",
    ShipStatus.AtSea => "🌊 Merellä",
    ShipStatus.Maintenance => "🛠️ Telakalla",
    _ => "Tuntematon" // Oletushaarautuma (default)
};
```

---

## 3. Pelin 5 Pääsysteemiä ja Toteutusmallit

### Systeemi 1: Satama- ja Geometriajärjestelmä (PR #1)

* **Tarkoitus**: Ylläpitää tietoa maailman satamista ja niiden pituus-/leveysasteista.
- **Matematiikka**: Haversine-kaava laskee maapallon kaarta pitkin lyhimmän etäisyyden merimaileina (`NM`).
- **Rakenne**:
  - `Port.cs`: Datamalli.
  - `DistanceCalculator.cs`: Pure math utility (`static class`).
  - `PortRepository.cs`: Satamadatan tarjoaja.

---

### Systeemi 2: Laivasto ja Varustamon Talous (PR #2)

* **Tarkoitus**: Mallintaa laivat, polttoaineenkulutus, nopeus ja yhtiön taloustili.
- **Mekaniikka**:
  - Polttoainekulut: $\text{Kulutus (litraa)} = \text{Matka (NM)} \times \text{Kulutuskerroin}$.
  - Päivittäiset miehistökulut vähennetään aina kun pelikello etenee.
- **Rakenne**:
  - `Ship.cs`: Laivan tilakone ja liike.
  - `Company.cs`: Saldo ja laivaston omistajuus.

---

### Systeemi 3: Rahtimarkkinat ja Sopimusgeneraattori (PR #3)

* **Tarkoitus**: Generoida satamien välille dynaamisia rahtisopimuksia kysynnän ja tarjonnan mukaan.
- **Mekaniikka**:
  - Sopimuksella on eräpäivä (esim. 14 vrk).
  - Viivästyksestä aiheutuu sakko tai rahdin raukeaminen.
- **Rakenne**:
  - `CargoContract.cs`: Sopimusolio (`Guid` univormuna avaimena).
  - `ContractGenerator.cs`: Arpoo satamat, rahtimäärät ($100\dots 5000\text{ t}$) and korvauksen etäisyyden perusteella.

---

### Systeemi 4: Simulaatiomoottori ja Vuorosilmukka (PR #4)

* **Tarkoitus**: Pyörittää peliaikaa eteenpäin per päivä (`Tick()`).
- **Tapahtumasilmukka päivittäin**:
  1. Siirrä `AtSea`-tilassa olevia laivoja eteenpäin: $\text{Matka vuorokaudessa} = \text{Nopeus (solmua)} \times 24\text{ h}$.
  2. Tarkista saapuvatko laivat perille kohdesatamaan.
  3. Laske päivittäiset miehistökulut laivoista.
  4. Vähennä rahtisopimusten eräpäiviä.
  5. Generoi tarvittaessa uusia rahteja markkinoille.

---

### Systeemi 5: Käyttöliittymä ja Interaktio (PR #5)

* **Tarkoitus**: Tarjota selkeä teksti-UI, jossa on värikkäät tilaikkunat, taulukot ja komentovalikko.
- **Ominaisuudet**:
  - `Console.ForegroundColor`: Tulosteen värjäys.
  - Merkkijonomuotoutus: `{balance:C0}` (Valuutta) tai `{dist:N0} NM` (Tuhaterottimet).

---

## 4. Sanasto ja Vertailu (TypeScript / Go / C#)

Tämä taulukko auttaa hahmottamaan C#:n käsitteitä aiempien kielikokemustesi kautta:

| Käsite | C# | TypeScript | Go |
| :--- | :--- | :--- | :--- |
| **Datakantaja (Immutaapeli)** | `public record Port(...)` | `type Port = Readonly<{...}>` | `type Port struct` |
| **Riippuvuuden tuonti** | `using ShippingGame.Models;` | `import { Port } from './Models'` | `import "shipping_game/models"` |
| **Nimiavaruus / Paketti** | `namespace ShippingGame.Services;` | (Ei suoraa vastinetta) | `package services` |
| **Konstruktori** | `public Ship(string name) { ... }` | `constructor(name: string) { ... }` | `func NewShip(name string) *Ship` |
| **Tyhjä-arvon turva** | `Port? destination` (`Nullable`) | `destination?: Port \| null` | `*Port` (nil-osoitin) |
| **Lambda / Arrow-funktio** | `x => x.Capacity` | `x => x.capacity` | `func(x Ship) float64` |
| **Lista suodatus** | `list.Where(x => x.IsActive)` | `list.filter(x => x.isActive)` | (Manuaalinen `for`-silmukka) |

---

*Tämä dokumentti päivittyy ja syvenee peliprojektin edetessä!*
