using UnityEngine;

namespace VikingsStarlevel
{
    internal enum DifficultyLevel { VeryEasy, Easy, Normal, Hard, VeryHard }

    // Schwierigkeits-Vorauswahl (Config "0 - Difficulty"). "Normal" nimmt die Werte der Config unveraendert,
    // die anderen Stufen rechnen sie hoch oder runter. Alle Stellen im Mod lesen die Werte hier.
    internal static class Difficulty
    {
        private struct Preset
        {
            public float Chance, MaxChance, LowAffix, Health, Damage, Loot;
            public int MaxStars, AffixShift;
        }

        private static Preset Current
        {
            get
            {
                switch (Plugin.DifficultyPreset.Value)
                {
                    case DifficultyLevel.VeryEasy: return new Preset { Chance = 0.4f, MaxChance = 0.6f, LowAffix = 0.5f, Health = 0.6f, Damage = 0.6f, Loot = 0.8f, MaxStars = 5, AffixShift = 2 };
                    case DifficultyLevel.Easy: return new Preset { Chance = 0.7f, MaxChance = 0.8f, LowAffix = 0.75f, Health = 0.8f, Damage = 0.8f, Loot = 0.9f, MaxStars = 7, AffixShift = 1 };
                    case DifficultyLevel.Hard: return new Preset { Chance = 1.4f, MaxChance = 1.15f, LowAffix = 1.5f, Health = 1.25f, Damage = 1.25f, Loot = 1.1f, MaxStars = 10, AffixShift = -1 };
                    case DifficultyLevel.VeryHard: return new Preset { Chance = 2f, MaxChance = 1.3f, LowAffix = 2.5f, Health = 1.5f, Damage = 1.5f, Loot = 1.25f, MaxStars = 10, AffixShift = -1 };
                    default: return new Preset { Chance = 1f, MaxChance = 1f, LowAffix = 1f, Health = 1f, Damage = 1f, Loot = 1f, MaxStars = 10, AffixShift = 0 };
                }
            }
        }

        internal static float ChanceFactor => Current.Chance;
        internal static float MaxChance => Mathf.Min(0.95f, Plugin.MaxChance.Value * Current.MaxChance);
        internal static int MaxStars => Mathf.Min(Plugin.MaxStars.Value, Current.MaxStars);
        internal static float HealthPerStar => Plugin.HealthPerExtraStar.Value * Current.Health;
        internal static float DamagePerStar => Plugin.DamagePerExtraStar.Value * Current.Damage;
        internal static float LootFactor => Current.Loot;
        internal static float LowStarAffixChance => Mathf.Clamp01(Plugin.LowStarAffixChance.Value * Current.LowAffix);
        internal static int FirstAffixStars => Mathf.Clamp(Plugin.FirstAffixStars.Value + Current.AffixShift, 1, 11);
        internal static int SecondAffixStars => Mathf.Clamp(Plugin.SecondAffixStars.Value + Current.AffixShift, 1, 11);
        internal static int ThirdAffixStars => Mathf.Clamp(Plugin.ThirdAffixStars.Value + Current.AffixShift, 1, 11);
    }
}
