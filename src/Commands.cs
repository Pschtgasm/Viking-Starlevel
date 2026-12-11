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
            Commands.Print(global::Utils.GetPrefabName(target.gameObject) + ": " + (target.GetLevel() - 1) + " stars, affixes: " + affix
                + ", health " + Mathf.RoundToInt(target.GetHealth()) + "/" + Mathf.RoundToInt(target.GetMaxHealth())
                + " (base " + Mathf.RoundToInt(target.GetMaxHealthBase()) + ")" + extra);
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
