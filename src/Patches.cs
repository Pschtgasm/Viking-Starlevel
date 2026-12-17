using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace VikingsStarlevel
{
    internal static class Patches
    {
        // ---- Komponente an alle KI-Kreaturen haengen -------------------------------------
        [HarmonyPatch(typeof(Character), "Awake")]
        private static class CharacterAwake
        {
            private static void Postfix(Character __instance)
            {
                if (__instance is Player || __instance.GetComponent<BaseAI>() == null) return;
                if (__instance.GetComponent<EliteCreature>() == null) __instance.gameObject.AddComponent<EliteCreature>();
            }
        }

        // ---- Lebenspunkte ueber 2 Sterne -----------------------------------------------------
        [HarmonyPatch(typeof(Character), "SetupMaxHealth")]
        private static class MaxHealth
        {
            private static bool Prefix(Character __instance)
            {
                int level = __instance.GetLevel();
                if (__instance.IsPlayer()) return true;
                bool champ = Champions.IsChampion(__instance);
                if (level <= 3 && !champ) return true;
                float factor = level <= 3 ? level : 3f + (level - 3) * Difficulty.HealthPerStar;
                if (champ) factor *= 1f + Plugin.ChampHealthBonus.Value;
                __instance.SetMaxHealth(__instance.GetMaxHealthBase() * factor);
                return false;
            }
        }

        // ---- Schaden ueber 2 Sterne ----------------------------------------------------------
        [HarmonyPatch(typeof(Attack), "GetLevelDamageFactor")]
        private static class DamageFactor
        {
            private static void Postfix(Humanoid ___m_character, ref float __result)
            {
                if (___m_character == null) return;
                int level = ___m_character.GetLevel();
                if (level > 3) __result = 2f + (level - 3) * Difficulty.DamagePerStar;
            }
        }

        // ---- Aussehen: ab 3 Sternen das Aussehen der hoechsten Vanilla-Stufe ------------------
        [HarmonyPatch(typeof(LevelEffects), "SetupLevelVisualization")]
        private static class LevelVisual
        {
            private static readonly System.Reflection.FieldInfo Setups = AccessTools.Field(typeof(LevelEffects), "m_levelSetups");
            private static void Prefix(LevelEffects __instance, ref int level)
            {
                if (level <= 3) return;
                if (Setups?.GetValue(__instance) is ICollection list && list.Count > 0) level = Mathf.Min(level, list.Count + 1);
            }
        }

        // ---- Beute: Vanilla verdoppelt pro Stern -> bei 2 Sternen deckeln, dann eigener Bonus --
        [HarmonyPatch(typeof(CharacterDrop), "GenerateDropList")]
        private static class Drops
        {
            private static void Prefix(Character ___m_character, out int __state)
            {
                __state = 0;
                if (___m_character == null) return;
                int level = ___m_character.GetLevel();
                if (level > 3) { __state = level; EliteCreature.Level(___m_character) = 3; }
            }

            // Zuerst laufen, damit andere Mods (z. B. EpicLoot Lucky Loot) im Postfix schon die echte Stufe sehen.
            [HarmonyPriority(Priority.First)]
            private static void Postfix(Character ___m_character, int __state, List<KeyValuePair<GameObject, int>> __result)
            {
                if (___m_character == null) return;
                if (__state > 0) EliteCreature.Level(___m_character) = __state;
                EliteCreature e = EliteCreature.Of(___m_character);
                if (e == null || __result == null) return;
                int affixCount = 0;
                foreach (Affix a in Affixes.All) if (e.Affixes.Has(a)) affixCount++;
                float mult = 1f + (Mathf.Max(0, e.Stars - 2) * Plugin.LootPerExtraStar.Value + affixCount * Plugin.LootPerAffix.Value) * Difficulty.LootFactor;
                if (mult <= 1.001f) return;
                for (int i = 0; i < __result.Count; i++)
                {
                    float amount = __result[i].Value * mult;
                    int n = Mathf.FloorToInt(amount);
                    if (Random.value < amount - n) n++;
                    __result[i] = new KeyValuePair<GameObject, int>(__result[i].Key, Mathf.Max(__result[i].Value, n));
                }
            }
        }

        // ---- Name: Sternenzahl und Eigenschaften -----------------------------------------------
        [HarmonyPatch(typeof(Character), "GetHoverName")]
        private static class HoverName
        {
            private static void Postfix(Character __instance, ref string __result)
            {
                EliteCreature e = EliteCreature.Of(__instance);
                if (e == null) return;
                ZNetView nv = EliteCreature.NView(__instance);
                if (e.IsChampion && nv != null && nv.IsValid())
                {
                    ZDO z = nv.GetZDO();
                    __result = "<color=#FFCC40>" + Champions.DisplayName(z.GetString(Champions.KeyName)) + Champions.SlayerTitle(z.GetString(Champions.KeySlayer)) + "</color> (" + __result + ")";
                    int guards = Escort.Count(z.GetString(Champions.KeyId), __instance.transform.position);
                    if (guards > 0) __result += " <color=#9CC8FF>[" + (Affixes.German ? "Gefolge: " : "Guards: ") + guards + "]</color>";
                }
                else if (e.EscortOf.Length > 0)
                    __result += " <color=#9CC8FF>[" + (Affixes.German ? "Gefolge" : "Guard") + "]</color>";
                else if (e.Affixes != Affix.None && Plugin.ColoredName.Value)
                    __result = "<color=#" + ColorUtility.ToHtmlStringRGB(Affixes.GlowColor(e.Affixes)) + ">" + __result + "</color>";
                bool hud = HudMarks.InHudUpdate; // am Lebensbalken uebernehmen Sterne/Symbole
                if (e.Stars > 2 && !(hud && HudMarks.StarsOn)) __result += " <color=#FFC832>" + e.Stars + Plugin.StarSymbol.Value + "</color>";
                if (e.Affixes != Affix.None && Plugin.ShowAffixNames.Value && !(hud && HudMarks.IconsOn))
                    __result += " <color=#" + ColorUtility.ToHtmlStringRGB(Affixes.GlowColor(e.Affixes)) + ">[" + Affixes.Tags(e.Affixes) + "]</color>";
            }
        }

        // ---- Angreiferseite: Elementarschaden, Berserker, Lebensraub ---------------------------
        [HarmonyPatch(typeof(Character), nameof(Character.Damage))]
        private static class OutgoingDamage
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || !hit.HaveAttacker()) return;
                Character attacker = hit.GetAttacker();
                if (attacker == null || attacker == __instance) return;
                EliteCreature e = EliteCreature.Of(attacker);
                if (e == null || e.Affixes == Affix.None) return;
                Affix a = e.Affixes;

                if (a.Has(Affix.Berserker))
                {
                    float missing = 1f - attacker.GetHealth() / Mathf.Max(1f, attacker.GetMaxHealth());
                    hit.m_damage.Modify(1f + Plugin.BerserkerMax.Value * Mathf.Clamp01(missing));
                }

                float phys = hit.GetTotalPhysicalDamage();
                float extra = phys * Plugin.ElementalDamage.Value;
                if (a.Has(Affix.Fiery)) hit.m_damage.m_fire += extra;
                if (a.Has(Affix.Frozen)) hit.m_damage.m_frost += extra;
                if (a.Has(Affix.Toxic)) hit.m_damage.m_poison += extra;
                if (a.Has(Affix.Shocking)) hit.m_damage.m_lightning += extra;

                if (a.Has(Affix.Vampiric) && !attacker.IsDead())
                    attacker.Heal(hit.GetTotalDamage() * Plugin.VampiricPercent.Value, true);

                if (a.Has(Affix.Crushing))
                {
                    hit.m_blockable = false; // kein Blocken, keine Parade
                    hit.m_staggerMultiplier *= Plugin.CrushingStagger.Value;
                    hit.m_pushForce *= Plugin.CrushingStagger.Value;
                }
            }
        }

        // ---- Zehrend: Ausdauer abziehen, beim Besitzer des Spielers (auch wenn geblockt) -------
        [HarmonyPatch(typeof(Character), "RPC_Damage")]
        private static class StaminaDrain
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || !(__instance is Player player) || player.IsDead() || player.IsDodgeInvincible() || !hit.HaveAttacker()) return;
                EliteCreature e = EliteCreature.Of(hit.GetAttacker());
                if (e == null || !e.Affixes.Has(Affix.Draining)) return;
                player.UseStamina(Plugin.DrainStamina.Value + Plugin.DrainPerStar.Value * Mathf.Max(0, e.Stars));
            }
        }

        // ---- Eisig: Vanilla-Frost verlangsamt nur nach Anteil an den max. Lebenspunkten (kleiner
        //      Frostanteil = kaum spuerbar). Darum beim Besitzer des Ziels Frost fest fuer X Sekunden.
        // Unaufhaltsam: auch Parade, Blocken und Stagger-Schaden bringen ihn nicht ins Taumeln
        [HarmonyPatch(typeof(Character), "RPC_Stagger")]
        private static class UnstoppableNoStagger
        {
            private static bool Prefix(Character __instance)
            {
                EliteCreature e = EliteCreature.Of(__instance);
                return e == null || !e.Affixes.Has(Affix.Unstoppable);
            }
        }

        [HarmonyPatch(typeof(Character), "AddStaggerDamage")]
        private static class UnstoppableNoStaggerDamage
        {
            private static bool Prefix(Character __instance, ref bool __result)
            {
                EliteCreature e = EliteCreature.Of(__instance);
                if (e == null || !e.Affixes.Has(Affix.Unstoppable)) return true;
                __result = false;
                return false;
            }
        }

        [HarmonyPatch(typeof(Character), "RPC_Damage")]
        private static class FrozenSlow
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || __instance.IsDead() || !hit.HaveAttacker() || __instance.IsDodgeInvincible()) return;
                Character attacker = hit.GetAttacker();
                if (attacker == null || attacker == __instance) return;
                EliteCreature e = EliteCreature.Of(attacker);
                if (e == null || !e.Affixes.Has(Affix.Frozen)) return;
                ZNetView nv = EliteCreature.NView(__instance);
                if (nv == null || !nv.IsValid() || !nv.IsOwner()) return;

                float seconds = Plugin.FrozenSlowSeconds.Value + Plugin.FrozenSlowPerStar.Value * Mathf.Max(0, e.Stars);
                if (seconds <= 0f) return;
                StatusEffect se = __instance.GetSEMan().AddStatusEffect(SEMan.s_statusEffectFrost, true, 0, 0f, 0);
                if (se != null) // nur fuer Optik und Ton; jeder Treffer frischt die volle Dauer auf
                {
                    se.m_ttl = seconds;
                    se.ResetTime();
                }
                FrozenUntil[__instance] = Time.time + seconds;
            }
        }

        // Eigene Verlangsamung: Vanilla-Frost bremst gar nicht, sobald das Ziel irgendeine
        // Frostresistenz hat (Ruestung, Umhang, Essen, Met, andere Mods).
        internal static readonly Dictionary<Character, float> FrozenUntil = new Dictionary<Character, float>();
        private static readonly AccessTools.FieldRef<SEMan, Character> SemanCharacter = AccessTools.FieldRefAccess<SEMan, Character>("m_character");

        [HarmonyPatch(typeof(SEMan), "ApplyStatusEffectSpeedMods")]
        private static class FrozenSpeed
        {
            private static void Postfix(SEMan __instance, ref float speed)
            {
                if (FrozenUntil.Count == 0) return;
                Character c = SemanCharacter(__instance);
                if (c == null || !FrozenUntil.TryGetValue(c, out float until)) return;
                if (Time.time >= until || c.IsDead()) { FrozenUntil.Remove(c); return; }

                float slow = 1f - Plugin.FrozenSpeedFactor.Value; // Anteil, um den gebremst wird
                HitData.DamageModifier mod = c.GetDamageModifiers(null).m_frost;
                if (mod == HitData.DamageModifier.Immune || mod == HitData.DamageModifier.Ignore) return;
                if (mod == HitData.DamageModifier.Resistant || mod == HitData.DamageModifier.VeryResistant
                    || mod == HitData.DamageModifier.SlightlyResistant) slow *= Plugin.FrozenResistantShare.Value;
                speed *= 1f - slow;
            }
        }

        // ---- Zielseite (beim Besitzer): Resistenz, Schild, Spiegeln, Unaufhaltsam --------------
        [HarmonyPatch(typeof(Character), "RPC_Damage")]
        private static class IncomingDamage
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null) return;
                EliteCreature e = EliteCreature.Of(__instance);
                if (e != null && e.IsChampion) Champions.OnHit(__instance);
                if (e != null && e.IsChampion && !__instance.IsDead() && Plugin.EscortReduction.Value > 0f
                    && Escort.Count(e.ChampionId, __instance.transform.position) > 0)
                    hit.m_damage.Modify(1f - Plugin.EscortReduction.Value);   // das Gefolge schuetzt den Champion
                if (e == null || e.Affixes == Affix.None || __instance.IsDead()) return;
                Affix a = e.Affixes;
                float physBefore = hit.GetTotalPhysicalDamage();

                float keep = 1f - Plugin.ElementalResist.Value;
                if (a.Has(Affix.Fiery)) hit.m_damage.m_fire *= keep;
                if (a.Has(Affix.Frozen)) hit.m_damage.m_frost *= keep;
                if (a.Has(Affix.Toxic)) hit.m_damage.m_poison *= keep;
                if (a.Has(Affix.Shocking)) hit.m_damage.m_lightning *= keep;

                if (a.Has(Affix.Shielded)) hit.m_damage.Modify(1f - Plugin.ShieldReduction.Value);

                if (a.Has(Affix.Unstoppable)) { hit.m_pushForce = 0f; hit.m_staggerMultiplier = 0f; }

                if (a.Has(Affix.Reflecting) && physBefore > 0f && hit.HaveAttacker())
                {
                    Character attacker = hit.GetAttacker();
                    if (attacker != null && attacker != __instance && !attacker.IsDead())
                    {
                        var back = new HitData();
                        back.m_damage.m_damage = physBefore * Plugin.ReflectPercent.Value;
                        back.m_point = attacker.GetCenterPoint();
                        back.m_dir = (attacker.transform.position - __instance.transform.position).normalized;
                        back.m_blockable = false;
                        back.m_dodgeable = false;
                        attacker.Damage(back); // ohne Angreifer -> keine Endlosschleife zwischen zwei Spiegelnden
                    }
                }
            }
        }

        // ---- Tod: Explosion -----------------------------------------------------------------
        [HarmonyPatch(typeof(Character), "OnDeath")]
        private static class Death
        {
            private static void Prefix(Character __instance)
            {
                try { Champions.OnDeath(__instance); } catch (System.Exception ex) { Plugin.Log.LogWarning("Champion death: " + ex); }
                try { Escort.OnDeath(__instance); HuntedAreas.OnDeath(__instance); } catch (System.Exception ex) { Plugin.Log.LogWarning("Death: " + ex); }
                EliteCreature e = EliteCreature.Of(__instance);
                if (e == null || !e.Affixes.Has(Affix.Explosive)) return;
                ZNetView nv = EliteCreature.NView(__instance);
                if (nv == null || !nv.IsValid() || !nv.IsOwner()) return;
                Visuals.BroadcastExplosion(__instance.transform.position,
                    Plugin.ExplosionBaseDamage.Value + Plugin.ExplosionPerStar.Value * e.Stars, Plugin.ExplosionRadius.Value);
            }
        }
    }
}
