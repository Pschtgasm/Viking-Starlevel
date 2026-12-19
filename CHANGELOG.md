# Changelog

## 1.3.3
- The website link on the Thunderstore page now leads to our Discord. GitHub is still linked at the bottom of the description.

## 1.3.2
- Revenge champions: default chance raised from 50 % to 100 % (RevengeChance). Existing configs keep their value.
- Removed the developer command `vsl_dumptrophies` and some debug log lines.
- The log (debug level) now says why an enemy that killed you did not become a revenge champion (stars, bosses, chance, cooldown ...).

## 1.3.1
- Discord link at the top of the description, updated feature list and short description.

## 1.3.0
- New: **Champions with guards**. A champion appears with 2-3 guards (2 stars; big creatures bring smaller companions or one of their own kind). While at least one guard lives within 50 m, the champion takes 50 % less damage. Nearby players get a message when the last guard falls.
- New: **Revenge champions**. An enemy with stars that kills a player has a 50 % chance to become a champion: +2 stars, 3 affixes, full health and the title *Slayer of <player>*. The victim gets a map pin to it, even if it is far away. It waits 180 minutes before it vanishes. At most one every 2 days per player. A champion that kills a player gets the title as well.
- New: **Overhunted areas** (config section `8 - Hunted Areas`). Every 20 kills in an area (about 190 m) raise its level (max 3): newly spawned enemies get 1 extra star per level there. Half of the kills are forgotten every 2 in-game days. Kills in bases and dungeons do not count.
- New: **Hall of Fame** in the compendium: defeated champions with day and victor, and which champion's trophies you have collected.
- The tooltip of a champion's trophy shows the title of a revenge champion.
- Champions below 3 stars (low difficulty or MaxStars) now get their health bonus, too.
- New test commands `vsl_revenge` and `vsl_hunt [kills|clear]`.

## 1.2.0
- New: **Champions** (config section `7 - Champions`). Rarely (0.2 % per enemy, after the first boss, away from the spawn and from bases, at most one every 3 days per world) an enemy becomes a named champion like *Grimbart the Emberheart*: max stars, exactly 3 affixes, +100 % health, bigger, golden glow and golden name.
- Players within 150 m get a message when a champion awakes, is defeated (with the name of the killer) or vanishes; a boss pin follows it on the map while it is nearby.
- A champion that is not attacked for 45 minutes vanishes into the mist once no player is within 30 m, or when you return to the area later.
- Rewards: a **champion's trophy** of its creature type (own item for 36 creatures, tooltip shows the champion's name, day of the victory and the killer, can be hung on item stands), coins and a valuable material of the biome, with EpicLoot 3 fixed extra rolls.
- Champion's trophies: own 3D model for all 36 creatures (head with golden crown on a champion plaque, modelled after the real Valheim trophies). Own painted inventory icons for all.
- New test commands `vsl_champion [creature]` and `vsl_vanish` (lets the vanish timer run out); `vsl_info` shows the champion name.

## 1.1.0
- New: **EpicLoot support** (optional, no dependency). EpicLoot only has loot tables up to 5 stars, so stronger enemies used to drop the same magic loot as a 5-star enemy. Enemies above 5 stars now get extra EpicLoot rolls: by default 0.5 per star above 5 (6 stars 50% chance of one extra roll, 10 stars 2.5 rolls on average), scaled by the difficulty loot bonus. New config section `6 - EpicLoot`.
- Fixed: EpicLoot bonus drops that are rolled while the vanilla loot is generated (e.g. Lucky Loot) now see the real star level instead of 2 stars.
- `vsl_info` shows the EpicLoot table and extra rolls of the enemy when EpicLoot is installed.

## 1.0.0
- First public release on Thunderstore.
- Enemies with up to 10 stars on top of the vanilla stars, scaling with biome, distance, defeated bosses and world age.
- 16 affixes: Fiery, Frozen, Toxic, Shocking, Regenerating, Shielded, Reflecting, Unstoppable, Swift, Berserker, Vampiric, Draining, Crushing, Explosive, Summoner, Blinking.
- 5 difficulty presets, coloured stars and affix icons at the health bar, legend in the compendium.
- Server-synced config, test commands `vsl_spawn`, `vsl_info`, `vsl_affixes`.

## 0.1.17
- Renamed: the mod is now called **Viking's Starlevel** (Thunderstore package `Vikings_Starlevel`, DLL `VikingsStarlevel.dll`, GUID `de.pscht.vikingsstarlevel`). The config file is now `de.pscht.vikingsstarlevel.cfg`.
- Renamed: the test commands are now `vsl_spawn`, `vsl_info` and `vsl_affixes`.
- Note: the internal save keys were renamed too, so enemies that were already rolled with an earlier test version roll their stars and affixes again once.

## 0.1.16
- Changed: shorter description of the difficulty preset in the config (one line per level).

## 0.1.15
- New: difficulty preset at the top of the config (`0 - Difficulty` → `Difficulty`): VeryEasy, Easy, Normal, Hard, VeryHard. Normal uses the config values unchanged; the other levels scale star chance, chance cap, max stars, health and damage per extra star, affix thresholds, low-star affix chance and loot bonus. Server-synced.

## 0.1.14
- Changed: the explosion now shows a hand-painted low-poly fireball image (Icons/Explosion.png) that pops up, grows and fades, layered three times with slight rotation, on top of the particle cloud, sparks and embers.

## 0.1.13
- Changed: the burst of Explosive enemies is now a big custom fireball: white-hot core flash, a billowing cloud that turns from yellow to orange to dark red, fast spark streaks and falling embers, sized to the blast radius. The vanilla siege bomb effect stays underneath for sound and shockwave; the small edge fireballs are gone.

## 0.1.12
- Changed: Explosive enemies now show a glowing orange orb after death that grows, pulses faster and turns white-hot during the 1.5 s fuse, then bursts with a large bomb explosion (siege bomb or dynamite effect) and small fireballs marking the blast radius.

## 0.1.11
- Fixed: Unstoppable enemies still staggered after a parry or a blocked hit. Stagger and stagger damage are now ignored completely for them.
- Changed: extra stars are now added on top of the vanilla stars instead of replacing them only when higher. A vanilla 1- or 2-star enemy with a lucky roll gets 2 or 3 stars, so starred and affix enemies show up from the start and much more often later.
- Changed: the death explosion of Explosive enemies is much easier to see: a large fireball in the centre plus eight smaller ones marking the edge of the blast radius. The log names the effect used ("Explosion fx").

## 0.1.10
- Fixed: the icons in the compendium legend were missing (the runtime sprite asset failed with a NullReference). Each line now shows icon, name, effect.
- Changed: every affix name in the legend uses the colour of its icon ring (some were white).

## 0.1.9
- New: legend in the compendium (inventory -> compendium, right below the message log): star colours and all 16 affix icons with name and a short explanation, German or English. Config `ShowLegend` (client only).

## 0.1.8
- Changed: stars and affix icons are now centred under the health bar (they started at the left vanilla star position before).

## 0.1.7
- Fixed: with Pscht All-in-One QoL installed, its gold extra stars were shown on top of the new coloured stars. Wrath of the North now updates the health bar after other mods and hides the vanilla star objects including such copies.

## 0.1.6
- New: own stars at the enemy health bar, 1 to 10 instead of the "7*" text, coloured by strength (1-2 gold, 3-5 orange, 6-8 red, 9-10 violet).
- New: 16 affix icons, one per affix, shown next to the stars at the health bar (the bracketed names stay in the crosshair hover text).
- New client config values `CustomStars`, `AffixIcons`, `HudStarSize`, `HudIconSize`, `HudOffsetX`, `HudOffsetY`.

## 0.1.5
- Fixed: the Frozen slow still did nothing for players with any frost resistance (armour, cape, food, mead or other mods), because vanilla frost then skips the slow completely. Frozen now uses its own slow: half speed for 3 s + 0.3 s per star; with frost resistance half of that slow still applies, frost immunity prevents it. New config values `FrozenSpeedFactor` and `FrozenResistantShare`.

## 0.1.4
- Fixed: Frozen enemies had almost no frost effect, because vanilla frost slows only by the share of frost damage in the target's max health. Every hit of a Frozen enemy now freezes (slows) the target for 3 s + 0.3 s per star, with the frost visuals. Frost resistance still prevents the slow. New config values `FrozenSlowSeconds` and `FrozenSlowPerStar`.

## 0.1.3
- Elemental enemies now show particles: Fiery burns, Frozen has frost, Toxic poison and Shocking lightning effects (Valheim's own status effect visuals, without their sound). Config `ElementParticles`.
- Enemies with affixes show their whole name in the affix colour. Config `ColoredName`.
- The death explosion of Explosive enemies is now visible for every player in multiplayer, not only for the owner of the enemy. Each player still takes the damage only once.

## 0.1.2
- New console commands for testing (cheats: type `devcommands` first, admin only in multiplayer):
  - `wotn_spawn <creature> [stars] [affixes|random|none] [count]` spawns enemies in front of you with exact stars and affixes, e.g. `wotn_spawn Troll 5 Explosive,Swift`. Affix names in English or German. TAB completes creature names.
  - `wotn_info` shows stars, affixes and health of the enemy you look at (or the nearest within 15 m).
  - `wotn_affixes` lists all affixes with English and German names.

## 0.1.1
- Two new offensive affixes (now 16 in total):
  - Draining: every hit also drains stamina (15 + 2 per star), even when blocked. Yellow-green glow.
  - Crushing: attacks cannot be blocked or parried and stagger and push twice as hard. Brown-orange glow.
- New config values in `5 - Affix Strength`: DrainingStamina, DrainingStaminaPerStar, CrushingStagger. Both affixes can be turned off in `4 - Affixes`.

## 0.1.0
- First test version.
- Enemies can get up to 10 stars (configurable). The chance per additional star rises with biome tier, distance from the world centre, defeated bosses and in-game days.
- Health, damage and loot for stars above 2 are configurable; vanilla loot doubling is capped at 2 stars so 10-star enemies do not drop hundreds of items.
- Stars above 2 keep the look of the highest vanilla level; the star count is shown next to the name.
- 14 affixes: Fiery, Frozen, Toxic, Shocking, Regenerating, Shielded, Reflecting, Unstoppable, Swift, Berserker, Vampiric, Explosive, Summoner, Blinking. 1 affix from 3 stars, 2 from 6, 3 from 9; small chance below that.
- Affix enemies glow in their colour and show their affixes next to the name (English/German).
- Bosses, tamed creatures and passive animals are excluded by default. Server-synced config via Jotunn.
