using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Utils;

namespace VikingsStarlevel
{
    [BepInPlugin(Guid, "Viking's Starlevel", Version)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [BepInDependency(EpicLootCompat.Guid, BepInDependency.DependencyFlags.SoftDependency)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    [SynchronizationMode(AdminOnlyStrictness.IfOnServer)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "de.pscht.vikingsstarlevel";
        public const string Version = "1.3.1";
        internal static Plugin Instance;
        internal static BepInEx.Logging.ManualLogSource Log;

        // 1 - General
        internal static ConfigEntry<DifficultyLevel> DifficultyPreset;
        internal static ConfigEntry<bool> Enabled, EpicLootBonus;
        // 7 - Champions
        internal static ConfigEntry<bool> ChampEnabled, ChampOnlyNight, ChampMapPin, ChampAllowSea;
        internal static ConfigEntry<float> ChampChance, ChampMinDistance, ChampHealthBonus, ChampScale, ChampAnnounceRadius, ChampVanishMinutes;
        internal static ConfigEntry<int> ChampMinBosses, ChampCooldownDays, ChampCoinsMin, ChampCoinsMax, ChampEpicLootRolls;
        internal static ConfigEntry<string> ChampAllowed;
        internal static ConfigEntry<int> EscortMin, EscortMax, EscortStars;
        internal static ConfigEntry<float> EscortReduction;
        internal static ConfigEntry<bool> RevengeEnabled, ShowHall;
        internal static ConfigEntry<float> RevengeChance, RevengeVanishMinutes;
        internal static ConfigEntry<int> RevengeMinStars, RevengeExtraStars, RevengeCooldownDays;
        // 8 - Hunted Areas
        internal static ConfigEntry<bool> HuntEnabled;
        internal static ConfigEntry<int> HuntKillsPerLevel, HuntMaxLevel, HuntStarsPerLevel;
        internal static ConfigEntry<float> HuntHalfLifeDays;
        internal static ConfigEntry<int> MaxStars;
        internal static ConfigEntry<bool> AffectPassive;
        internal static ConfigEntry<string> Excluded;
        internal static ConfigEntry<string> StarSymbol;
        internal static ConfigEntry<bool> ShowAffixNames;
        internal static ConfigEntry<bool> Glow;
        internal static ConfigEntry<bool> ElementParticles;
        internal static ConfigEntry<bool> ColoredName, CustomStars, AffixIcons, ShowLegend;
        internal static ConfigEntry<float> HudStarSize, HudIconSize, HudOffsetX, HudOffsetY;
        // 2 - Star Chances
        internal static ConfigEntry<float> BaseChance, ChancePerBiome, ChancePerKm, ChancePerBoss, ChancePer10Days, MaxChance;
        // 3 - Strength
        internal static ConfigEntry<float> HealthPerExtraStar, DamagePerExtraStar, LootPerExtraStar, LootPerAffix;
        // 4 - Affixes
        internal static ConfigEntry<int> FirstAffixStars, SecondAffixStars, ThirdAffixStars;
        internal static ConfigEntry<float> LowStarAffixChance;
        internal static readonly Dictionary<Affix, ConfigEntry<bool>> AffixEnabled = new Dictionary<Affix, ConfigEntry<bool>>();
        // 5 - Affix Strength
        internal static ConfigEntry<float> ElementalDamage, ElementalResist, RegenPercent, ShieldReduction, ReflectPercent,
            SwiftMultiplier, BerserkerMax, VampiricPercent, ExplosionBaseDamage, ExplosionPerStar, ExplosionRadius, BlinkCooldown,
            DrainStamina, DrainPerStar, CrushingStagger, FrozenSlowSeconds, FrozenSlowPerStar, EpicLootRollsPerStar,
            FrozenSpeedFactor, FrozenResistantShare;
        internal static ConfigEntry<int> SummonCount;

        private Harmony harmony;

        private ConfigDescription Desc(string text, AcceptableValueBase range = null) =>
            new ConfigDescription(text, range, new ConfigurationManagerAttributes { IsAdminOnly = true });

        private void Awake()
        {
            Instance = this;
            Log = Logger;
            const string g = "1 - General", c = "2 - Star Chances", s = "3 - Strength", a = "4 - Affixes", p = "5 - Affix Strength";

            DifficultyPreset = Config.Bind("0 - Difficulty", "Difficulty", DifficultyLevel.Normal, Desc(
                "VeryEasy: few starred enemies, max 5 stars, much weaker.\n" +
                "Easy: fewer starred enemies, max 7 stars, weaker.\n" +
                "Normal: values from the sections below.\n" +
                "Hard: more starred enemies, stronger, affixes earlier.\n" +
                "VeryHard: many starred enemies, much stronger, many affixes."));
            Enabled = Config.Bind(g, "Enabled", true, Desc("Enable extra stars and affixes for newly loaded creatures."));
            MaxStars = Config.Bind(g, "MaxStars", 10, Desc("Highest possible star count (vanilla: 2).", new AcceptableValueRange<int>(0, 10)));
            AffectPassive = Config.Bind(g, "AffectPassiveAnimals", false, Desc("Also give stars/affixes to passive animals (deer, hares ...)."));
            Excluded = Config.Bind(g, "ExcludedCreatures", "Hen,Chicken,Lox_Calf,Wolf_cub,Asksvin_hatchling,Bat",
                Desc("Comma-separated prefab names that never get extra stars or affixes."));
            StarSymbol = Config.Bind(g, "StarSymbol", "*", new ConfigDescription("Symbol behind the star count above enemies with more than 2 stars (client only)."));
            ShowAffixNames = Config.Bind(g, "ShowAffixNames", true, new ConfigDescription("Show affix names next to the enemy name (client only)."));
            Glow = Config.Bind(g, "AffixGlow", true, new ConfigDescription("Coloured glow around enemies with affixes (client only)."));
            ElementParticles = Config.Bind(g, "ElementParticles", true, new ConfigDescription("Fiery/Frozen/Toxic/Shocking enemies show the vanilla burning/frost/poison/lightning particles (client only)."));
            ColoredName = Config.Bind(g, "ColoredName", true, new ConfigDescription("Show the whole name of enemies with affixes in the affix colour (client only)."));
            CustomStars = Config.Bind(g, "CustomStars", true, new ConfigDescription("Show real stars (1-10) at the enemy health bar, coloured by strength: 1-2 gold, 3-5 orange, 6-8 red, 9-10 violet. Replaces the star count text there (client only)."));
            AffixIcons = Config.Bind(g, "AffixIcons", true, new ConfigDescription("Show a small icon per affix next to the stars at the enemy health bar. Replaces the affix names in brackets there (client only)."));
            HudStarSize = Config.Bind(g, "HudStarSize", 14f, new ConfigDescription("Size of the stars at the health bar in pixels (client only).", new AcceptableValueRange<float>(6f, 40f)));
            HudIconSize = Config.Bind(g, "HudIconSize", 20f, new ConfigDescription("Size of the affix icons at the health bar in pixels (client only).", new AcceptableValueRange<float>(8f, 48f)));
            HudOffsetX = Config.Bind(g, "HudOffsetX", 0f, new ConfigDescription("Moves stars and icons sideways in pixels (client only, for newly shown health bars).", new AcceptableValueRange<float>(-200f, 200f)));
            HudOffsetY = Config.Bind(g, "HudOffsetY", 0f, new ConfigDescription("Moves stars and icons up/down in pixels (client only, for newly shown health bars).", new AcceptableValueRange<float>(-200f, 200f)));
            ShowLegend = Config.Bind(g, "ShowLegend", true, new ConfigDescription("Adds a legend of the star colours and affix icons to the compendium (inventory -> compendium, below the message log). Client only."));

            ShowHall = Config.Bind(g, "ShowHallOfFame", true, new ConfigDescription("Adds the hall of fame (defeated champions, collected champion's trophies) to the compendium. Client only."));

            BaseChance = Config.Bind(c, "BaseChance", 0.05f, Desc("Chance for each additional star everywhere. Extra stars are added on top of the vanilla stars (a vanilla 2-star enemy with one extra star has 3).", new AcceptableValueRange<float>(0f, 1f)));
            ChancePerBiome = Config.Bind(c, "ChancePerBiomeTier", 0.03f, Desc("Extra chance per biome tier (Meadows 0, Black Forest 1, Swamp/Ocean 2, Mountain 3, Plains 4, Mistlands 5, Ashlands 6, Deep North 7).", new AcceptableValueRange<float>(0f, 0.5f)));
            ChancePerKm = Config.Bind(c, "ChancePerKm", 0.01f, Desc("Extra chance per 1000 m distance from the world centre.", new AcceptableValueRange<float>(0f, 0.5f)));
            ChancePerBoss = Config.Bind(c, "ChancePerBoss", 0.02f, Desc("Extra chance per defeated boss (global key).", new AcceptableValueRange<float>(0f, 0.5f)));
            ChancePer10Days = Config.Bind(c, "ChancePer10Days", 0.005f, Desc("Extra chance per 10 in-game days.", new AcceptableValueRange<float>(0f, 0.5f)));
            MaxChance = Config.Bind(c, "MaxChance", 0.6f, Desc("Upper limit for the chance per additional star.", new AcceptableValueRange<float>(0f, 0.95f)));

            HealthPerExtraStar = Config.Bind(s, "HealthPerExtraStar", 0.5f, Desc("Extra base health per star above 2 (vanilla 2 stars = 3x health).", new AcceptableValueRange<float>(0f, 5f)));
            DamagePerExtraStar = Config.Bind(s, "DamagePerExtraStar", 0.2f, Desc("Extra damage factor per star above 2 (vanilla 2 stars = 2x damage).", new AcceptableValueRange<float>(0f, 5f)));
            LootPerExtraStar = Config.Bind(s, "LootPerExtraStar", 0.5f, Desc("Extra loot per star above 2 (vanilla doubling is capped at 2 stars).", new AcceptableValueRange<float>(0f, 5f)));
            LootPerAffix = Config.Bind(s, "LootPerAffix", 0.25f, Desc("Extra loot per affix.", new AcceptableValueRange<float>(0f, 5f)));

            FirstAffixStars = Config.Bind(a, "FirstAffixAtStars", 3, Desc("Star count from which an enemy always has 1 affix.", new AcceptableValueRange<int>(1, 10)));
            SecondAffixStars = Config.Bind(a, "SecondAffixAtStars", 6, Desc("Star count from which an enemy has 2 affixes.", new AcceptableValueRange<int>(1, 11)));
            ThirdAffixStars = Config.Bind(a, "ThirdAffixAtStars", 9, Desc("Star count from which an enemy has 3 affixes.", new AcceptableValueRange<int>(1, 11)));
            LowStarAffixChance = Config.Bind(a, "LowStarAffixChance", 0.04f, Desc("Chance that an enemy below FirstAffixAtStars still gets 1 affix.", new AcceptableValueRange<float>(0f, 1f)));
            foreach (Affix af in Affixes.All)
                AffixEnabled[af] = Config.Bind(a, "Enable" + af, true, Desc(Affixes.Description(af)));

            ElementalDamage = Config.Bind(p, "ElementalDamage", 0.4f, Desc("Fiery/Frozen/Toxic/Shocking: share of physical damage added as element.", new AcceptableValueRange<float>(0f, 3f)));
            ElementalResist = Config.Bind(p, "ElementalResist", 0.75f, Desc("Elemental enemies take this much less damage of their own element.", new AcceptableValueRange<float>(0f, 1f)));
            RegenPercent = Config.Bind(p, "RegenerationPerSecond", 0.02f, Desc("Regenerating: share of max health healed per second.", new AcceptableValueRange<float>(0f, 0.2f)));
            ShieldReduction = Config.Bind(p, "ShieldedReduction", 0.35f, Desc("Shielded: damage reduction.", new AcceptableValueRange<float>(0f, 0.9f)));
            ReflectPercent = Config.Bind(p, "ReflectPercent", 0.3f, Desc("Reflecting: share of physical damage reflected to the attacker.", new AcceptableValueRange<float>(0f, 2f)));
            SwiftMultiplier = Config.Bind(p, "SwiftSpeed", 1.4f, Desc("Swift: movement speed multiplier.", new AcceptableValueRange<float>(1f, 3f)));
            BerserkerMax = Config.Bind(p, "BerserkerMaxBonus", 1.0f, Desc("Berserker: extra damage at (almost) zero health, scales with missing health.", new AcceptableValueRange<float>(0f, 5f)));
            VampiricPercent = Config.Bind(p, "VampiricPercent", 0.3f, Desc("Vampiric: share of dealt damage healed.", new AcceptableValueRange<float>(0f, 2f)));
            ExplosionBaseDamage = Config.Bind(p, "ExplosionBaseDamage", 30f, Desc("Explosive: base damage of the death explosion.", new AcceptableValueRange<float>(0f, 500f)));
            ExplosionPerStar = Config.Bind(p, "ExplosionDamagePerStar", 8f, Desc("Explosive: extra damage per star.", new AcceptableValueRange<float>(0f, 100f)));
            ExplosionRadius = Config.Bind(p, "ExplosionRadius", 5f, Desc("Explosive: radius in metres.", new AcceptableValueRange<float>(1f, 15f)));
            SummonCount = Config.Bind(p, "SummonCount", 2, Desc("Summoner: helpers called once below 50 % health.", new AcceptableValueRange<int>(1, 5)));
            BlinkCooldown = Config.Bind(p, "BlinkCooldown", 12f, Desc("Blinking: seconds between teleports to its target.", new AcceptableValueRange<float>(3f, 60f)));
            DrainStamina = Config.Bind(p, "DrainingStamina", 15f, Desc("Draining: stamina drained per hit.", new AcceptableValueRange<float>(0f, 100f)));
            DrainPerStar = Config.Bind(p, "DrainingStaminaPerStar", 2f, Desc("Draining: extra stamina drained per star.", new AcceptableValueRange<float>(0f, 20f)));
            FrozenSlowSeconds = Config.Bind(p, "FrozenSlowSeconds", 3f, Desc("Frozen: every hit freezes (slows) the target for this many seconds (vanilla frost would last only a fraction of a second).", new AcceptableValueRange<float>(0f, 20f)));
            FrozenSlowPerStar = Config.Bind(p, "FrozenSlowPerStar", 0.3f, Desc("Frozen: extra freeze seconds per star.", new AcceptableValueRange<float>(0f, 5f)));
            FrozenSpeedFactor = Config.Bind(p, "FrozenSpeedFactor", 0.5f, Desc("Frozen: movement speed while frozen (0.5 = half speed).", new AcceptableValueRange<float>(0.1f, 1f)));
            FrozenResistantShare = Config.Bind(p, "FrozenResistantShare", 0.5f, Desc("Frozen: share of the slow that still applies with frost resistance (0 = none, 1 = full). Frost immunity always prevents it.", new AcceptableValueRange<float>(0f, 1f)));
            EpicLootBonus = Config.Bind("6 - EpicLoot", "Enabled", true, Desc("Only with EpicLoot installed: enemies above 5 stars get extra EpicLoot rolls (EpicLoot itself only has loot tables up to 5 stars)."));
            EpicLootRollsPerStar = Config.Bind("6 - EpicLoot", "ExtraRollsPerStar", 0.5f, Desc("Extra EpicLoot rolls per star above 5 (0.5 = 6 stars 50% chance of one extra roll, 8 stars 1.5, 10 stars 2.5). Scaled by the difficulty loot bonus.", new AcceptableValueRange<float>(0f, 3f)));
            CrushingStagger = Config.Bind(p, "CrushingStagger", 2f, Desc("Crushing: multiplier for stagger and knockback of its hits.", new AcceptableValueRange<float>(1f, 5f)));

            const string ch = "7 - Champions";
            ChampEnabled = Config.Bind(ch, "Enabled", true, Desc("Rare named champions: max stars, 3 affixes, more health, announced to nearby players, marked on the map, guaranteed champion's trophy and treasure."));
            ChampChance = Config.Bind(ch, "Chance", 0.002f, Desc("Chance per newly rolled enemy to become a champion (0.002 = 0.2 %). Scaled by the difficulty.", new AcceptableValueRange<float>(0f, 0.1f)));
            ChampMinBosses = Config.Bind(ch, "MinBosses", 1, Desc("Defeated bosses needed before champions appear.", new AcceptableValueRange<int>(0, 7)));
            ChampMinDistance = Config.Bind(ch, "MinDistance", 300f, Desc("Minimum distance from the world centre in metres.", new AcceptableValueRange<float>(0f, 5000f)));
            ChampCooldownDays = Config.Bind(ch, "CooldownDays", 3, Desc("In-game days between two champions per world.", new AcceptableValueRange<int>(0, 30)));
            ChampOnlyNight = Config.Bind(ch, "OnlyAtNight", false, Desc("Champions only appear at night."));
            ChampHealthBonus = Config.Bind(ch, "HealthBonus", 1f, Desc("Extra health on top of the stars (1 = +100 %).", new AcceptableValueRange<float>(0f, 10f)));
            ChampScale = Config.Bind(ch, "Size", 1.15f, Desc("Size multiplier of champions.", new AcceptableValueRange<float>(1f, 2f)));
            ChampAnnounceRadius = Config.Bind(ch, "AnnounceRadius", 150f, Desc("Players within this radius get the messages (spawn, defeat, vanish).", new AcceptableValueRange<float>(0f, 2000f)));
            ChampMapPin = Config.Bind(ch, "MapPin", true, Desc("Show a pin on the map while a champion is nearby."));
            ChampVanishMinutes = Config.Bind(ch, "VanishMinutes", 45f, Desc("A champion that is not attacked for this many minutes and has no player within 30 m vanishes (0 = never).", new AcceptableValueRange<float>(0f, 600f)));
            ChampCoinsMin = Config.Bind(ch, "CoinsMin", 50, Desc("Coins dropped by a champion in the Meadows (+50 % per later biome).", new AcceptableValueRange<int>(0, 1000)));
            ChampCoinsMax = Config.Bind(ch, "CoinsMax", 150, Desc("Maximum coins in the Meadows (+50 % per later biome).", new AcceptableValueRange<int>(0, 1000)));
            ChampEpicLootRolls = Config.Bind(ch, "EpicLootRolls", 3, Desc("Only with EpicLoot: fixed extra EpicLoot rolls of a champion.", new AcceptableValueRange<int>(0, 10)));
            ChampAllowSea = Config.Bind(ch, "AllowSea", false, Desc("Sea serpents (Serpent, BonemawSerpent) can become champions."));
            ChampAllowed = Config.Bind(ch, "AllowedCreatures", "Boar,Neck,Greydwarf,Greydwarf_Elite,Greydwarf_Shaman,Troll,Skeleton,Bjorn,Draugr,Draugr_Elite,Abomination,Wraith,BlobElite,Wolf,Fenring,Fenring_Cultist,StoneGolem,Ulv,Hatchling,Goblin,GoblinBrute,GoblinShaman,Lox,BlobTar,Unbjorn,Seeker,SeekerBrute,Gjall,Charred_Melee,Charred_Archer,Charred_Mage,Morgen,FallenValkyrie,Asksvin",
                Desc("Comma-separated prefab names that can become champions (each has its own champion's trophy; new names get a golden vanilla trophy after a restart)."));
            EscortMin = Config.Bind(ch, "GuardsMin", 2, Desc("Minimum number of guards that appear with a champion (champions of the sea and revenge champions have none).", new AcceptableValueRange<int>(0, 5)));
            EscortMax = Config.Bind(ch, "GuardsMax", 3, Desc("Maximum number of guards (0 = champions come alone). Big creatures without a smaller companion get one guard at most.", new AcceptableValueRange<int>(0, 5)));
            EscortStars = Config.Bind(ch, "GuardStars", 2, Desc("Stars of the guards.", new AcceptableValueRange<int>(0, 10)));
            EscortReduction = Config.Bind(ch, "GuardProtection", 0.5f, Desc("The champion takes this much less damage while at least one guard lives within 50 m (0.5 = half damage).", new AcceptableValueRange<float>(0f, 0.95f)));
            RevengeEnabled = Config.Bind(ch, "RevengeChampions", true, Desc("An enemy with stars that kills a player can become a champion with the title 'Slayer of <player>'. The victim gets a map pin to it. Needs MinBosses, only creatures from AllowedCreatures."));
            RevengeChance = Config.Bind(ch, "RevengeChance", 0.5f, Desc("Chance that the killer becomes a revenge champion.", new AcceptableValueRange<float>(0f, 1f)));
            RevengeMinStars = Config.Bind(ch, "RevengeMinStars", 1, Desc("Stars the killer needs at least.", new AcceptableValueRange<int>(0, 10)));
            RevengeExtraStars = Config.Bind(ch, "RevengeExtraStars", 2, Desc("Stars a revenge champion gains on top of its own.", new AcceptableValueRange<int>(0, 10)));
            RevengeCooldownDays = Config.Bind(ch, "RevengeCooldownDays", 2, Desc("In-game days between two revenge champions per player.", new AcceptableValueRange<int>(0, 30)));
            RevengeVanishMinutes = Config.Bind(ch, "RevengeVanishMinutes", 180f, Desc("Like VanishMinutes, but for revenge champions, so the victim has time to return (0 = never).", new AcceptableValueRange<float>(0f, 6000f)));

            const string h = "8 - Hunted Areas";
            HuntEnabled = Config.Bind(h, "Enabled", true, Desc("Areas (3x3 zones, about 190 m) where players kill many enemies become overhunted: newly spawned enemies get extra stars there. Kills in bases and dungeons do not count."));
            HuntKillsPerLevel = Config.Bind(h, "KillsPerLevel", 20, Desc("Kills in the area per level.", new AcceptableValueRange<int>(1, 500)));
            HuntMaxLevel = Config.Bind(h, "MaxLevel", 3, Desc("Highest level of an overhunted area.", new AcceptableValueRange<int>(1, 10)));
            HuntStarsPerLevel = Config.Bind(h, "StarsPerLevel", 1, Desc("Extra stars of new enemies per level.", new AcceptableValueRange<int>(0, 5)));
            HuntHalfLifeDays = Config.Bind(h, "HalfLifeDays", 2f, Desc("In-game days until half of the counted kills are forgotten (0 = never).", new AcceptableValueRange<float>(0f, 100f)));

            harmony = new Harmony(Guid);
            harmony.PatchAll(typeof(Plugin).Assembly);
            EpicLootCompat.Init(harmony);
            TrophyItems.Init();
            Commands.Register();
            Log.LogInfo("Viking's Starlevel " + Version + " loaded");
        }

        private float nextTick;

        private void Update()
        {
            if (UnityEngine.Time.time < nextTick) return;
            nextTick = UnityEngine.Time.time + 2f;
            Player me = Player.m_localPlayer;
            if (me == null || ZNet.instance == null) return;
            try { HuntedAreas.Tick(me); Revenge.Tick(me); }
            catch (Exception ex) { Log.LogWarning("Tick: " + ex); nextTick = UnityEngine.Time.time + 30f; }
        }

        private void OnDestroy() => harmony?.UnpatchSelf();

        internal static bool IsExcluded(string prefab)
        {
            foreach (string e in Excluded.Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                if (string.Equals(e.Trim(), prefab, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
