<p align="center"><img src="https://raw.githubusercontent.com/Pschtgasm/Viking-Starlevel/main/Icons/Logo.png" alt="Viking's Starlevel" width="320"></p>

# Viking's Starlevel

💬 **Discord – Valheim Mods - Team Pscht:** [discord.gg/USv6carPmZ](https://discord.gg/USv6carPmZ) – help, ideas and previews of new content

**The North fights back.** Enemies can get **up to 10 stars** and come with **16 elite affixes** that change how they fight – fiery trolls, exploding greydwarfs, vampiric draugr, wolves that call their pack.
Stars and affixes grow with your journey: deeper biomes, farther from spawn, more bosses defeated, older world.

- ⭐ Up to **10 star levels** on top of the vanilla stars
- 🔥 **16 affixes** – elemental, defensive, offensive and special
- 🎚️ **5 difficulty presets** at the top of the config (VeryEasy … VeryHard)
- 👑 **Champions** – rare named elite enemies with guards and their own trophy, announced to nearby players and marked on the map
- ⚔️ **Revenge champions** – the enemy that killed you rises as *Slayer of &lt;you&gt;* and waits for your revenge
- 🏹 **Overhunted areas** – kill too much in one place and stronger enemies come
- 🏆 **Hall of Fame** – your defeated champions and collected trophies in the compendium
- 🎨 **Coloured stars and affix icons** at the enemy health bar, plus a legend in the compendium
- 💰 More loot from stronger enemies – with extra [EpicLoot](https://thunderstore.io/c/valheim/p/RandyKnapp/EpicLoot/) rolls if installed
- 🌐 Multiplayer ready – server config is synced

<p align="center"><img src="https://raw.githubusercontent.com/Pschtgasm/Viking-Starlevel/main/Bilder/elite_troll.jpg" alt="7-star troll with Fiery and Vampiric" width="640"><br><em>A 7-star troll – Fiery and Vampiric</em></p>

---

## ⭐ Stars

The chance for each additional star rises with
- the **biome** (Meadows lowest, Deep North highest),
- the **distance** from the world centre,
- the number of **defeated bosses**,
- the **age of the world** (in-game days).

Extra stars are rolled **on top of the vanilla stars** – a vanilla 2-star enemy can become a 3-star enemy with an affix. Health, damage and loot per extra star can be configured. Vanilla loot doubling is capped at 2 stars; extra stars give a configurable bonus instead.

At the health bar every enemy shows real stars, coloured by strength:

| Stars | 1–2 | 3–5 | 6–8 | 9–10 |
|---|---|---|---|---|
| Colour | 🟡 gold | 🟠 orange | 🔴 red | 🟣 violet |

<p align="center"><img src="https://raw.githubusercontent.com/Pschtgasm/Viking-Starlevel/main/Bilder/star_colours.jpg" alt="Greydwarfs with 10, 2, 7 and 4 stars" width="640"><br><em>Greydwarfs with 10, 2, 7 and 4 stars</em></p>

## 🔥 Affixes

From **3 stars** an enemy has 1 affix, from **6 stars** 2, from **9 stars** 3 (lower-star enemies have a small chance too). Affix enemies glow in the colour of their affix and show one small icon per affix next to their stars.

<p align="center"><img src="https://raw.githubusercontent.com/Pschtgasm/Viking-Starlevel/main/Icons/preview_affixes.png" alt="All 16 affix icons" width="480"></p>

| Group | Affix | Effect |
|---|---|---|
| **Elemental** | Fiery · Frozen · Toxic · Shocking | Extra elemental damage, resistant to their own element, element particles. Frozen hits slow you down. |
| **Defensive** | Regenerating | Heals every second. |
| | Shielded | Takes less damage. |
| | Reflecting | Reflects part of the damage back to the attacker. |
| | Unstoppable | Cannot be staggered or knocked back. |
| **Offensive** | Swift | Moves faster. |
| | Berserker | The more hurt it is, the more damage it deals. |
| | Vampiric | Heals from the damage it deals. |
| | Draining | Hits drain stamina, even through a shield. |
| | Crushing | Hits cannot be blocked or parried and stagger harder. |
| **Special** | Explosive | Explodes shortly after death – step back when the orb glows! |
| | Summoner | Calls helpers once when badly hurt. |
| | Blinking | Now and then teleports right next to its target. |

<p align="center"><img src="https://raw.githubusercontent.com/Pschtgasm/Viking-Starlevel/main/Bilder/elements.jpg" alt="Fiery, Frozen, Toxic and Shocking trolls" width="640"><br><em>Elemental affixes – Fiery, Frozen, Toxic, Shocking</em></p>

Every affix can be turned off and tuned in the config. The compendium (raven log) contains a legend with all icons and what they do.

<p align="center"><img src="https://raw.githubusercontent.com/Pschtgasm/Viking-Starlevel/main/Bilder/explosion.jpg" alt="Explosive enemy exploding after death" width="640"><br><em>Explosive – keep your distance!</em></p>

<p align="center"><img src="https://raw.githubusercontent.com/Pschtgasm/Viking-Starlevel/main/Bilder/legend.jpg" alt="Legend in the compendium" width="480"><br><em>Legend in the compendium (German client)</em></p>

## 👑 Champions

Now and then an enemy awakes as a **champion** – a named foe like *Grimbart the Emberheart (Troll)* with the highest star level, exactly **3 affixes**, double health, a golden glow and a golden name.

- Rare: 0.2 % per enemy, only after the first boss, away from the world centre and your base, at most one every 3 in-game days per world.
- Players within 150 m get a message when it awakes, falls (with the name of the victor) or vanishes; a pin follows it on the map.
- Ignored for 45 minutes with nobody nearby, it vanishes into the mist.
- Reward: a **champion's trophy** of its kind with its name and the day of your victory in the tooltip (hang it on an item stand), coins and a valuable material of the biome – with EpicLoot 3 extra rolls.

- **Guards:** a champion brings 2–3 guards. While one of them lives, the champion takes only half damage – take them out first!
- **Revenge champions:** an enemy with stars that kills you can become a champion itself – with more stars and the title *Slayer of &lt;your name&gt;*. A pin on your map shows where to take revenge.
- **Hall of Fame:** the compendium lists your defeated champions (day, victor) and the champion's trophies you have collected.

Everything can be tuned in config section `7 - Champions`.

## 🏹 Overhunted areas

Kill many enemies in one place and the area becomes **overhunted**: every 20 kills raise its level (max 3), and newly spawned enemies get one extra star per level there. Good for loot, bad for your health. The area calms down over time – half of the kills are forgotten every 2 in-game days. Bases and dungeons do not count. Config section `8 - Hunted Areas`.

## 🎚️ Difficulty

At the very top of the config (`0 - Difficulty` → `Difficulty`):

| Preset | What changes |
|---|---|
| **VeryEasy** | Few starred enemies, max 5 stars, much weaker |
| **Easy** | Fewer starred enemies, max 7 stars, weaker |
| **Normal** | Uses the values of the sections below unchanged (default) |
| **Hard** | More starred enemies, stronger, affixes earlier |
| **VeryHard** | Many starred enemies, much stronger, many affixes |

The preset scales your own values, so you can still fine-tune everything.

## ⚙️ Config

`BepInEx/config/de.pscht.vikingsstarlevel.cfg` – sections `0 - Difficulty`, `1 - General`, `2 - Star Chances`, `3 - Strength`, `4 - Affixes`, `5 - Affix Strength`, `6 - EpicLoot`, `7 - Champions`, `8 - Hunted Areas`.
Gameplay values are server-synced (admin only); display options like star size and icons are per player. Works with the [Configuration Manager](https://thunderstore.io/c/valheim/p/Azumatt/Official_BepInEx_ConfigurationManager/) (F1).

Bosses, tamed creatures and passive animals are never affected (passive animals can be enabled).

## 📦 Installation

1. Install [BepInExPack Valheim](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/)
2. Install [Jötunn](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/)
3. Install Viking's Starlevel – with a mod manager (r2modman / Thunderstore Mod Manager) or by copying `VikingsStarlevel.dll` into `BepInEx/plugins`.

**Multiplayer:** server and all players need the mod.

## 🤝 Compatibility

Do not combine with other mods that change creature levels (e.g. *Creature Level and Loot Control*) – they would overwrite each other.
Works together with [All in One QoL](https://thunderstore.io/c/valheim/p/Pscht/AllInOne_QoL/) (its high-level stars are replaced by the coloured stars of this mod).

**[EpicLoot](https://thunderstore.io/c/valheim/p/RandyKnapp/EpicLoot/) support** *(new in 1.1.0, optional)*: EpicLoot rolls magic loot by star level, but its loot tables end at 5 stars. Enemies with 6–10 stars get **extra EpicLoot rolls** on top – by default 0.5 per star above 5 (10 stars: 2.5 extra rolls on average). Tune it in config section `6 - EpicLoot`. Without EpicLoot nothing changes.

## 🧪 Test commands

Cheats – type `devcommands` in the console (F5) first; in multiplayer only for admins.
- `vsl_spawn <creature> [stars] [affixes|random|none] [count]` – e.g. `vsl_spawn Troll 5 Explosive,Swift` or `vsl_spawn Greydwarf 3 random 5`
- `vsl_info` – stars, affixes and health of the enemy you look at
- `vsl_affixes` – list of all affix names
- `vsl_champion [creature]` – spawn a champion in front of you, e.g. `vsl_champion Wolf`
- `vsl_vanish` – let the vanish timer of all nearby champions run out
- `vsl_revenge` – the nearest allowed enemy becomes your revenge champion
- `vsl_hunt [kills|clear]` – show, raise or reset the hunting pressure of the area

---

## 🛡️ More from Team Pscht

- [Viking's Feast](https://thunderstore.io/c/valheim/p/Pscht/VikingsFeast/) – new dishes, meads, animal feed and a Runic Cauldron that grows with your journey.
- [All in One QoL](https://thunderstore.io/c/valheim/p/Pscht/AllInOne_QoL/) – many small quality-of-life improvements in one mod.
- All Team Pscht mods: [thunderstore.io/c/valheim/p/Pscht](https://thunderstore.io/c/valheim/p/Pscht/) · source code: [github.com/Pschtgasm](https://github.com/Pschtgasm)

## 💬 Feedback & Bugs

- 💬 **Discord – Valheim Mods - Team Pscht:** questions, problems, wishes and previews of new content: [discord.gg/USv6carPmZ](https://discord.gg/USv6carPmZ)
- 🐞 Bugs and ideas on GitHub: [Report a bug / suggest an idea](https://github.com/Pschtgasm/Viking-Starlevel/issues)
- 📜 [Changelog](https://github.com/Pschtgasm/Viking-Starlevel/blob/main/CHANGELOG.md)
