using System.Collections.Generic;
using System.Linq;
using Jotunn.Entities;
using UnityEngine;

namespace VikingsStarlevel
{
    /// <summary>
    /// Testbefehle fuer die Konsole (F5). Alle sind Cheats: erst "devcommands" eingeben
    /// (im Mehrspieler nur als Admin moeglich).
    /// </summary>
    internal static class Commands
    {
        internal static void Register()
        {
            Jotunn.Managers.CommandManager.Instance.AddConsoleCommand(new SpawnCommand());
            Jotunn.Managers.CommandManager.Instance.AddConsoleCommand(new InfoCommand());
            Jotunn.Managers.CommandManager.Instance.AddConsoleCommand(new AffixListCommand());
            Jotunn.Managers.CommandManager.Instance.AddConsoleCommand(new ChampionCommand());
            Jotunn.Managers.CommandManager.Instance.AddConsoleCommand(new VanishCommand());
            Jotunn.Managers.CommandManager.Instance.AddConsoleCommand(new RevengeCommand());
            Jotunn.Managers.CommandManager.Instance.AddConsoleCommand(new HuntCommand());
        }

        internal static void Print(string text)
        {
            global::Console.instance?.Print(text);
            Player.m_localPlayer?.Message(MessageHud.MessageType.TopLeft, text);
        }

        internal static GameObject FindCreaturePrefab(string name)
        {
            if (ZNetScene.instance == null) return null;
            GameObject exact = ZNetScene.instance.GetPrefab(name);
            if (exact != null && exact.GetComponent<Character>() != null) return exact;
            foreach (GameObject p in ZNetScene.instance.m_prefabs)
                if (p != null && string.Equals(p.name, name, System.StringComparison.OrdinalIgnoreCase) && p.GetComponent<Character>() != null)
                    return p;
            return null;
        }

        internal static List<string> CreatureNames()
        {
            if (ZNetScene.instance == null) return new List<string>();
            return ZNetScene.instance.m_prefabs
                .Where(p => p != null && p.GetComponent<Character>() != null && p.GetComponent<Player>() == null)
                .Select(p => p.name).OrderBy(n => n).ToList();
        }
    }

    /// <summary>vsl_spawn [Gegner] [Sterne] [Eigenschaften|random|none] [Anzahl]</summary>
    internal class SpawnCommand : ConsoleCommand
    {
        public override string Name => "vsl_spawn";
        public override string Help => "[creature] [stars 0-10] [affixes: Fiery,Swift | random | none] [count] - spawn an enemy with exact stars and affixes";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            Player player = Player.m_localPlayer;
            if (player == null) { Commands.Print("vsl_spawn: no local player"); return; }
            if (args.Length < 1) { Commands.Print("Usage: vsl_spawn Troll 5 Explosive,Swift 1   (affixes: vsl_affixes)"); return; }

            GameObject prefab = Commands.FindCreaturePrefab(args[0]);
            if (prefab == null) { Commands.Print("vsl_spawn: creature '" + args[0] + "' not found (TAB shows names)"); return; }

            int stars = 3;
            if (args.Length >= 2 && !int.TryParse(args[1], out stars)) { Commands.Print("vsl_spawn: stars must be a number 0-10"); return; }
            stars = Mathf.Clamp(stars, 0, 10);

            Affix affixes = Affix.None;
            bool random = false;
            if (args.Length >= 3)
            {
                string a = args[2].Trim();
                if (a.Equals("random", System.StringComparison.OrdinalIgnoreCase) || a.Equals("zufall", System.StringComparison.OrdinalIgnoreCase)) random = true;
                else if (!a.Equals("none", System.StringComparison.OrdinalIgnoreCase) && !a.Equals("keine", System.StringComparison.OrdinalIgnoreCase))
                {
                    foreach (string part in a.Split(new[] { ',', ';', '+' }, System.StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (!Affixes.TryParse(part, out Affix one)) { Commands.Print("vsl_spawn: unknown affix '" + part + "' (list: vsl_affixes)"); return; }
                        affixes |= one;
                    }
                }
            }

            int count = 1;
            if (args.Length >= 4 && !int.TryParse(args[3], out count)) count = 1;
            count = Mathf.Clamp(count, 1, 20);

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = player.transform.position + player.transform.forward * 4f + player.transform.right * (i - (count - 1) * 0.5f) * 2f + Vector3.up * 0.5f;
                GameObject go = Object.Instantiate(prefab, pos, Quaternion.LookRotation(-player.transform.forward));
                Character ch = go.GetComponent<Character>();
                ZNetView nv = go.GetComponent<ZNetView>();
                if (ch == null || nv == null || nv.GetZDO() == null) continue;

                Affix these = affixes;
                if (random)
                {
                    int n = stars >= Difficulty.ThirdAffixStars ? 3 : stars >= Difficulty.SecondAffixStars ? 2 : 1;
                    these = Affixes.Roll(n, new System.Random(Random.Range(int.MinValue, int.MaxValue)));
                }
                ch.SetLevel(stars + 1);
                // vorab festlegen, damit EliteCreature nicht selbst wuerfelt
                nv.GetZDO().Set(EliteCreature.KeyAffix, (int)these);
                nv.GetZDO().Set(EliteCreature.KeyInit, true);
            }
            string what = random ? "random affixes" : affixes == Affix.None ? "no affixes" : Affixes.Tags(affixes);
            Commands.Print("Spawned " + count + "x " + prefab.name + " with " + stars + " stars, " + what);
        }

        public override List<string> CommandOptionList() => Commands.CreatureNames();
    }

    /// <summary>vsl_champion [Gegner]: Champion vor dem Spieler erzeugen (ohne Chance und Abklingzeit).</summary>
    internal class ChampionCommand : ConsoleCommand
    {
        public override string Name => "vsl_champion";
        public override string Help => "[creature] - spawn a champion in front of you (ignores chance and cooldown), e.g. vsl_champion Troll";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            Player player = Player.m_localPlayer;
            if (player == null) return;
            string name = args.Length > 0 ? args[0] : "Troll";
            GameObject prefab = Commands.FindCreaturePrefab(name);
            if (prefab == null) { Commands.Print("vsl_champion: creature '" + name + "' not found (TAB shows names)"); return; }
            Vector3 pos = player.transform.position + player.transform.forward * 6f + Vector3.up * 0.5f;
            GameObject go = Object.Instantiate(prefab, pos, Quaternion.LookRotation(-player.transform.forward));
            Character ch = go.GetComponent<Character>();
            ZNetView nv = go.GetComponent<ZNetView>();
            if (ch == null || nv == null || nv.GetZDO() == null) return;
            Champions.Make(ch, nv.GetZDO());
            if (!Champions.Allowed(prefab.name)) Commands.Print("Note: " + prefab.name + " is not in AllowedCreatures (no champion's trophy).");
        }

        public override List<string> CommandOptionList() => Champions.AllowedList();
    }

    /// <summary>vsl_revenge: naechster erlaubter Gegner wird zum Rachechampion, als haette er den Spieler getoetet.</summary>
    internal class RevengeCommand : ConsoleCommand
    {
        public override string Name => "vsl_revenge";
        public override string Help => "the nearest allowed enemy within 40 m becomes your revenge champion, as if it had killed you";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            Player player = Player.m_localPlayer;
            if (player == null) return;
            if (!Plugin.ChampEnabled.Value || !Plugin.RevengeEnabled.Value) { Commands.Print("vsl_revenge: champions or RevengeChampions are disabled"); return; }
            EliteCreature target = null;
            float best = 40f;
            foreach (Character c in Character.GetAllCharacters())
            {
                EliteCreature e = EliteCreature.Of(c);
                if (e == null || c.IsDead() || !(e.IsChampion || Revenge.CanRise(e))) continue;
                float d = Vector3.Distance(c.transform.position, player.transform.position);
                if (d < best) { best = d; target = e; }
            }
            if (target == null) { Commands.Print("vsl_revenge: no allowed enemy within 40 m (try vsl_spawn Troll 3)"); return; }
            Revenge.Request(target, player);
        }
    }

    /// <summary>vsl_hunt [Toetungen|clear]: Jagddruck des Gebiets anzeigen oder aendern.</summary>
    internal class HuntCommand : ConsoleCommand
    {
        public override string Name => "vsl_hunt";
        public override string Help => "[kills | clear] - show the hunting pressure of this area, add kills or reset it, e.g. vsl_hunt 20";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            Player player = Player.m_localPlayer;
            if (player == null) return;
            Vector3 pos = player.transform.position;
            if (args.Length > 0 && args[0].ToLowerInvariant() == "clear") HuntedAreas.Clear(pos);
            else if (args.Length > 0)
            {
                if (!int.TryParse(args[0], out int n) || n <= 0) { Commands.Print("vsl_hunt: number of kills or 'clear' expected"); return; }
                HuntedAreas.AddKills(pos, n);
            }
            Commands.Print("vsl_hunt: " + HuntedAreas.AreaHeat(pos).ToString("0.#") + " kills in this area, level " + HuntedAreas.Level(pos) + " of " + Plugin.HuntMaxLevel.Value
                + " (" + Plugin.HuntKillsPerLevel.Value + " kills per level)");
        }

        public override List<string> CommandOptionList() => new List<string> { "clear", "20", "60" };
    }

    /// <summary>vsl_vanish: Wartezeit aller geladenen Champions ablaufen lassen und anzeigen, worauf sie noch warten.</summary>
    internal class VanishCommand : ConsoleCommand
    {
        public override string Name => "vsl_vanish";
        public override string Help => "let the vanish timer of all loaded champions run out; they vanish once no player is within 30 m";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            Player player = Player.m_localPlayer;
            if (player == null || ZNet.instance == null) return;
            int n = 0;
            foreach (Character c in Character.GetAllCharacters())
            {
                EliteCreature e = EliteCreature.Of(c);
                ZNetView nv = e != null && e.IsChampion ? EliteCreature.NView(c) : null;
                if (nv == null || !nv.IsValid()) continue;
                float minutes = Champions.VanishMinutes(nv.GetZDO());
                if (minutes <= 0f) { Commands.Print("vsl_vanish: vanish minutes are 0, this champion never vanishes"); n++; continue; }
                nv.ClaimOwnership();
                nv.GetZDO().Set(Champions.KeyHit, (long)ZNet.instance.GetTimeSeconds() - (long)(minutes * 60f) - 1L);
                string info = Champions.DisplayName(nv.GetZDO().GetString(Champions.KeyName)) + ": " + Mathf.RoundToInt(Vector3.Distance(c.transform.position, player.transform.position))
                    + " m away, vanishes within 10 s once every player is more than " + Champions.VanishDistance + " m away";
                Commands.Print(info);
                Plugin.Log.LogInfo("vsl_vanish: " + info);
                n++;
            }
            if (n == 0) Commands.Print("vsl_vanish: no champion loaded nearby");
        }
    }

    /// <summary>vsl_info: Werte des Gegners unter dem Fadenkreuz (sonst des naechsten im Umkreis von 15 m).</summary>
    internal class InfoCommand : ConsoleCommand
    {
        public override string Name => "vsl_info";
        public override string Help => "show stars, affixes and health of the enemy you look at (or the nearest within 15 m)";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            Player player = Player.m_localPlayer;
            if (player == null) return;
            Character target = player.GetHoverCreature();
            if (target == null)
            {
                float best = 15f;
                foreach (Character c in Character.GetAllCharacters())
                {
                    if (c == null || c == player || c.IsPlayer() || c.IsDead()) continue;
                    float d = Vector3.Distance(c.transform.position, player.transform.position);
                    if (d < best) { best = d; target = c; }
                }
            }
            if (target == null) { Commands.Print("vsl_info: no creature in sight or within 15 m"); return; }

            EliteCreature e = EliteCreature.Of(target);
            string affix = e == null ? "-" : e.Affixes == Affix.None ? "none" : Affixes.Tags(e.Affixes);
            string extra = e != null && e.IsMinion ? ", summoned helper (no loot)" : "";
            if (e != null && e.EscortOf.Length > 0) extra += ", guard of a champion";
            if (e != null && e.IsChampion) extra += ", CHAMPION " + Champions.DisplayName(EliteCreature.NView(target).GetZDO().GetString(Champions.KeyName));
            Commands.Print(global::Utils.GetPrefabName(target.gameObject) + ": " + (target.GetLevel() - 1) + " stars, affixes: " + affix
                + ", health " + Mathf.RoundToInt(target.GetHealth()) + "/" + Mathf.RoundToInt(target.GetMaxHealth())
                + " (base " + Mathf.RoundToInt(target.GetMaxHealthBase()) + ")" + extra);
            if (EpicLootCompat.Active)
            {
                int above = target.GetLevel() - 6;
                Commands.Print(above > 0 && Plugin.EpicLootBonus.Value
                    ? "EpicLoot: table of 5 stars + " + (above * Plugin.EpicLootRollsPerStar.Value * Difficulty.LootFactor).ToString("0.##") + " extra roll(s) on average"
                    : "EpicLoot: normal table for " + Mathf.Min(5, target.GetLevel() - 1) + " stars");
            }
        }
    }

    /// <summary>vsl_affixes: alle Eigenschaften mit englischem und deutschem Namen.</summary>
    internal class AffixListCommand : ConsoleCommand
    {
        public override string Name => "vsl_affixes";
        public override string Help => "list all affix names for vsl_spawn";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            foreach (Affix a in Affixes.All)
                global::Console.instance?.Print(a + " (" + Affixes.Name(a, true) + "): " + Affixes.Description(a));
        }
    }
}
