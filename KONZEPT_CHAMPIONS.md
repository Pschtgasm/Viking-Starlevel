# Konzept: Champion-Ereignisse (Viking's Starlevel 1.2.0)

## Idee
Ab und zu erscheint ein **Champion**, ein benannter Elite-Gegner mit 10 Sternen und 3 Eigenschaften. Er ist selten, deutlich stärker als normale Sterngegner und lohnt sich wegen garantierter, guter Beute. Spieler in der Nähe werden gewarnt, und der Champion ist auf der Karte markiert. So wird jede Begegnung zu einem kleinen Ereignis.

Beispiele:
- **Grimbart der Verfluchte** – Troll, Feurig + Blutsaugend + Unaufhaltsam
- **Skadi Eisherz** – Wolf, Eisig + Flink + Rudelführer
- **Ulfr Knochenbrecher** – Draugr-Elite, Durchschlagend + Berserker + Geschützt

---

## 1. Wann erscheint ein Champion?

Kein eigenes Spawnen: Ein Champion entsteht aus einem **normal gespawnten Gegner**, wenn dieser gewürfelt wird (`EliteCreature.Roll`, nur beim Besitzer, einmalig).

Bedingungen (alle müssen erfüllt sein):
- Gegner ist erlaubt (kein Boss, nicht zahm, nicht ausgeschlossen, kein beschworener Helfer).
- **Chance pro Gegner** `ChampionChance` (Standard 0,2 %), skaliert mit der Schwierigkeit (VeryEasy ×0,5 … VeryHard ×2).
- **Mindest-Fortschritt:** erst ab dem 2. Biom bzw. nach dem ersten Boss (`ChampionMinBosses`, Standard 1). Auf der Wiese am Anfang gibt es keine Champions.
- **Abstand:** mindestens `ChampionMinDistance` (Standard 300 m) vom Weltmittelpunkt und nicht in einer Spielerbasis (Station/Werkbank in der Nähe, wie Vanilla `EffectArea.Type.PlayerBase`).
- **Abklingzeit pro Welt:** höchstens ein Champion alle `ChampionCooldownDays` Spieltage (Standard 3). Gespeichert als Zeitstempel in einem Welt-Schlüssel (`ZoneSystem` Global Key oder eigener ZDO), damit es auch auf dem Server gilt.
- **Höchstens ein Champion gleichzeitig** in der geladenen Welt.

Optional (Config): `ChampionOnlyAtNight` – Champions nur nachts, für mehr Stimmung.

## 1a. Welche Gegner können Champion werden?

Nur **richtige Kampfgegner**, die groß genug für einen Auftritt sind (jeder bekommt eine eigene Champion-Trophäe). Die Liste steht in der Config (`AllowedCreatures`, Prefab-Namen, kommagetrennt) und kann erweitert werden.

| Biom | Gegner (Prefab) |
|---|---|
| Wiesen | Wildschwein `Boar`, Neck `Neck`, Grauzwerg `Greydwarf` |
| Schwarzwald | Grauzwerg-Rohling `Greydwarf_Elite`, Grauzwerg-Schamane `Greydwarf_Shaman`, Troll `Troll`, Skelett `Skeleton`, Bär `Bjorn` |
| Sumpf | Draugr `Draugr`, Draugr-Elite `Draugr_Elite`, Abscheulichkeit `Abomination`, Totengeist `Wraith`, Schleimer `BlobElite` |
| Berge | Wolf `Wolf`, Fenring `Fenring`, Kultist `Fenring_Cultist`, Steingolem `StoneGolem`, Ulv `Ulv`, Drache `Hatchling` |
| Ebenen | Fuling `Goblin`, Fuling-Berserker `GoblinBrute`, Fuling-Schamane `GoblinShaman`, Lox `Lox`, Wucherung `BlobTar`, Scheusal `Unbjorn` |
| Nebellande | Sucher `Seeker`, Sucher-Soldat `SeekerBrute`, Gjall `Gjall` |
| Aschlande | Verkohlter Krieger `Charred_Melee`, Verkohlter Schütze `Charred_Archer`, Verkohlter Hexer `Charred_Mage`, Morgen `Morgen`, Gefallene Walküre `FallenValkyrie`, Asksvin `Asksvin` |
| Meer (optional, `AllowSea`, Standard aus) | Seeschlange `Serpent`, Knochenschlund `BonemawSerpent` |

**Nicht erlaubt:**
- Bosse und Mini-Bosse (sind schon besonders).
- Harmlose Tiere: Hirsch, Hase, Huhn, Fische, Möwen.
- Winzige oder Schwarm-Gegner, die schneller sterben als man den Namen liest: Grauling, Egel, Surtling, Schleim, Fledermaus, Todesmücke, Zecke, Lavaschleim, Geier, Verkohlter Zappler.
- Neutrale Gegner, die man nicht angreifen soll: Zwerge (Dvergr).
- Beschworene Helfer und gezähmte Tiere.

Prefab-Namen beim Umsetzen per `vsl_spawn` (TAB-Vervollständigung) im Spiel prüfen.

## 2. Wie stark ist er?

- **Immer 10 Sterne** (bzw. `Difficulty.MaxStars`, bei VeryEasy also 5).
- **Genau 3 Eigenschaften**, zufällig, aber mit Regeln: höchstens ein Element, nie Spaltend + Rudelführer zusammen (falls Spaltend später kommt).
- **Extra Leben** `ChampionHealthBonus` (Standard +100 % zusätzlich zu den Sternen).
- **Größe** ×1,15, damit man ihn schon von weitem erkennt.
- Rudelführer-Helfer eines Champions sind normale 2–3-Sterne-Gegner, keine Champions.

## 3. Name

Der Name wird beim Würfeln aus drei Teilen gebaut und im ZDO gespeichert, damit alle Spieler denselben Namen sehen:

- **Vorname** (nordisch, nach Geschlecht egal): Grimbart, Skadi, Ulfr, Hrafna, Bjarki, Sigrun, Thorvald, Ylva, Kolbeinn, Ragna …
- **Beiname**, passend zur stärksten Eigenschaft:
  - Feurig → „Glutherz“ / „the Emberheart“
  - Eisig → „Eisherz“ / „the Frostborn“
  - Giftig → „Sumpfatem“ / „the Bogbreath“
  - Blitzend → „Donnerfaust“ / „the Thunderfist“
  - Blutsaugend → „der Blutdurstige“ / „the Bloodthirsty“
  - Berserker → „der Rasende“ / „the Raging“
  - Unaufhaltsam → „Felsenbrecher“ / „the Unbroken“
  - … eine Liste für alle 16 Eigenschaften
- **Anzeige:** „Grimbart Glutherz (Troll)“ – der Gegnertyp bleibt in Klammern sichtbar.

Deutsch/Englisch je nach Spielsprache wie bei den Eigenschaften (`Affixes.German`).

## 4. Aussehen und Anzeige

- **Lebensbalken:** Name in **Gold**, davor eine kleine **Krone** als neues Symbol (`Icons/Champion.png`, gezeichnet wie die Eigenschafts-Symbole), danach die 10 violetten Sterne und die 3 Symbole.
- **Aura:** goldener Lichtschein zusätzlich zum Eigenschafts-Leuchten und ein langsam aufsteigender goldener Funkenregen (eigenes Partikelsystem wie beim Explosions-Orb).
- **Legende im Kompendium:** neuer Abschnitt „Champions“ mit Krone und kurzer Erklärung.

## 5. Ankündigung und Karte

- **Nachricht beim Erscheinen** an alle Spieler im Umkreis von `ChampionAnnounceRadius` (Standard 150 m), mittig im Bild wie Vanilla-Ereignisse:
  „Ein Champion ist erwacht: Grimbart Glutherz!“ / „A champion has awoken: Grimbart the Emberheart!“
  Dazu ein tiefer Hornstoß (Vanilla-Sound, z. B. der Ereignis-Ton von Raids).
- **Kartenmarkierung:** Totenkopf-Pin mit Namen auf der Karte aller Spieler in der Nähe. Umsetzung: Der Besitzer schickt per RPC `VSL_Champion` Position + Name an alle; jeder Client setzt einen lokalen, nicht gespeicherten Pin. Der Pin folgt dem Champion grob (alle paar Sekunden aktualisiert, solange er geladen ist) und verschwindet bei seinem Tod.
- **Nachricht beim Tod:** „Grimbart Glutherz wurde von Pscht besiegt!“ an alle Spieler in der Nähe.

## 5a. Verschwinden (entschieden)

Ein Champion bleibt nicht ewig in der Welt:
- Wird er `ChampionVanishMinutes` (Standard 45 Minuten Echtzeit, ≈ 1,5 Spieltage) **nicht angegriffen** und ist **kein Spieler im Umkreis von 30 m**, verschwindet er.
- Abschied: dunkler Rauch und Funken an seiner Stelle, Nachricht an Spieler im Ankündigungs-Umkreis: „Grimbart Glutherz ist in den Nebel zurückgekehrt …“ / „Grimbart the Emberheart has vanished into the mist …“. Der Kartenpin wird entfernt.
- Kein Loot, die Abklingzeit der Welt läuft trotzdem.
- Jeder Treffer setzt die Zeit zurück. Der Zeitpunkt des letzten Treffers steht im ZDO (`vsl_champhit`), damit es auch nach einem Besitzerwechsel stimmt.
- Wird die Zone entladen (alle Spieler weit weg), zählt die Zeit nicht weiter; beim nächsten Laden wird geprüft, ob die Zeit schon abgelaufen ist.

## 6. Belohnung

Garantiert, zusätzlich zur normalen (bereits erhöhten) Beute:
- **Champion-Trophäe (eigenes Item pro Gegnertyp, entschieden):** für jeden erlaubten Gegner eine eigene Trophäe, z. B. `VSL_ChampionTrophy_Troll`.
  - **Aussehen:** der Kopf des Gegners mit kleiner **Goldkrone** auf einer runden Holzplakette mit Eisenrand, Nieten, Goldkante und **violett leuchtendem Runenstein**. Alle Trophäen bilden so eine einheitliche Sammlung.
  - **Bilder und 3D-Modelle:** Bild per Prompt (siehe `PROMPTS_CHAMPION_TROPHAEEN.md`), daraus 3D-Modell mit **Tripo** (Image to 3D, ca. 5 000 Polygone, Textur 1024, Export GLB). Ablage in `Trophaeen/<Prefab>.png` und `Trophaeen/<Prefab>.glb`.
  - **Umgesetzt (Weg 3):** Die KI-Bilder trafen die Valheim-Gegner nicht genau genug. Darum nur noch eine gemeinsame Plakette (aus dem Gjall-Modell geschnitten, `tools/make_plaque.py`), davor der echte Kopf der Vanilla-Trophäe. Die Bilder bleiben als Inventar-Symbole.
  - **Einbau:** Modelle als AssetBundle (Unity) oder zur Laufzeit geladen (GLB→Mesh); Basis-Prefab per Jötunn aus einer Vanilla-Trophäe geklont (Physik, Gegenstandsständer, Ablegen), Vanilla-Mesh ersetzt. Inventar-Symbol aus dem Bild freigestellt (256×256).
  - **Fehlt** für einen Gegner noch das Modell, fällt eine **goldene Kopie der Vanilla-Trophäe** ein, damit das Feature auch mit unvollständiger Sammlung funktioniert.
  - **Name und Tooltip:** „Champion-Trophäe: Troll“ / „Champion's Trophy: Troll“. Im Tooltip der **Name des Champions und der Tag des Sieges** („Grimbart Glutherz, besiegt an Tag 42“), gespeichert in `ItemData.m_customData`.
  - **Aufhängen:** am Gegenstandsständer; beim Draufschauen erscheint der Champion-Name.
  - Nicht stapelbar, Gewicht 2, Wert (Händler) 0 – zum Sammeln gedacht.

Weitere Belohnungen:
- **Biom-Schatz:** Münzen (Standard 50–150, steigt mit dem Biom) und 1–3 wertvolle Materialien des Bioms (z. B. Silber in den Bergen, Schwarzmetall in den Ebenen).
- **EpicLoot (falls installiert):** feste 3 Zusatzwürfe statt der normalen Formel, optional ein Wurf mit garantierter Mindestseltenheit „Epic“ (EpicLoot-API `RollLootNoTableWithSpecifics` prüfen).
- **Kompendium-Statistik (später, Idee 13):** „Besiegte Champions“ mit Namen.

## 7. Mehrspieler

- Würfeln nur beim Besitzer (wie bisher). Neue ZDO-Schlüssel:
  - `vsl_champ` (bool), `vsl_champname` (string, gespeicherte Bausteine statt fertigem Text, damit jeder Spieler ihn in seiner Sprache sieht: z. B. `"3|7"` = Vorname 3, Beiname 7)
- Abklingzeit und „nur einer gleichzeitig“ beim Server prüfen (ZDOMan-Suche nach `vsl_champ` bzw. Welt-Schlüssel).
- Nachricht und Kartenpin per RPC an alle, jeder Client entscheidet selbst über den Umkreis.
- Alle Werte in `7 - Champions` sind `IsAdminOnly` und servergesynct.

## 8. Config `7 - Champions`

| Wert | Standard | Bedeutung |
|---|---|---|
| `Enabled` | true | Champions an/aus |
| `Chance` | 0.002 | Chance pro gewürfeltem Gegner (0,2 %) |
| `MinBosses` | 1 | besiegte Bosse, bevor Champions erscheinen |
| `MinDistance` | 300 | Mindestabstand vom Weltmittelpunkt in m |
| `CooldownDays` | 3 | Spieltage zwischen zwei Champions pro Welt |
| `OnlyAtNight` | false | nur nachts |
| `HealthBonus` | 1.0 | zusätzliches Leben (+100 %) |
| `AnnounceRadius` | 150 | Umkreis für Nachricht und Kartenpin |
| `MapPin` | true | Kartenmarkierung an/aus |
| `CoinsMin` / `CoinsMax` | 50 / 150 | Münzen im Wiesen-Biom, steigt pro Biom |
| `EpicLootRolls` | 3 | feste EpicLoot-Zusatzwürfe |
| `AllowedCreatures` | Liste aus 1a | Gegner, die Champion werden können |
| `AllowSea` | false | Seeschlangen als Champions |
| `VanishMinutes` | 45 | Minuten ohne Angriff, bis er verschwindet (0 = nie) |

## 9. Testbefehl

- `vsl_champion [Gegner]` – erzeugt sofort einen Champion vor dir (ignoriert Chance und Abklingzeit), z. B. `vsl_champion Troll`.
- `vsl_info` zeigt zusätzlich „Champion: Grimbart Glutherz“.

## 10. Umsetzung in Schritten

1. **Grundlage:** ZDO-Schlüssel, Würfeln mit Chance/Bedingungen, 10 Sterne + 3 Eigenschaften, Lebensbonus, Größe, Name, `vsl_champion`.
2. **Anzeige:** goldener Name + Krone am Lebensbalken, Aura, Legende.
3. **Ankündigung:** Nachricht, Horn, Kartenpin, Todesnachricht.
4. **Belohnung:** Champion-Trophäen pro Gegnertyp (echter Vanilla-Kopf auf Champion-Plakette, Name im Tooltip), Münzen + Biom-Material, EpicLoot-Würfe.
5. **Feinschliff:** Verschwinden nach Zeit ohne Angriff, Abklingzeit pro Welt, nur einer gleichzeitig, Nacht-Option, Übersetzung DE/EN, README-Abschnitt + Bild.

## Entschieden
- Champions **verschwinden** nach 45 Minuten ohne Angriff (Abschnitt 5a).
- **Eigene Champion-Trophäe pro Gegnertyp** mit Bild und Tripo-3D-Modell (Abschnitt 6, Prompts in `PROMPTS_CHAMPION_TROPHAEEN.md`).
- Erlaubte Gegner: Liste in Abschnitt 1a, Meer standardmäßig aus.

## Offene Fragen
- Wie selten genau? 0,2 % pro Gegner ergibt grob einen Champion pro 1–2 Spielabenden – im Spiel ausprobieren und anpassen.
