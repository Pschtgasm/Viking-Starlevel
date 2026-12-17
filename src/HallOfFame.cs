using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace VikingsStarlevel
{
    /// <summary>
    /// Ruhmeshalle im Kompendium: besiegte Champions (Tag, Sieger) und gesammelte Champion-Trophaeen. Gespeichert im Charakter
    /// (m_customData), eingetragen wird, wer beim Sieg im Meldungs-Umkreis war.
    /// </summary>
    internal static class HallOfFame
    {
        private const string DataKey = "vsl_hall";
        private const int MaxEntries = 200, MaxShown = 40;

        private static string Clean(string s) => (s ?? "").Replace('|', '/').Replace('\n', ' ');

        internal static void Add(Player me, string name, string prefab, string killer, string slayer)
        {
            int day = EnvMan.instance != null ? EnvMan.instance.GetDay() : 0;
            string world = ZNet.instance != null ? ZNet.instance.GetWorldName() : "";
            // name = "Vorname|Eigenschaft"
            string line = name + "|" + prefab + "|" + day + "|" + Clean(killer) + "|" + Clean(slayer) + "|" + Clean(world);
            List<string> all = Entries(me);
            all.Add(line);
            if (all.Count > MaxEntries) all.RemoveRange(0, all.Count - MaxEntries);
            me.m_customData[DataKey] = string.Join("\n", all);
        }

        private static List<string> Entries(Player me)
        {
            var l = new List<string>();
            if (me.m_customData.TryGetValue(DataKey, out string v))
                foreach (string s in v.Split('\n')) if (s.Split('|').Length >= 7) l.Add(s);
            return l;
        }

        internal static string Topic => Affixes.German ? "Viking's Starlevel – Ruhmeshalle" : "Viking's Starlevel – Hall of Fame";

        internal static string Text(Player me)
        {
            bool de = Affixes.German;
            const string gold = "<color=#FFCC40>", grey = "<color=#8C8C8C>", end = "</color>";
            List<string> all = Entries(me);
            var known = new HashSet<string>(me.GetTrophies());
            var kills = new Dictionary<string, int>();
            foreach (string s in all) { string p = s.Split('|')[2]; kills.TryGetValue(p, out int n); kills[p] = n + 1; }

            var kinds = new List<string>();
            foreach (string k in Champions.AllowedList()) if (!kinds.Contains(k)) kinds.Add(k);
            int got = 0;
            foreach (string k in kinds) if (known.Contains(TrophyItems.Prefix + k)) got++;

            var sb = new StringBuilder();
            sb.Append("<b>").Append(de ? "Champion-Trophäen: " : "Champion's trophies: ").Append(gold).Append(got).Append(end)
              .Append(de ? " von " : " of ").Append(kinds.Count).Append("</b>\n");
            for (int i = 0; i < kinds.Count; i++)
            {
                string k = kinds[i];
                kills.TryGetValue(k, out int n);
                bool trophy = known.Contains(TrophyItems.Prefix + k);
                string vanilla = TrophyItems.VanillaTrophy(k);
                // Gegner, denen der Spieler noch nie eine Trophaee abgenommen hat, nicht verraten
                bool met = trophy || n > 0 || (vanilla != null && known.Contains(vanilla));
                if (i > 0) sb.Append(", ");
                sb.Append(trophy ? gold : grey).Append(met ? Champions.CreatureName(k) : "???");
                if (n > 1) sb.Append(" x").Append(n);
                sb.Append(end);
            }

            sb.Append("\n\n<b>").Append(de ? "Besiegte Champions: " : "Defeated champions: ").Append(gold).Append(all.Count).Append(end).Append("</b>\n");
            if (all.Count == 0) sb.Append(de ? "Noch keine. Halte auf der Karte Ausschau nach ihrem Zeichen." : "None yet. Watch your map for their mark.");
            string here = ZNet.instance != null ? Clean(ZNet.instance.GetWorldName()) : "";
            for (int i = all.Count - 1; i >= 0 && i >= all.Count - MaxShown; i--)
            {
                string[] p = all[i].Split('|');   // Vorname|Eigenschaft|Gegner|Tag|Sieger|Opfer|Welt
                sb.Append(de ? "Tag " : "Day ").Append(p[3]).Append("  ").Append(gold).Append(Champions.DisplayName(p[0] + "|" + p[1])).Append(end)
                  .Append(" (").Append(Champions.CreatureName(p[2])).Append(")");
                if (p[5].Length > 0) sb.Append(Champions.SlayerTitle(p[5]));
                if (p[4].Length > 0) sb.Append(de ? " – besiegt von " : " – defeated by ").Append(p[4]);
                if (p[6] != here) sb.Append(grey).Append(" [").Append(p[6]).Append("]").Append(end);
                sb.Append('\n');
            }
            if (all.Count > MaxShown) sb.Append(grey).Append(de ? "… und " : "… and ").Append(all.Count - MaxShown).Append(de ? " ältere" : " older").Append(end);
            return sb.ToString();
        }

        [HarmonyPatch(typeof(TextsDialog), "AddLog")]
        private static class AddHall
        {
            private static readonly AccessTools.FieldRef<TextsDialog, List<TextsDialog.TextInfo>> Texts =
                AccessTools.FieldRefAccess<TextsDialog, List<TextsDialog.TextInfo>>("m_texts");

            [HarmonyPriority(Priority.Low)]   // nach der Legende, steht dadurch darueber
            private static void Postfix(TextsDialog __instance)
            {
                if (!Plugin.ShowHall.Value || Player.m_localPlayer == null) return;
                try
                {
                    List<TextsDialog.TextInfo> list = Texts(__instance);
                    list.Insert(Mathf.Min(1, list.Count), new TextsDialog.TextInfo(Topic, Text(Player.m_localPlayer)));
                }
                catch (System.Exception ex) { Plugin.Log.LogWarning("Hall of Fame: " + ex.Message); }
            }
        }
    }
}
