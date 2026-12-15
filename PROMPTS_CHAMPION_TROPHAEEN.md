# Prompts: Champion-Trophäen (eine pro Gegnertyp)

Für jeden Gegner, der Champion werden kann, gibt es eine eigene Trophäe: den **Kopf des Gegners mit kleiner Goldkrone auf einer runden Holzplakette** mit Eisenrand und violett leuchtendem Runenstein. Alle Trophäen sehen dadurch wie eine Sammlung aus, aber jede ist eindeutig.

**Ablauf pro Trophäe**
1. Bild mit dem Prompt erzeugen (gleicher Bildgenerator für alle, damit der Stil passt).
2. Bild in **Tripo** (Image to 3D) hochladen → 3D-Modell.
3. Bild und Modell in `C:\mods\VikingsStarlevel\Trophaeen\` ablegen, Dateiname = Prefab-Name, z. B. `Troll.png`, `Troll.glb`.
4. Ich schneide aus dem Bild das Inventar-Symbol (256×256, freigestellt) und baue das Modell ins Spiel ein.

**Tripo-Einstellungen**
- Image to 3D, Stil: Original / kein Cartoon-Filter.
- **Polygone begrenzen:** Face Limit etwa **5 000** (Smart Low Poly, falls angeboten). Bei 37 Trophäen bleibt der Mod sonst nicht klein.
- **Textur:** 1024 px (2048 ist unnötig, die Trophäe ist klein).
- **Export:** **GLB** (Modell + Textur in einer Datei). Falls GLB nicht geht: OBJ mit MTL und PNG-Textur.
- Ausrichtung: Plakette steht aufrecht, Vorderseite zeigt nach vorne.

---

## Grundprompt (gleich für alle)

Den Platzhalter `{KOPF}` durch die Beschreibung aus der Liste ersetzen:

```
Hand-painted fantasy game asset in the style of Valheim, a single hunting trophy object, centered, full object visible.
The mounted head of {KOPF}, wearing a small spiked golden champion crown.
The head is mounted on a round carved dark wooden plaque with a thick dark iron rim and iron rivets, like a small Viking shield.
Below the head a glowing violet rune stone is set into the plaque, a thin gold trim runs around the wood.
Front three-quarter view, plain light grey background, soft even studio lighting, no text, no other objects, no ground shadow.
```

Der neutrale graue Hintergrund hilft Tripo beim Freistellen. Für das Inventar-Symbol stelle ich das Bild danach frei.

---

## Kopf-Beschreibungen

### Wiesen
| Prefab | Gegner | `{KOPF}` |
|---|---|---|
| `Boar` | Wildschwein | a fierce wild boar with dark brown bristly fur, small angry eyes and two curved ivory tusks |
| `Neck` | Neck | a small amphibian lizard creature with mottled green and brown scales, a wide mouth and a frilled crest |
| `Greydwarf` | Grauzwerg | a small gnarled forest creature made of grey-blue bark and stone, glowing yellow eyes, moss and twigs growing from its head |

### Schwarzwald
| Prefab | Gegner | `{KOPF}` |
|---|---|---|
| `Greydwarf_Elite` | Grauzwerg-Rohling | a large brutish forest creature with thick grey bark armor, embedded stones, heavy brow and glowing yellow eyes, covered in moss |
| `Greydwarf_Shaman` | Grauzwerg-Schamane | a gnarled forest shaman creature with a hood of green moss and roots, a face mask of bark and glowing green eyes |
| `Troll` | Troll | a huge blue-skinned forest troll with a long crooked nose, big ears, small mean eyes, an open mouth with crooked teeth and tufts of grass in its hair |
| `Skeleton` | Skelett | a bleached human skull with empty glowing eye sockets and a dented rusty iron helmet |
| `Bjorn` | Bär | a massive brown bear with thick shaggy fur, snarling open jaws and sharp fangs |

### Sumpf
| Prefab | Gegner | `{KOPF}` |
|---|---|---|
| `Draugr` | Draugr | an undead Viking warrior with rotten grey-green skin, glowing pale eyes, a braided beard and a rusty round helmet |
| `Draugr_Elite` | Draugr-Elite | an undead Viking champion with rotten grey-green skin, glowing red eyes, a long braided beard and a rusty horned helmet |
| `Abomination` | Abscheulichkeit | a monstrous swamp creature made of twisted roots, vines and rotten wood, a gaping mouth full of thorns and dripping moss |
| `Wraith` | Totengeist | a hooded ghostly skull wrapped in tattered dark cloth, glowing pale green eyes and a faint green mist |
| `BlobElite` | Schleimer | a large bubbling sphere of toxic green slime with smaller blobs floating inside it |

### Berge
| Prefab | Gegner | `{KOPF}` |
|---|---|---|
| `Wolf` | Wolf | a snarling grey mountain wolf with thick white-grey fur, bared fangs and ice-blue eyes |
| `Fenring` | Fenring | a werewolf with dark grey fur, a long snout, bared fangs, pointed ears and glowing yellow eyes |
| `Fenring_Cultist` | Kultist | a werewolf cultist with a ragged dark hood, a bone mask over its snout and fiery orange glowing eyes |
| `StoneGolem` | Steingolem | a stone golem made of angular grey rock with glowing white crystal shards growing from its head |
| `Ulv` | Ulv | a ghostly dark wolf with black-blue fur, glowing blue eyes and wisps of blue mist |
| `Hatchling` | Drache | a young ice drake with white-blue scales, curved horns, an open fanged mouth and frost crystals on its head |

### Ebenen
| Prefab | Gegner | `{KOPF}` |
|---|---|---|
| `Goblin` | Fuling | a green-skinned goblin with big pointed ears, a wide toothy grin, braided black hair and bone ornaments |
| `GoblinBrute` | Fuling-Berserker | a huge green-skinned goblin brute with a horned animal skull helmet, heavy jaw and small fierce eyes |
| `GoblinShaman` | Fuling-Schamane | a green-skinned goblin shaman with a tall feathered headdress, a painted face and a small skull mask on its forehead |
| `Lox` | Lox | a massive shaggy beast with long brown fur, a heavy brow, small dark eyes and short curved horns |
| `BlobTar` | Wucherung | a sticky bubbling blob of black tar with glossy drips and dark bubbles |
| `Unbjorn` | Scheusal | a pale sickly hairless bear-like beast with grey wrinkled skin, red eyes and a snarling fanged mouth |

### Nebellande
| Prefab | Gegner | `{KOPF}` |
|---|---|---|
| `Seeker` | Sucher | an insect creature with dark purple chitin, large curved mandibles and several glowing violet eyes |
| `SeekerBrute` | Sucher-Soldat | a large armored insect warrior with thick purple-black chitin plates, huge mandibles and glowing violet eyes |
| `Gjall` | Gjall | a bloated floating insect sac with glowing orange veins, short dangling tentacles and a small fanged mouth |

### Aschlande
| Prefab | Gegner | `{KOPF}` |
|---|---|---|
| `Charred_Melee` | Verkohlter Krieger | a charred skeletal warrior skull with glowing ember cracks, burning eye sockets and a burnt iron helmet |
| `Charred_Archer` | Verkohlter Schütze | a charred skeletal archer skull in a burnt hooded cowl with glowing ember eyes |
| `Charred_Mage` | Verkohlter Hexer | a charred skeletal warlock skull with a tall burnt spiked crown of black iron and a red magical glow |
| `Morgen` | Morgen | a huge demonic beast with dark cracked skin, glowing lava lines, exposed teeth and fiery orange eyes |
| `FallenValkyrie` | Gefallene Walküre | a fierce fallen valkyrie with pale ashen skin, glowing ember eyes, fiery hair and a dark winged helmet |
| `Asksvin` | Asksvin | a raptor-like reptile with dark red-brown scales, a bony frill, a long snout and sharp teeth |

### Meer (optional)
| Prefab | Gegner | `{KOPF}` |
|---|---|---|
| `Serpent` | Seeschlange | a sea serpent with blue-green scales, fin crests, a wide fanged mouth and yellow eyes |
| `BonemawSerpent` | Knochenschlund | a skeletal sea serpent with exposed bone jaws, charred scales and a fiery ember glow in its throat |

---

## Beispiel (fertig zusammengesetzt): Troll

```
Hand-painted fantasy game asset in the style of Valheim, a single hunting trophy object, centered, full object visible.
The mounted head of a huge blue-skinned forest troll with a long crooked nose, big ears, small mean eyes, an open mouth with crooked teeth and tufts of grass in its hair, wearing a small spiked golden champion crown.
The head is mounted on a round carved dark wooden plaque with a thick dark iron rim and iron rivets, like a small Viking shield.
Below the head a glowing violet rune stone is set into the plaque, a thin gold trim runs around the wood.
Front three-quarter view, plain light grey background, soft even studio lighting, no text, no other objects, no ground shadow.
```

## ChatGPT
- Alle Trophäen **im selben Chat** erzeugen: Erst den Grundprompt mit dem Troll schicken, danach nur noch: „Same style, same plaque, crown and rune stone, now with: {KOPF}“. So bleiben Plakette, Licht und Stil gleich.
- Format **quadratisch (1024×1024)** verlangen.
- Gefällt ein Bild, als PNG herunterladen und als `Trophaeen/<Prefab>.png` speichern, dann in Tripo hochladen.
- Wenn ChatGPT die Plakette jedes Mal anders malt: das beste Bild wieder hochladen und schreiben „Use exactly this plaque, crown and rune stone, only replace the head with: {KOPF}“.

## Tipps
- Erst **2–3 Trophäen** (z. B. Troll, Wolf, Draugr) komplett durchspielen: Bild → Tripo → ich baue ein → im Spiel ansehen. Danach die restlichen.
- Wenn der Bildgenerator die Krone vergisst: `wearing a small spiked golden champion crown` an den Anfang des Prompts ziehen.
- Wenn der Kopf zu klein auf der Plakette sitzt: `the head fills most of the plaque` ergänzen.
- Gegner ohne richtigen Kopf (Schleimer, Wucherung, Gjall): dort ist „head“ der ganze Körper, die Beschreibung ist schon so geschrieben.
