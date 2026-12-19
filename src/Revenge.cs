using System.Globalization;
using HarmonyLib;
using UnityEngine;

namespace VikingsStarlevel
{
    /// <summary>
    /// Rachechampion: Toetet ein Gegner mit Sternen einen Spieler, kann er zum Champion "Bezwinger von ..." werden.
    /// Der Spieler meldet es per RPC an den Besitzer des Gegners (EliteCreature.Awake), der ihn umwandelt. Beim Opfer bleibt ein
    /// Kartenpin, auch wenn der Gegner nicht geladen ist. Gemerkt im Charakter (m_customData), gueltig nur in dieser Welt.
    /// </summary>
    internal static class Revenge
    {
        internal const string Rpc = "VSL_Revenge";
        private const string DataKey = "vsl_revenge", DayKey = "vsl_revengeday";
        private static readonly AccessTools.FieldRef<Character, HitData> LastHit = AccessTools.FieldRefAccess<Character, HitData>("m_lastHit");

        private static string id, name, prefab;
        private static Vector3 pos;
        private static object pin;
        private static bool loaded, announce;
        private static float absentSince = -1f, aliveSince = -1f;

        private static string World => ZNet.instance != null ? ZNet.instance.GetWorldUID().ToString(CultureInfo.InvariantCulture) : "";

        internal static void Reset()
        {
            id = null; pin = null; loaded = false; announce = false; absentSince = -1f; aliveSince = -1f;
        }

        // ---- Tod des eigenen Spielers ------------------------------------------------------------
        [HarmonyPatch(typeof(Player), "OnDeath")]
        private static class PlayerDeath
        {
            private static void Prefix(Player __instance)
            {
                if (__instance != Player.m_localPlayer) return;
                try { OnPlayerDeath(__instance); } catch (System.Exception ex) { Plugin.Log.LogWarning("Revenge: " + ex); }
            }
        }

        private static void OnPlayerDeath(Player me)
        {
            if (!Plugin.Enabled.Value || !Plugin.ChampEnabled.Value || !Plugin.RevengeEnabled.Value) { No("disabled in the config"); return; }
            HitData hit = LastHit(me);
            Character attacker = hit?.GetAttacker();
            if (attacker == null) { No("no attacker known (last hit: " + (hit != null ? hit.m_hitType.ToString() : "none") + ")"); return; }
            string what = global::Utils.GetPrefabName(attacker.gameObject);
            if (attacker.IsPlayer() || attacker.IsDead()) { No(what + " is a player or already dead"); return; }
            EliteCreature e = EliteCreature.Of(attacker);
            if (e == null) { No(what + " is no AI creature"); return; }
            if (!string.IsNullOrEmpty(e.EscortOf)) e = Escort.FindChampion(e.EscortOf);   // Leibwaechter: der Ruhm geht an den Champion
            if (e == null) { No(what + " is a guard and its champion is not loaded"); return; }

            if (!e.IsChampion)
            {
                if (!CanRise(e)) { No(what + " cannot become a champion (not in AllowedCreatures, tamed, boss or helper)"); return; }
                if (e.Stars < Plugin.RevengeMinStars.Value) { No(what + " has " + e.Stars + " stars, RevengeMinStars is " + Plugin.RevengeMinStars.Value); return; }
                int bosses = EliteCreature.DefeatedBosses();
                if (bosses < Plugin.ChampMinBosses.Value) { No(bosses + " bosses defeated, MinBosses is " + Plugin.ChampMinBosses.Value); return; }
                int day = EnvMan.instance != null ? EnvMan.instance.GetDay() : 0;
                if (me.m_customData.TryGetValue(DayKey, out string v))
                {
                    string[] p = v.Split('|');
                    if (p.Length == 2 && p[0] == World && int.TryParse(p[1], out int last) && day >= last
                        && day - last < Plugin.RevengeCooldownDays.Value) { No("last revenge champion on day " + last + ", RevengeCooldownDays is " + Plugin.RevengeCooldownDays.Value); return; }
                }
                if (Random.value >= Plugin.RevengeChance.Value) { No("chance not met (" + Mathf.RoundToInt(Plugin.RevengeChance.Value * 100f) + " %)"); return; }
                me.m_customData[DayKey] = World + "|" + day;
            }
            Plugin.Log.LogInfo("Revenge: " + what + " (" + e.Stars + " stars) killed " + me.GetPlayerName() + " and rises");
            Request(e, me);
        }

        private static void No(string why) => Plugin.Log.LogDebug("Revenge: no revenge champion – " + why);

        internal static bool CanRise(EliteCreature e) =>
            !e.IsMinion && string.IsNullOrEmpty(e.EscortOf) && !e.Character.IsBoss() && !e.Character.IsTamed()
            && Champions.Allowed(global::Utils.GetPrefabName(e.gameObject));

        internal static void Request(EliteCreature e, Player me) =>
            EliteCreature.NView(e.Character).InvokeRPC(Rpc, me.GetPlayerName(), me.GetPlayerID());

        // ---- Opferseite: merken, Pin, Meldung ------------------------------------------------------
        internal static void OnMessage(int type, Vector3 at, string champName, string champPrefab, string champId, string victimId)
        {
            if (string.IsNullOrEmpty(champId)) return;
            if (type == Champions.MsgRevenge)
            {
                PlayerProfile prof = Game.instance != null ? Game.instance.GetPlayerProfile() : null;
                if (prof == null || victimId != prof.GetPlayerID().ToString(CultureInfo.InvariantCulture)) return;
                HidePin();
                id = champId; name = champName; prefab = champPrefab; pos = at;
                loaded = true; announce = true; absentSince = -1f; aliveSince = -1f;
            }
            else if ((type == Champions.MsgDeath || type == Champions.MsgVanish) && champId == id) Forget();
        }

        private static void HidePin()
        {
            if (pin != null) Champions.RemovePin(pin);
            pin = null;
        }

        private static void Forget()
        {
            HidePin();
            id = null;
            Player.m_localPlayer?.m_customData.Remove(DataKey);
        }

        private static string Data => string.Join("|", World, id, name, prefab,
            pos.x.ToString("F0", CultureInfo.InvariantCulture), pos.y.ToString("F0", CultureInfo.InvariantCulture), pos.z.ToString("F0", CultureInfo.InvariantCulture));

        private static void Load(Player me)
        {
            loaded = true;
            if (!me.m_customData.TryGetValue(DataKey, out string v)) return;
            string[] p = v.Split('|');   // Welt|Kennung|Vorname|Eigenschaft|Gegner|x|y|z
            if (p.Length != 8 || p[0] != World) return;
            id = p[1]; name = p[2] + "|" + p[3]; prefab = p[4];
            float.TryParse(p[5], NumberStyles.Float, CultureInfo.InvariantCulture, out pos.x);
            float.TryParse(p[6], NumberStyles.Float, CultureInfo.InvariantCulture, out pos.y);
            float.TryParse(p[7], NumberStyles.Float, CultureInfo.InvariantCulture, out pos.z);
        }

        internal static void Tick(Player me)
        {
            if (me.IsDead()) { aliveSince = -1f; return; }
            if (aliveSince < 0f) aliveSince = Time.time;
            if (!loaded) Load(me);
            if (string.IsNullOrEmpty(id)) return;

            if (announce && Time.time - aliveSince > 4f && MessageHud.instance != null)
            {
                announce = false;   // erst nach dem Wiederbeleben, sonst ueberdeckt sie "Du bist gestorben"
                string who = "<color=#FFCC40>" + Champions.DisplayName(name) + "</color> (" + Champions.CreatureName(prefab) + ")";
                MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, Affixes.German
                    ? who + " hat dich bezwungen.\nNimm Rache – die Karte zeigt dir den Weg." : who + " has slain you.\nTake revenge – your map shows the way.");
            }

            EliteCreature champ = Escort.FindChampion(id);
            if (champ != null)
            {
                pos = champ.transform.position;
                HidePin();   // der normale Champion-Pin uebernimmt
                absentSince = -1f;
            }
            else
            {
                if (pin == null) pin = Champions.AddPin(pos, (Affixes.German ? "Rache: " : "Revenge: ") + Champions.DisplayName(name));
                if (global::Utils.DistanceXZ(me.transform.position, pos) < 40f)
                {
                    if (absentSince < 0f) absentSince = Time.time;
                    else if (Time.time - absentSince > 20f)
                    {
                        MessageHud.instance?.ShowMessage(MessageHud.MessageType.Center, Affixes.German
                            ? "Die Spur von " + Champions.DisplayName(name) + " verliert sich hier …" : "The trail of " + Champions.DisplayName(name) + " ends here …");
                        Forget();
                        return;
                    }
                }
                else absentSince = -1f;
            }
            me.m_customData[DataKey] = Data;
        }
    }
}
