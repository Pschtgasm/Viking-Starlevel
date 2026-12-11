using System;
using System.Collections.Generic;
using UnityEngine;

namespace VikingsStarlevel
{
    [Flags]
    public enum Affix
    {
        None = 0,
        // Elementar (hoechstens eine pro Gegner)
        Fiery = 1 << 0, Frozen = 1 << 1, Toxic = 1 << 2, Shocking = 1 << 3,
        // Defensiv
        Regenerating = 1 << 4, Shielded = 1 << 5, Reflecting = 1 << 6, Unstoppable = 1 << 7,
        // Offensiv
        Swift = 1 << 8, Berserker = 1 << 9, Vampiric = 1 << 10,
        // Spezial
        Explosive = 1 << 11, Summoner = 1 << 12, Blinking = 1 << 13,
        // Offensiv (ab 0.1.1)
        Draining = 1 << 14, Crushing = 1 << 15
    }

    internal static class Affixes
    {
        internal static readonly Affix[] All =
        {
            Affix.Fiery, Affix.Frozen, Affix.Toxic, Affix.Shocking,
            Affix.Regenerating, Affix.Shielded, Affix.Reflecting, Affix.Unstoppable,
            Affix.Swift, Affix.Berserker, Affix.Vampiric, Affix.Draining, Affix.Crushing,
            Affix.Explosive, Affix.Summoner, Affix.Blinking
        };
        internal const Affix Elemental = Affix.Fiery | Affix.Frozen | Affix.Toxic | Affix.Shocking;

        internal static bool Has(this Affix set, Affix a) => (set & a) != 0;

        internal static Affix Roll(int count, System.Random rnd)
        {
            Affix result = Affix.None;
            var pool = new List<Affix>();
            for (int n = 0; n < count; n++)
            {
                pool.Clear();
                foreach (Affix a in All)
                {
                    if (result.Has(a) || !Plugin.AffixEnabled[a].Value) continue;
                    if ((a & Elemental) != 0 && (result & Elemental) != 0) continue;
                    pool.Add(a);
                }
                if (pool.Count == 0) break;
                result |= pool[rnd.Next(pool.Count)];
            }
            return result;
        }

        // Valheim speichert die gewaehlte Sprache in PlayerPrefs ("language")
        private static float nextLangCheck;
        private static bool german;
        internal static bool German
        {
            get
            {
                if (Time.time >= nextLangCheck)
                {
                    nextLangCheck = Time.time + 5f;
                    german = PlayerPrefs.GetString("language", "English") == "German";
                }
                return german;
            }
        }

        internal static string Name(Affix a) => Name(a, German);

        /// <summary>Eigenschaft aus englischem oder deutschem Namen (Gross-/Kleinschreibung egal).</summary>
        internal static bool TryParse(string text, out Affix result)
        {
            text = text.Trim();
            foreach (Affix a in All)
                if (string.Equals(text, a.ToString(), StringComparison.OrdinalIgnoreCase)
                    || string.Equals(text, Name(a, true), StringComparison.OrdinalIgnoreCase))
                { result = a; return true; }
            result = Affix.None;
            return false;
        }

        internal static string Name(Affix a, bool de)
        {
            switch (a)
            {
                case Affix.Fiery: return de ? "Feurig" : "Fiery";
                case Affix.Frozen: return de ? "Eisig" : "Frozen";
                case Affix.Toxic: return de ? "Giftig" : "Toxic";
                case Affix.Shocking: return de ? "Blitzend" : "Shocking";
                case Affix.Regenerating: return de ? "Regenerierend" : "Regenerating";
                case Affix.Shielded: return de ? "Geschützt" : "Shielded";
                case Affix.Reflecting: return de ? "Spiegelnd" : "Reflecting";
                case Affix.Unstoppable: return de ? "Unaufhaltsam" : "Unstoppable";
                case Affix.Swift: return de ? "Flink" : "Swift";
                case Affix.Berserker: return de ? "Berserker" : "Berserker";
                case Affix.Vampiric: return de ? "Blutsaugend" : "Vampiric";
                case Affix.Explosive: return de ? "Explosiv" : "Explosive";
                case Affix.Summoner: return de ? "Rudelführer" : "Summoner";
                case Affix.Blinking: return de ? "Springend" : "Blinking";
                case Affix.Draining: return de ? "Zehrend" : "Draining";
                case Affix.Crushing: return de ? "Durchschlagend" : "Crushing";
            }
            return a.ToString();
        }

        internal static string Description(Affix a)
        {
            switch (a)
            {
                case Affix.Fiery: return "Attacks deal extra fire damage; resistant to fire. Orange glow.";
                case Affix.Frozen: return "Attacks deal extra frost damage (slows); resistant to frost. Blue glow.";
                case Affix.Toxic: return "Attacks deal extra poison damage; resistant to poison. Green glow.";
                case Affix.Shocking: return "Attacks deal extra lightning damage; resistant to lightning. Violet glow.";
                case Affix.Regenerating: return "Regenerates health every second.";
                case Affix.Shielded: return "Takes less damage from all sources.";
                case Affix.Reflecting: return "Reflects part of the physical damage back to the attacker.";
                case Affix.Unstoppable: return "Cannot be staggered or knocked back.";
                case Affix.Swift: return "Moves faster.";
                case Affix.Berserker: return "Deals more damage the more health it has lost.";
                case Affix.Vampiric: return "Heals itself for part of the damage it deals.";
                case Affix.Explosive: return "Explodes shortly after death.";
                case Affix.Summoner: return "Calls helpers of its own kind once when badly hurt.";
                case Affix.Blinking: return "Teleports next to its target from time to time.";
                case Affix.Draining: return "Every hit also drains stamina, even when blocked. Yellow-green glow.";
                case Affix.Crushing: return "Attacks cannot be blocked or parried and stagger and push much harder. Brown-orange glow.";
            }
            return "";
        }

        internal static Color GlowColor(Affix set)
        {
            if (set.Has(Affix.Fiery)) return new Color(1f, 0.45f, 0.1f);
            if (set.Has(Affix.Frozen)) return new Color(0.35f, 0.7f, 1f);
            if (set.Has(Affix.Toxic)) return new Color(0.4f, 1f, 0.25f);
            if (set.Has(Affix.Shocking)) return new Color(0.75f, 0.45f, 1f);
            if (set.Has(Affix.Vampiric) || set.Has(Affix.Berserker)) return new Color(0.9f, 0.1f, 0.15f);
            if (set.Has(Affix.Explosive)) return new Color(1f, 0.8f, 0.2f);
            if (set.Has(Affix.Crushing)) return new Color(0.8f, 0.45f, 0.2f);
            if (set.Has(Affix.Draining)) return new Color(0.7f, 0.9f, 0.2f);
            return new Color(1f, 0.95f, 0.8f);
        }

        internal static string Tags(Affix set)
        {
            var names = new List<string>();
            foreach (Affix a in All) if (set.Has(a)) names.Add(Name(a));
            return string.Join(", ", names);
        }
    }
}
