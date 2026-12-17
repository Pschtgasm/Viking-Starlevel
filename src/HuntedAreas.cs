using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace VikingsStarlevel
{
    /// <summary>
    /// Ueberjagte Gebiete (Config "8 - Hunted Areas"): Toetungen durch Spieler erhoehen den Jagddruck der Zone. Gespeichert in der
    /// ZDO des Zonen-Objekts (SpawnSystem, eins je 64-m-Zone, dauerhaft und synchronisiert). Ein Gebiet sind 3x3 Zonen.
    /// Neue Gegner bekommen dort je Stufe einen Stern mehr. Der Druck halbiert sich alle HuntHalfLifeDays Spieltage.
    /// </summary>
    internal static class HuntedAreas
    {
        private const string KeyHeat = "vsl_hunt", KeyTime = "vsl_hunttime", RpcKill = "VSL_Kill";
        private static readonly FieldInfo InstancesField = AccessTools.Field(typeof(SpawnSystem), "m_instances");
        private static readonly AccessTools.FieldRef<SpawnSystem, ZNetView> View = AccessTools.FieldRefAccess<SpawnSystem, ZNetView>("m_nview");
        private static readonly AccessTools.FieldRef<Character, HitData> LastHit = AccessTools.FieldRefAccess<Character, HitData>("m_lastHit");

        private static int shown;
        private static float seenTime;

        internal static void Reset() { shown = 0; seenTime = 0f; }

        [HarmonyPatch(typeof(SpawnSystem), "Awake")]
        private static class ZoneAwake
        {
            private static void Postfix(SpawnSystem __instance)
            {
                ZNetView nv = View(__instance);
                if (nv != null && nv.IsValid()) nv.Register<float>(RpcKill, (sender, amount) => Add(nv, amount));
            }
        }

        private static List<SpawnSystem> Zones => InstancesField?.GetValue(null) as List<SpawnSystem>;

        private static float Heat(ZNetView nv)
        {
            if (nv == null || !nv.IsValid() || ZNet.instance == null) return 0f;
            float heat = nv.GetZDO().GetFloat(KeyHeat, 0f);
            if (heat <= 0f) return 0f;
            float half = Plugin.HuntHalfLifeDays.Value * (EnvMan.instance != null ? EnvMan.instance.m_dayLengthSec : 1800f);
            double past = ZNet.instance.GetTimeSeconds() - nv.GetZDO().GetLong(KeyTime, 0L);
            return half <= 0f || past <= 0.0 ? heat : heat * Mathf.Pow(0.5f, (float)(past / half));
        }

        /// <summary>Beim Besitzer der Zone. amount kleiner 0: Zone zuruecksetzen.</summary>
        private static void Add(ZNetView nv, float amount)
        {
            if (nv == null || !nv.IsValid() || !nv.IsOwner() || ZNet.instance == null) return;
            // Deckel, damit sich auch ein lange bejagtes Gebiet in absehbarer Zeit erholt
            float cap = Plugin.HuntKillsPerLevel.Value * (Plugin.HuntMaxLevel.Value + 1);
            float heat = amount < 0f ? 0f : Mathf.Min(cap, Heat(nv) + amount);
            nv.GetZDO().Set(KeyHeat, heat);
            nv.GetZDO().Set(KeyTime, (long)ZNet.instance.GetTimeSeconds());
        }

        private static void Send(ZNetView nv, float amount)
        {
            if (!nv.HasOwner()) nv.ClaimOwnership();
            nv.InvokeRPC(RpcKill, amount);
        }

        /// <summary>Jagddruck im Gebiet (3x3 Zonen um pos), in Toetungen.</summary>
        internal static float AreaHeat(Vector3 pos)
        {
            List<SpawnSystem> zones = Zones;
            if (zones == null) return 0f;
            float sum = 0f;
            foreach (SpawnSystem z in zones)
                if (z != null && Near(z.transform.position, pos, 96f)) sum += Heat(View(z));
            return sum;
        }

        private static bool Near(Vector3 a, Vector3 b, float d) => Mathf.Abs(a.x - b.x) <= d && Mathf.Abs(a.z - b.z) <= d;

        internal static int Level(Vector3 pos)
        {
            if (!Plugin.HuntEnabled.Value || Character.InInterior(pos)) return 0;
            return Mathf.Clamp(Mathf.FloorToInt(AreaHeat(pos) / Mathf.Max(1, Plugin.HuntKillsPerLevel.Value)), 0, Plugin.HuntMaxLevel.Value);
        }

        internal static void AddKills(Vector3 pos, float kills)
        {
            List<SpawnSystem> zones = Zones;
            if (zones == null) return;
            foreach (SpawnSystem z in zones)
                if (z != null && Near(z.transform.position, pos, 32f) && View(z) != null && View(z).IsValid()) { Send(View(z), kills); return; }
        }

        internal static void Clear(Vector3 pos)
        {
            List<SpawnSystem> zones = Zones;
            if (zones == null) return;
            foreach (SpawnSystem z in zones)
                if (z != null && Near(z.transform.position, pos, 96f) && View(z) != null && View(z).IsValid()) Send(View(z), -1f);
        }

        /// <summary>Beim Besitzer des Gegners. Zaehlt nur, was ein Spieler draussen und ausserhalb einer Basis toetet.</summary>
        internal static void OnDeath(Character c)
        {
            if (!Plugin.HuntEnabled.Value || c.IsPlayer() || c.IsBoss() || c.IsTamed()) return;
            ZNetView nv = EliteCreature.NView(c);
            if (nv == null || !nv.IsValid() || !nv.IsOwner() || !(EliteCreature.AI(c) is MonsterAI)) return;
            EliteCreature e = EliteCreature.Of(c);
            if (e != null && e.IsMinion) return;
            HitData hit = LastHit(c);
            if (hit == null || !(hit.GetAttacker() is Player)) return;
            Vector3 pos = c.transform.position;
            if (Character.InInterior(pos) || EffectArea.IsPointInsideArea(pos, EffectArea.Type.PlayerBase, 0f) != null) return;
            AddKills(pos, 1f);
        }

        /// <summary>Alle paar Sekunden beim eigenen Spieler: Hinweis, wenn das Gebiet eine neue Stufe erreicht oder betreten wird.</summary>
        internal static void Tick(Player me)
        {
            int level = Level(me.transform.position);
            if (level >= shown)
            {
                if (level > shown && MessageHud.instance != null)
                {
                    string col = level >= 3 ? "#F0291F" : level == 2 ? "#FF8C1A" : "#FFC832";
                    MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, Affixes.German
                        ? "<color=" + col + ">Dieses Gebiet ist überjagt (Stufe " + level + ")</color>\nNeue Gegner sind hier stärker."
                        : "<color=" + col + ">This area is overhunted (level " + level + ")</color>\nNew enemies are stronger here.");
                }
                shown = level; seenTime = Time.time;
            }
            else if (Time.time - seenTime > 120f) shown = level;   // nicht bei jedem Schritt ueber die Grenze erneut melden
        }
    }
}
