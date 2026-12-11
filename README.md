# Viking's Starlevel

The North fights back. Enemies can now get **up to 10 stars** and come with **special affixes** that change how they fight.

## Stars
The chance for each additional star rises with
- the **biome** (Meadows lowest, Deep North highest),
- the **distance** from the world centre,
- the number of **defeated bosses**,
- the **age of the world** (in-game days).

Extra stars are rolled on top of the vanilla stars, so a vanilla 2-star enemy can become a 3-star enemy with an affix. Enemies above 2 stars keep the look of a 2-star enemy; the star count is shown next to their name. Health, damage and loot per extra star can be configured. Vanilla loot doubling is capped at 2 stars, extra stars give a configurable bonus instead.

## Affixes
From 3 stars an enemy has 1 affix, from 6 stars 2, from 9 stars 3 (lower-star enemies have a small chance too). Affix enemies glow and show their affixes next to their name. At the health bar every enemy shows real stars (1-10, coloured by strength: gold, orange, red, violet) and one small icon per affix.

- **Elemental**: Fiery, Frozen, Toxic, Shocking – extra elemental damage, resistant to their element.
- **Defensive**: Regenerating, Shielded, Reflecting, Unstoppable.
- **Offensive**: Swift, Berserker, Vampiric, Draining (hits drain stamina, even through a shield), Crushing (hits cannot be blocked or parried and stagger harder).
- **Special**: Explosive (explodes shortly after death), Summoner (calls helpers once when badly hurt), Blinking (teleports next to its target).

Every affix can be turned off and tuned in the config.

## Config
`BepInEx/config/de.pscht.vikingsstarlevel.cfg` – at the top `0 - Difficulty` with five presets (VeryEasy, Easy, Normal, Hard, VeryHard; Normal = values below unchanged), then `1 - General`, `2 - Star Chances`, `3 - Strength`, `4 - Affixes`, `5 - Affix Strength`. On a server the server config is synced to all players (admin only). All players need the mod.

Bosses, tamed creatures and passive animals are never affected (passive animals can be enabled).

## Compatibility
Do not combine with other mods that change creature levels (e.g. Creature Level and Loot Control) – they would overwrite each other.

## Test commands
Cheats – type `devcommands` in the console (F5) first; in multiplayer only for admins.
- `vsl_spawn <creature> [stars] [affixes|random|none] [count]` – e.g. `vsl_spawn Troll 5 Explosive,Swift` or `vsl_spawn Greydwarf 3 random 5`.
- `vsl_info` – stars, affixes and health of the enemy you look at.
- `vsl_affixes` – list of all affix names.

## 💬 Feedback & Bugs
Questions, problems or ideas? Join our Discord – **Valheim Mods - Team Pscht:** [discord.gg/USv6carPmZ](https://discord.gg/USv6carPmZ)
