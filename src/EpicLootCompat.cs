using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace VikingsStarlevel
{
    // Optionale Anbindung an EpicLoot (keine harte Abhaengigkeit, alles per Reflection).
    // EpicLoot wuerfelt seine Beute nach der Gegnerstufe, hat aber nur Tabellen bis Stufe 6 (5 Sterne);
    // hoehere Stufen fallen auf Stufe 6 zurueck. Darum gibt es ab 6 Sternen zusaetzliche Wuerfe.
    // Alle EpicLoot-Wege (Tod, Ragdoll, Lucky Loot) laufen durch EpicLootDropsHelper.OnCharacterDeath(string, int, Vector3).
    internal static class EpicLootCompat
    {
        internal const string Guid = "randyknapp.mods.epicloot";
        private const int MaxTableStars = 5;

        private static MethodInfo _onDeath;
        private static bool _inside;

        internal static bool Active => _onDeath != null;

        internal static void Init(Harmony harmony)
        {
            if (!Chainloader.PluginInfos.ContainsKey(Guid)) return;
            try
            {
                Type helper = AccessTools.TypeByName("EpicLoot.EpicLootDropsHelper");
                _onDeath = helper == null ? null : AccessTools.Method(helper, "OnCharacterDeath", new[] { typeof(string), typeof(int), typeof(Vector3) });
                if (_onDeath == null)
                {
                    Plugin.Log.LogWarning("EpicLoot found, but EpicLootDropsHelper.OnCharacterDeath is missing – no extra EpicLoot rolls.");
                    return;
                }
                harmony.Patch(_onDeath, postfix: new HarmonyMethod(typeof(EpicLootCompat), nameof(Postfix)));
                Plugin.Log.LogInfo("EpicLoot found: extra EpicLoot rolls for enemies above " + MaxTableStars + " stars.");
            }
            catch (Exception ex)
            {
                _onDeath = null;
                Plugin.Log.LogWarning("EpicLoot support disabled: " + ex.Message);
            }
        }

        /// <summary>Zusaetzliche EpicLoot-Wuerfe fuer eine Stufe (Sterne + 1).</summary>
        internal static int ExtraRolls(int level)
        {
            int above = level - 1 - MaxTableStars;
            if (above <= 0 || !Plugin.EpicLootBonus.Value) return 0;
            float rolls = above * Plugin.EpicLootRollsPerStar.Value * Difficulty.LootFactor;
            int n = Mathf.FloorToInt(rolls);
            if (UnityEngine.Random.value < rolls - n) n++;
            return n;
        }

        private static void Postfix(string __0, int __1, Vector3 __2)
        {
            if (_inside) return;
            bool champ = Time.time - Champions.LastDeathTime < 3f && Vector3.Distance(__2, Champions.LastDeathPos) < 5f;
            int n = champ ? Plugin.ChampEpicLootRolls.Value : ExtraRolls(__1);
            if (n <= 0) return;
            _inside = true;
            try
            {
                for (int i = 0; i < n; i++) _onDeath.Invoke(null, new object[] { __0, __1, __2 });
                Plugin.Log.LogDebug("EpicLoot: " + n + " extra roll(s) for " + __0 + " (" + (__1 - 1) + " stars)");
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("EpicLoot extra roll failed: " + ex.Message);
            }
            finally
            {
                _inside = false;
            }
        }
    }
}
