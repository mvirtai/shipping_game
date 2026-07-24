# Pelin Geometria ja Matematiikka: Oppimateriaali ja Mekaniikat

Tämä dokumentti avaa pelin mekaniikkojen taustalla vaikuttavan matematiikan ja geometrian selkeästi ja vaiheittain. Jos koulun geometriatunneista on jo aikaa, ei hätää! Tämä opas on suunniteltu havainnollistamaan kaikki käsitteet arkijärjellä, visuaalisilla kuvilla ja esimerkeillä.

---

## Sisällysluettelo

1. [Maantieteellinen koordinaattijärjestelmä](#1-maantieteellinen-koordinaattijärjestelmä)
2. [Asteet vs. Radiaanit (Miksi tietokone laskee eri tavalla?)](#2-asteet-vs-radiaanit)
3. [2D-kartta vs. 3D-pallo (Miksi Pythagoraan lause ei yksin riitä?)](#3-2d-kartta-vs-3d-pallo)
4. [Haversine-kaava: Miten etäisyys lasketaan koodissa](#4-haversine-kaava-miten-etäisyys-lasketaan-koodissa)
5. [Merenkulun muut mekaniikat: Nopeus, Suuntima ja Reitinhaku](#5-merenkulun-muut-mekaniikat)

---

## 1. Maantieteellinen koordinaattijärjestelmä

Maapallo on pyöreä kappale (lähes täydellinen pallo), ja minkä tahansa paikan sijainti ilmaistaan kahdella kulmalla: **Leveysasteella** (Latitude) ja **Pituusasteella** (Longitude).

```
                 Pohjoisnapa (+90°)
                     |
         +-----------+-----------+
        /            |            \
       /   Leveysaste| (Lat)       \
      |   --- --- ---+--- --- ---   | <-- Päiväntasaaja (0°)
       \             |             /
        \            |            /
         +-----------+-----------+
                     |
                  Etelänapa (-90°)

              Pituusaste (Lon):
         Länsi (-180°) <-> Itä (+180°)
```

* **Leveysaste (Latitude / $\text{lat}$)**:
  * Kertoo kuinka kaukana paikka on päiväntasaajalta pohjoiseen tai etelään.
  * Vaihteluväli: **$-90^\circ$ (Etelänapa)** $\dots$ **$0^\circ$ (Päiväntasaaja)** $\dots$ **$+90^\circ$ (Pohjoisnapa)**.
* **Pituusaste (Longitude / $\text{lon}$)**:
  * Kertoo kuinka kaukana paikka on nollameridiaanista (Lontoon Greenwich) itään tai länteen.
  * Vaihteluväli: **$-180^\circ$ (Länsi)** $\dots$ **$0^\circ$ (Greenwich)** $\dots$ **$+180^\circ$ (Itä)**.

---

## 2. Asteet vs. Radiaanit

Arkielämässä mitataan kulmia **asteina** ($0^\circ \dots 360^\circ$). Koko ympyrä on $360^\circ$ ja suora kulma on $90^\circ$.

Tietokoneet ja ohjelmointikielten trigonometriset funktiot (kuten C#:n `Math.Sin` ja `Math.Cos`) vaativat kulman **radiaaneina**.

### Mikä on radiaani?

Kuvittele ympyrä, jonka säde on $R = 1$. Jos kävelet ympyrän kaarta pitkin säteen $R$ verran, muodostuva kulma on täsmälleen **1 radiaani** ($\approx 57,3^\circ$).

```
         Ympyrän kehä = 2 * π * R

                 *   *
              *         *  <- Kaaren pituus = R
            *    \ 1 rad  *
           *      \       *
          *________\_______*
                  R
```

* **Koko ympyrä ($360^\circ$)** = $2\pi$ radiaania ($\approx 6,283$ rad)
* **Puoliympyrä ($180^\circ$)** = $\pi$ radiaania ($\approx 3,14159$ rad)
* **Suora kulma ($90^\circ$)** = $\frac{\pi}{2}$ radiaania ($\approx 1,57$ rad)

### Asteiden muuttaminen radiaaneiksi C#-koodissa

Seuraava yksinkertainen suhde muuntaa asteet radiaaneiksi:
$$\text{radiaanit} = \text{asteet} \times \left(\frac{\pi}{180^\circ}\right)$$

Luokassa [DistanceCalculator.cs](file:///home/vivaldev/code/shipping_game/ShippingGame/Services/DistanceCalculator.cs) tämä on toteutettu metodina:

```csharp
private static double ToRadians(double degrees)
{
    return degrees * (Math.PI / 180.0);
}
```

---

## 3. 2D-kartta vs. 3D-pallo

Peruskoulusta tuttu **Pythagoraan lause** sanoo suorakulmaiselle kolmiolle:
$$a^2 + b^2 = c^2 \implies c = \sqrt{a^2 + b^2}$$

```
                (x2, y2)
                /|
               / |
        c = ? /  | b = (y2 - y1)
             /   |
            /____|
     (x1, y1)  a = (x2 - x1)
```

### Miksi Pythagoraan lause ei toimi suoraan koordinaateille maapallolla?

1. **Maapallo ei ole litteä ruudukko:**
   Pituusasteiden välinen etäisyys kilometreinä supistuu kohti napoja mentäessä. Päiväntasaajalla $1^\circ$ pituusastetta on noin $111 \text{ km}$, mutta Suomen korkeudella ($60^\circ\text{ N}$) sama $1^\circ$ pituusastetta on enää noin $55.5 \text{ km}$!
2. **Pinnan kaarevuus:**
   Kaksi pistettä pallon pinnalla yhdistävä lyhin reitti ei ole suora viiva 2D-kartalla, vaan niin sanottu **Isoympyrä** (*Great Circle*). Isoympyrä on ympyrä, jonka keskipiste on sama kuin maapallon keskipiste.

---

## 4. Haversine-kaava: Miten etäisyys lasketaan koodissa

Haversine-kaava laskee kanden koordinaattipisteen välisen **lyhimmän kaaren pituuden** pallon pinnalla.

Luokan [DistanceCalculator.cs](file:///home/vivaldev/code/shipping_game/ShippingGame/Services/DistanceCalculator.cs) koodi suorittaa laskennan neljässä päävaiheessa:

```mermaid
graph TD
    A[Syötä koordinaatit: lat1, lon1, lat2, lon2] --> B[1. Muunna kulmat radiaaneiksi ToRadians]
    B --> C[2. Laskea erotukset dLat ja dLon]
    C --> D[3. Laske soinnun neliö a Haversine-funktiolla]
    D --> E[4. Laske keskuskulma c radianeina Atan2]
    E --> F[5. Kerro Maapallon säteellä R: Result NM]
```

### Vaihe vaiheelta -määritelmä

#### 1. Kulmien erotukset radiaaneina

$$\Delta\text{lat} = \text{ToRadians}(\text{lat}_2 - \text{lat}_1)$$
$$\Delta\text{lon} = \text{ToRadians}(\text{lon}_2 - \text{lon}_1)$$

#### 2. Suoran soinnun pituuden neliö $a$ pallon sisällä

Haversine-kaavan ydin on arvo $a$, joka kertoo suoran 3D-etäisyyden neliön suhteessa pallon säteeseen:
$$a = \sin^2\left(\frac{\Delta\text{lat}}{2}\right) + \cos(\text{lat}_1) \cdot \cos(\text{lat}_2) \cdot \sin^2\left(\frac{\Delta\text{lon}}{2}\right)$$

C#-koodina:

```csharp
double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) + 
           Math.Cos(rLat1) * Math.Cos(rLat2) *
           Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
```

#### 3. Keskuskulma $c$ (radiaaneina)

Kulma $c$ kertoo, kuinka suuren kulman reitti muodostaa suoraan maapallon ytimestä katsottuna:
$$c = 2 \cdot \text{atan2}\left(\sqrt{a}, \sqrt{1-a}\right)$$

C#-koodina:

```csharp
double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
```

#### 4. Etäisyys merimaileina ($d$)

Tulos saadaan kertomalla keskuskulma maapallon säteellä $R$:
$$d = R \cdot c$$

Merimaileille maapallon keskisäde on **$R = 3440,065 \text{ NM}$**.

---

## 5. Merenkulun muut mekaniikat

Tässä osiossa tarkastellaan muita pelimekaniikkaan liittyviä suositeltavia ja käytettäviä kaavoja.

### A. Merimaili (NM) ja Solmu (Knot)

* **Merimaili (Nautical Mile, NM)**: Historiallisesti 1 merimaili määriteltiin täsmälleen **yhden leveysasteminuutin** ($1/60$ astetta) pituudeksi maapallon pinnalla ($1 \text{ NM} = 1,852 \text{ km}$).
* **Solmu (Knot, kn)**: Aluksen nopeusyksikkö merenkulussa. **$1 \text{ solmu} = 1 \text{ merimaili tunnissa}$**.
  
$$\text{Matka-aika (tuntia)} = \frac{\text{Etäisyys (NM)}}{\text{Nopeus (solmua)}}$$

*Esimerkki*: Jos alus kulkee $15 \text{ solmun}$ nopeudella $600 \text{ NM}$ matkan:
$$\text{Aika} = \frac{600 \text{ NM}}{15 \text{ solmua}} = 40 \text{ tuntia}$$

---

### B. Aluksen Suuntima (Bearing / Heading)

Lähdettäessä satamasta A kohti satamaa B aluksen keulan täytyy osoittaa tiettyyn kompassisuuntaan ($0^\circ \dots 360^\circ$, missä $0^\circ$ = Pohjoinen, $90^\circ$ = Itä, $180^\circ$ = Etelä, $270^\circ$ = Länsi).

Alkusuuntima $\theta$ lasketaan kaavalla:
$$\theta = \text{atan2}\left(\sin(\Delta\text{lon}) \cdot \cos(\text{lat}_2), \ \cos(\text{lat}_1) \cdot \sin(\text{lat}_2) - \sin(\text{lat}_1) \cdot \cos(\text{lat}_2) \cdot \cos(\Delta\text{lon})\right)$$

*(Tulos muunnetaan radianeista asteiksi ja normitetaan välille $0^\circ \dots 360^\circ$).*

---

### C. Reitinhaku maamassojen ohi (Graph / A*)

Haversine-kaava laskee niin kutsutun **linnuntietä** kulkevan suoran kaaren.

Pelimiekaniikassa:

1. **Suora Haversine**: Käytetään helppoon ja nopeaan polttoaineen/matkan arviointiin tai kun alus kulkee avomerellä ilman maa-esteitä.
2. **Reittiverkosto (A*-algoritmi)**: Kun laiva ei voi purjehtia mantereen läpi (esim. Lontoosta Tokioon), pelissä käytetään verkkosolmuja (reittipisteitä merellä) ja Haversine-kaavaa laskemaan verkkosolmujen väliset etäisyydet verkostossa.
