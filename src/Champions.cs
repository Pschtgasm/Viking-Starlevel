using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Random = UnityEngine.Random;

namespace VikingsStarlevel
{
    /// <summary>
    /// Champions: seltene, benannte Gegner mit Hoechststerne und 3 Eigenschaften (Config "7 - Champions").
    /// Gewuerfelt vom Besitzer in EliteCreature.Roll, Name als Bausteine in der ZDO (jeder sieht ihn in seiner Sprache).
    /// </summary>
    internal static class Champions
    {
        internal const string KeyChamp = "vsl_champ", KeyName = "vsl_champname", KeyHit = "vsl_champhit",
            KeyId = "vsl_champid", KeySlayer = "vsl_champslayer";
        internal const string GlobalKeyLast = "vsl_champlast";
        internal const string CustomDataKey = "vsl_champion";   // an der Trophaee: Vorname|Eigenschaft|Gegner|Tag|Sieger|Opfer
        internal static readonly Color Gold = new Color(1f, 0.8f, 0.25f);

        internal static readonly string[] FirstNames =
        {
            "Grimbart", "Skadi", "Ulfr", "Hrafna", "Bjarki", "Sigrun", "Thorvald", "Ylva", "Kolbeinn", "Ragna",
            "Hakon", "Gunnhild", "Ormarr", "Svala", "Eyvind", "Thyra", "Brandr", "Asta", "Vigdis", "Hjalmar",
            "Torgrim", "Ingrid", "Sneglu", "Halla"
        };

        // Beiname nach der wichtigsten Eigenschaft (Reihenfolge wie Affixes.All)
        private static readonly Dictionary<Affix, string[]> Epithets = new Dictionary<Affix, string[]>
        {
            { Affix.Fiery, new[] { "Glutherz", "the Emberheart" } },
            { Affix.Frozen, new[] { "Eisherz", "the Frostborn" } },
            { Affix.Toxic, new[] { "Sumpfatem", "the Bogbreath" } },
            { Affix.Shocking, new[] { "Donnerfaust", "the Thunderfist" } },
            { Affix.Regenerating, new[] { "der Unsterbliche", "the Undying" } },
            { Affix.Shielded, new[] { "Eisenhaut", "the Ironhide" } },
            { Affix.Reflecting, new[] { "Spiegelschild", "the Mirrorshield" } },
            { Affix.Unstoppable, new[] { "Felsenbrecher", "the Unbroken" } },
            { Affix.Swift, new[] { "Sturmlauf", "the Stormrunner" } },
            { Affix.Berserker, new[] { "der Rasende", "the Raging" } },
            { Affix.Vampiric, new[] { "der Blutdurstige", "the Bloodthirsty" } },
            { Affix.Draining, new[] { "Kraftzehrer", "the Lifeleech" } },
            { Affix.Crushing, new[] { "Knochenbrecher", "the Bonecrusher" } },
            { Affix.Explosive, new[] { "Feuerbringer", "the Firebringer" } },
            { Affix.Summoner, new[] { "Rudelruf", "the Packcaller" } },
            { Affix.Blinking, new[] { "Schattenschritt", "the Shadowstep" } },
        };

        // ---- Name -----------------------------------------------------------------------------
        /// <summary>Gespeicherte Bausteine "Vorname|Eigenschaft" in einen Namen der Spielsprache.</summary>
        internal static string DisplayName(string key)
        {
            if (string.IsNullOrEmpty(key)) return "?";
            string[] p = key.Split('|');
            int first = p.Length > 0 && int.TryParse(p[0], out int f) ? f : 0;
            string name = FirstNames[Mathf.Clamp(first, 0, FirstNames.Length - 1)];
            if (p.Length > 1 && int.TryParse(p[1], out int a) && Enum.IsDefined(typeof(Affix), a) && Epithets.TryGetValue((Affix)a, out string[] e))
                name += " " + (Affixes.German ? e[0] : e[1]);
            return name;
        }

        /// <summary>Beiname eines Rachechampions, leer bei normalen.</summary>
        internal static string SlayerTitle(string victim) =>
            string.IsNullOrEmpty(victim) ? "" : Affixes.German ? ", Bezwinger von " + victim : ", Slayer of " + victim;

        private static string RollName(Affix affixes)
        {
            var list = new List<Affix>();
            foreach (Affix a in Affixes.All) if (affixes.Has(a)) list.Add(a);
            Affix main = list.Count > 0 ? list[Random.Range(0, list.Count)] : Affix.None;
            return Random.Range(0, FirstNames.Length) + "|" + (int)main;
        }

        internal static bool IsChampion(Character c)
        {
            ZNetView nv = c != null ? EliteCreature.NView(c) : null;
            return nv != null && nv.IsValid() && nv.GetZDO().GetBool(KeyChamp);
        }

        internal static bool Allowed(string prefab)
        {
            foreach (string s in Plugin.ChampAllowed.Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                if (string.Equals(s.Trim(), prefab, StringComparison.OrdinalIgnoreCase)) return true;
            if (Plugin.ChampAllowSea.Value && (prefab == "Serpent" || prefab == "BonemawSerpent")) return true;
            return false;
        }

        internal static List<string> AllowedList()
        {
            var l = new List<string>();
            foreach (string s in Plugin.ChampAllowed.Value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) l.Add(s.Trim());
            foreach (string s in new[] { "Serpent", "BonemawSerpent" }) if (!l.Contains(s)) l.Add(s);
            return l;
        }

        // ---- Wuerfeln (nur Besitzer) -------------------------------------------------------------
        /// <summary>Aus EliteCreature.Roll: wird dieser Gegner ein Champion? Dann ist alles festgelegt.</summary>
        internal static bool TryRoll(EliteCreature e, ZDO zdo, Vector3 pos, int bosses)
        {
            if (!Plugin.ChampEnabled.Value || !Allowed(global::Utils.GetPrefabName(e.gameObject))) return false;
            if (bosses < Plugin.ChampMinBosses.Value) return false;
            if (new Vector2(pos.x, pos.z).magnitude < Plugin.ChampMinDistance.Value) return false;
            if (EffectArea.IsPointInsideArea(pos, EffectArea.Type.PlayerBase, 30f) != null) return false;
            if (Plugin.ChampOnlyNight.Value && EnvMan.instance != null && EnvMan.IsDay()) return false;
            int day = EnvMan.instance != null ? EnvMan.instance.GetDay() : 0;
            if (ZoneSystem.instance != null && ZoneSystem.instance.GetGlobalKey(GlobalKeyLast, out string last)
                && int.TryParse(last, out int lastDay) && day - lastDay < Plugin.ChampCooldownDays.Value) return false;
            if (Random.value >= Plugin.ChampChance.Value * Difficulty.ChanceFactor) return false;

            Make(e.Character, zdo);
            if (ZoneSystem.instance != null)
            {
                ZoneSystem.instance.RemoveGlobalKey(GlobalKeyLast);
                ZoneSystem.instance.SetGlobalKey(GlobalKeyLast + " " + day);
            }
            return true;
        }

        /// <summary>Champion festlegen (auch vsl_champion): Name, Hoechststerne, 3 Eigenschaften, Ankuendigung.</summary>
        internal static void Make(Character c, ZDO zdo)
        {
            Affix aff = Affixes.Roll(3, new System.Random(Random.Range(int.MinValue, int.MaxValue)));
            string name = RollName(aff);
            zdo.Set(KeyChamp, true);
            zdo.Set(KeyName, name);
            zdo.Set(KeyHit, ZNet.instance != null ? (long)ZNet.instance.GetTimeSeconds() : 0L);
            zdo.Set(EliteCreature.KeyAffix, (int)aff);
            zdo.Set(EliteCreature.KeyInit, true);
            c.SetLevel(Mathf.Max(1, Difficulty.MaxStars) + 1);
            string id = NewId(zdo);
            Broadcast(MsgSpawn, c.transform.position, name, global::Utils.GetPrefabName(c.gameObject), "", id, "");
            Escort.Spawn(c, id);
            Plugin.Log.LogInfo("Champion: " + DisplayName(name) + " (" + global::Utils.GetPrefabName(c.gameObject) + ") at " + c.transform.position);
        }

        private static string NewId(ZDO zdo)
        {
            string id = System.Guid.NewGuid().ToString("N");
            zdo.Set(KeyId, id);
            return id;
        }

        /// <summary>
        /// Rachechampion (Besitzer des Gegners): ein vorhandener Gegner steigt auf, weil er einen Spieler getoetet hat. Er behaelt seine
        /// Sterne plus RevengeExtraStars und moeglichst seine Eigenschaften. Ein Champion bekommt nur den neuen Titel. Ohne Gefolge.
        /// </summary>
        internal static void Rise(EliteCreature e, string victim, long victimId)
        {
            Character c = e.Character;
            ZNetView nv = EliteCreature.NView(c);
            if (nv == null || !nv.IsValid() || !nv.IsOwner() || c.IsDead()) return;
            ZDO zdo = nv.GetZDO();
            victim = (victim ?? "").Replace('|', '/').Replace('\n', ' ');
            zdo.Set(KeySlayer, victim);
            zdo.Set(KeyHit, ZNet.instance != null ? (long)ZNet.instance.GetTimeSeconds() : 0L);
            string id = zdo.GetString(KeyId);
            if (id.Length == 0) id = NewId(zdo);

            if (!zdo.GetBool(KeyChamp))
            {
                Affix old = (Affix)zdo.GetInt(EliteCreature.KeyAffix), aff = Affix.None;
                int best = -1;
                for (int i = 0; i < 100; i++)
                {
                    Affix a = Affixes.Roll(3, new System.Random(Random.Range(int.MinValue, int.MaxValue)));
                    int same = 0;
                    foreach (Affix x in Affixes.All) if (a.Has(x) && old.Has(x)) same++;
                    if (same > best) { best = same; aff = a; }
                }
                zdo.Set(KeyChamp, true);
                zdo.Set(KeyName, RollName(aff));
                zdo.Set(EliteCreature.KeyAffix, (int)aff);
                zdo.Set(EliteCreature.KeyInit, true);
                int stars = Mathf.Max(e.Stars, Mathf.Min(e.Stars + Plugin.RevengeExtraStars.Value, Difficulty.MaxStars));
                c.SetLevel(stars + 1);
                c.SetHealth(c.GetMaxHealth());
            }
            string prefab = global::Utils.GetPrefabName(c.gameObject);
            Broadcast(MsgRevenge, c.transform.position, zdo.GetString(KeyName), prefab, victim, id, victimId.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Plugin.Log.LogInfo("Revenge champion: " + DisplayName(zdo.GetString(KeyName)) + " (" + prefab + ", " + e.Stars + " stars) at " + c.transform.position);
        }

        /// <summary>Rachechampions warten laenger, damit das Opfer zurueckkehren kann. 0 = nie.</summary>
        internal static float VanishMinutes(ZDO zdo) =>
            zdo.GetString(KeySlayer).Length > 0 ? Plugin.RevengeVanishMinutes.Value : Plugin.ChampVanishMinutes.Value;

        // ---- Verschwinden (Besitzer) ---------------------------------------------------------------
        internal static void OnHit(Character c)
        {
            ZNetView nv = EliteCreature.NView(c);
            if (nv != null && nv.IsValid() && nv.IsOwner() && nv.GetZDO().GetBool(KeyChamp) && ZNet.instance != null)
                nv.GetZDO().Set(KeyHit, (long)ZNet.instance.GetTimeSeconds());
        }

        /// <summary>
        /// Naeher als so viele Meter an einem Spieler verschwindet niemand. Muss klein bleiben: Valheim rechnet Kreaturen je
        /// nach Simulationsdistanz und Richtung nur bis 32 m sicher, dahinter hat der Champion keinen Besitzer und friert ein.
        /// </summary>
        internal const float VanishDistance = 30f;

        /// <summary>firstCheck: gerade erst geladen. Ist die Zeit schon um, war er laengst weg, egal wie nah der Spieler ist.</summary>
        internal static void CheckVanish(EliteCreature e, bool firstCheck)
        {
            if (ZNet.instance == null) return;
            ZNetView nv = EliteCreature.NView(e.Character);
            ZDO zdo = nv.GetZDO();
            float minutes = VanishMinutes(zdo);
            if (minutes <= 0f) return;
            long now = (long)ZNet.instance.GetTimeSeconds();
            long last = zdo.GetLong(KeyHit, long.MinValue);
            if (last == long.MinValue) { zdo.Set(KeyHit, now); return; } // alte ZDO ohne Wert: ab jetzt zaehlen
            if (now - last < minutes * 60f) return;
            if (!firstCheck && Player.IsPlayerInRange(e.transform.position, VanishDistance)) return;
            Plugin.Log.LogInfo("Champion vanished: " + DisplayName(zdo.GetString(KeyName)) + " at " + e.transform.position);
            Broadcast(MsgVanish, e.transform.position, zdo.GetString(KeyName), global::Utils.GetPrefabName(e.gameObject), "", zdo.GetString(KeyId), "");
            Escort.Dismiss(zdo.GetString(KeyId));
            nv.Destroy();
        }

        // ---- Tod (Besitzer): Belohnung + Nachricht ---------------------------------------------------
        private static readonly AccessTools.FieldRef<Character, HitData> LastHit = AccessTools.FieldRefAccess<Character, HitData>("m_lastHit");
        internal static Vector3 LastDeathPos = new Vector3(1e9f, 0, 0);
        internal static float LastDeathTime = -100f;

        private static readonly string[] BiomeMaterial = { "Flint", "Copper", "Iron", "Silver", "BlackMetal", "Eitr", "FlametalNew", "Silver" };

        internal static void OnDeath(Character c)
        {
            ZNetView nv = EliteCreature.NView(c);
            if (nv == null || !nv.IsValid() || !nv.IsOwner() || !nv.GetZDO().GetBool(KeyChamp)) return;
            string name = nv.GetZDO().GetString(KeyName);
            string slayer = nv.GetZDO().GetString(KeySlayer);
            string prefab = global::Utils.GetPrefabName(c.gameObject);
            Vector3 pos = c.transform.position;
            LastDeathPos = pos; LastDeathTime = Time.time;

            string killer = "";
            HitData hit = LastHit(c);
            if (hit != null && hit.GetAttacker() is Player p) killer = p.GetPlayerName();

            int day = EnvMan.instance != null ? EnvMan.instance.GetDay() : 0;
            GameObject trophy = TrophyItems.Prefab(prefab);
            if (trophy != null)
            {
                ItemDrop d = Spawn(trophy, pos, 1);
                if (d != null)
                {
                    d.m_itemData.m_customData[CustomDataKey] = name + "|" + prefab + "|" + day + "|" + killer + "|" + slayer;
                    ItemDrop.SaveToZDO(d.m_itemData, d.GetComponent<ZNetView>().GetZDO());
                }
            }

            int tier = EliteCreature.BiomeTier(Heightmap.FindBiome(pos));
            int coins = Mathf.RoundToInt(Random.Range(Plugin.ChampCoinsMin.Value, Plugin.ChampCoinsMax.Value + 1) * (1f + tier * 0.5f));
            if (coins > 0) Spawn(ZNetScene.instance.GetPrefab("Coins"), pos, coins);
            GameObject mat = ZNetScene.instance.GetPrefab(BiomeMaterial[Mathf.Clamp(tier, 0, BiomeMaterial.Length - 1)]);
            if (mat != null) Spawn(mat, pos, Random.Range(1, 4));

            Broadcast(MsgDeath, pos, name, prefab, killer, nv.GetZDO().GetString(KeyId), slayer);
        }

        private static ItemDrop Spawn(GameObject prefab, Vector3 pos, int stack)
        {
            if (prefab == null) return null;
            Vector2 o = Random.insideUnitCircle * 0.8f;
            GameObject go = UnityEngine.Object.Instantiate(prefab, pos + new Vector3(o.x, 1.2f, o.y), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            ItemDrop d = go.GetComponent<ItemDrop>();
            if (d == null) return null;
            d.m_itemData.m_stack = Mathf.Clamp(stack, 1, Mathf.Max(1, d.m_itemData.m_shared.m_maxStackSize));
            ZNetView zn = d.GetComponent<ZNetView>();
            if (zn != null && zn.GetZDO() != null) ItemDrop.SaveToZDO(d.m_itemData, zn.GetZDO());
            return d;
        }

        // ---- Nachrichten an alle Spieler in der Naehe ------------------------------------------------
        internal const int MsgSpawn = 0, MsgDeath = 1, MsgVanish = 2, MsgRevenge = 3, MsgGuardsDown = 4;
        private const string RpcMsg = "VSL_ChampionMsg";

        [HarmonyPatch(typeof(Game), "Start")]
        private static class RegisterRpc
        {
            private static void Postfix()
            {
                ZRoutedRpc.instance?.Register<int, Vector3, string>(RpcMsg, OnMsg);
                HuntedAreas.Reset();
                Revenge.Reset();
            }
        }

        /// <summary>killer: Sieger (MsgDeath) oder Opfer (MsgRevenge). extra: frueheres Opfer (MsgDeath) oder Spieler-ID des Opfers (MsgRevenge).</summary>
        internal static void Broadcast(int type, Vector3 pos, string name, string prefab, string killer, string id, string extra)
        {
            string data = name + "\n" + prefab + "\n" + killer + "\n" + id + "\n" + extra;
            if (ZRoutedRpc.instance != null) ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, RpcMsg, type, pos, data);
            else OnMsg(0, type, pos, data);
        }

        private static void OnMsg(long sender, int type, Vector3 pos, string data)
        {
            string[] p = data.Split('\n');
            if (p.Length < 5) return;
            Revenge.OnMessage(type, pos, p[0], p[1], p[3], p[4]);   // gilt auch fuer weit entfernte Opfer
            Player me = Player.m_localPlayer;
            if (me == null || MessageHud.instance == null) return;
            if (Vector3.Distance(me.transform.position, pos) > Plugin.ChampAnnounceRadius.Value) return;
            if (type == MsgDeath) HallOfFame.Add(me, p[0], p[1], p[2], p[4]);
            if (type == MsgRevenge && p[4] == me.GetPlayerID().ToString(System.Globalization.CultureInfo.InvariantCulture)) return;   // Opfer: Meldung nach dem Wiederbeleben
            string name = "<color=#FFCC40>" + DisplayName(p[0]) + "</color>";
            string creature = CreatureName(p[1]);
            string killer = p[2];
            bool de = Affixes.German;
            string text;
            switch (type)
            {
                case MsgSpawn: text = de ? "Ein Champion ist erwacht: " + name + " (" + creature + ")!" : "A champion has awoken: " + name + " (" + creature + ")!"; break;
                case MsgDeath:
                    text = string.IsNullOrEmpty(killer)
                        ? (de ? name + " wurde besiegt!" : name + " has been defeated!")
                        : (de ? name + " wurde von " + killer + " besiegt!" : name + " has been defeated by " + killer + "!");
                    break;
                case MsgRevenge:
                    text = de ? name + " (" + creature + ") hat " + killer + " bezwungen und ist nun ein Champion!" : name + " (" + creature + ") has slain " + killer + " and is now a champion!"; break;
                case MsgGuardsDown:
                    text = de ? "Das Gefolge von " + name + " ist gefallen – jetzt ist der Champion verwundbar!" : "The guards of " + name + " have fallen – the champion is vulnerable now!"; break;
                default: text = de ? name + " ist in den Nebel zurückgekehrt …" : name + " has vanished into the mist …"; break;
            }
            MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, text);
        }

        internal static string CreatureName(string prefab)
        {
            GameObject go = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
            Character ch = go != null ? go.GetComponent<Character>() : null;
            return ch != null ? Jotunn.Managers.LocalizationManager.Instance.TryTranslate(ch.m_name) : prefab;
        }

        // ---- Kartenpin (jeder Client, solange der Champion geladen ist) --------------------------------
        private static MethodInfo _addPin;
        internal static object AddPin(Vector3 pos, string label)
        {
            if (!Plugin.ChampMapPin.Value || Minimap.instance == null) return null;
            try
            {
                if (_addPin == null) _addPin = AccessTools.Method(typeof(Minimap), "AddPin");
                ParameterInfo[] ps = _addPin.GetParameters();
                var args = new object[ps.Length];
                for (int i = 0; i < ps.Length; i++)
                    args[i] = i == 0 ? pos : i == 1 ? (object)Minimap.PinType.Boss : i == 2 ? label : i == 3 ? (object)false : i == 4 ? (object)false
                        : ps[i].HasDefaultValue && ps[i].DefaultValue != null ? ps[i].DefaultValue
                        : ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null;
                return _addPin.Invoke(Minimap.instance, args);
            }
            catch (Exception ex) { Plugin.Log.LogDebug("Champion pin: " + ex.Message); return null; }
        }

        internal static void MovePin(object pin, Vector3 pos)
        {
            if (pin is Minimap.PinData pd) pd.m_pos = pos;
        }

        internal static void RemovePin(object pin)
        {
            if (pin is Minimap.PinData pd && Minimap.instance != null) Minimap.instance.RemovePin(pd);
        }

        // ---- Tooltip der Trophaee ---------------------------------------------------------------------
        [HarmonyPatch]
        private static class TrophyTooltip
        {
            private static MethodBase TargetMethod() => AccessTools.GetDeclaredMethods(typeof(ItemDrop.ItemData))
                .Find(m => m.Name == "GetTooltip" && m.IsStatic);

            private static void Postfix(ItemDrop.ItemData item, ref string __result)
            {
                if (item?.m_customData == null || !item.m_customData.TryGetValue(CustomDataKey, out string v)) return;
                string[] p = v.Split('|');
                if (p.Length < 4) return;
                bool de = Affixes.German;
                string line = "\n\n<color=#FFCC40>" + DisplayName(p[0] + "|" + p[1]) + "</color> (" + CreatureName(p[2]) + ")" + SlayerTitle(p.Length > 5 ? p[5] : "") + "\n"
                    + (de ? "Besiegt an Tag " : "Defeated on day ") + p[3]
                    + (p.Length > 4 && p[4].Length > 0 ? (de ? " von " : " by ") + p[4] : "");
                __result += line;
            }
        }
    }
}
