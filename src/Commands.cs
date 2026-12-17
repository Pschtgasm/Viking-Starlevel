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
            Jotunn.Managers.CommandManager.Instance.AddConsoleCommand(new DumpTrophiesCommand());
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

    /// <summary>vsl_vanish: Wartezeit aller geladenen Champions ablaufen lassen (Test) und anzeigen, worauf sie noch warten.</summary>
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

    /// <summary>
    /// vsl_dumptrophies: schreibt die Vanilla-Trophaeen aller Champion-Gegner als OBJ + PNG nach BepInEx/VSL_TrophyDump
    /// (Vorlagen fuer neue Champion-Bilder, gerendert mit Blender). Koordinaten wie am Staender: Y oben, Vorderseite +Z.
    /// </summary>
    internal class DumpTrophiesCommand : ConsoleCommand
    {
        public override string Name => "vsl_dumptrophies";
        public override string Help => "Export vanilla trophies of all champion creatures as OBJ/PNG to BepInEx/VSL_TrophyDump";

        public override void Run(string[] args)
        {
            string dir = System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "VSL_TrophyDump");
            System.IO.Directory.CreateDirectory(dir);
            int ok = 0;
            foreach (string creature in Champions.AllowedList())
            {
                try
                {
                    string trophy = TrophyItems.VanillaTrophy(creature);
                    GameObject prefab = trophy != null ? ZNetScene.instance.GetPrefab(trophy) : null;
                    if (prefab == null) { Console.instance.Print(creature + ": no trophy"); continue; }
                    DumpIcon(prefab, creature, dir);
                    Dump(prefab, creature, dir);
                    ok++;
                }
                catch (System.Exception ex) { Console.instance.Print(creature + ": " + ex.Message); }
            }
            Console.instance.Print("Exported " + ok + " trophies to " + dir);
        }

        private static void Dump(GameObject prefab, string creature, string dir)
        {
            Transform attach = prefab.transform.Find("attach") ?? prefab.transform;
            attach = attach.Find("attachobj") ?? attach;
            var obj = new System.Text.StringBuilder(); var mtl = new System.Text.StringBuilder();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            int vBase = 1, part = 0;
            foreach (Renderer r in attach.GetComponentsInChildren<Renderer>(true))
            {
                Mesh mesh = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null) continue;
                if (!mesh.isReadable) { Console.instance.Print(creature + ": mesh " + mesh.name + " not readable"); continue; }
                Vector3[] v = mesh.vertices; Vector2[] uv = mesh.uv;
                foreach (Vector3 p in v)
                {
                    Vector3 w = attach.InverseTransformPoint(r.transform.TransformPoint(p));
                    obj.AppendLine(string.Format(inv, "v {0} {1} {2}", -w.x, w.y, w.z));   // Spiegeln: Unity links- -> OBJ rechtshaendig
                }
                for (int i = 0; i < v.Length; i++)
                {
                    Vector2 t = uv != null && i < uv.Length ? uv[i] : Vector2.zero;
                    obj.AppendLine(string.Format(inv, "vt {0} {1}", t.x, t.y));
                }
                Material[] mats = r.sharedMaterials;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    string mname = creature + "_" + part + "_" + sm;
                    Material m = sm < mats.Length ? mats[sm] : null;
                    mtl.AppendLine("newmtl " + mname);
                    Texture tex = m != null && m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
                    if (tex != null)
                    {
                        string file = mname + ".png";
                        System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, file), ReadTexture(tex, m.HasProperty("_Color") ? m.color : Color.white));
                        mtl.AppendLine("map_Kd " + file);
                    }
                    obj.AppendLine("usemtl " + mname);
                    int[] tri = mesh.GetTriangles(sm);
                    for (int i = 0; i < tri.Length; i += 3)   // Spiegelung: Reihenfolge umdrehen
                        obj.AppendLine(string.Format("f {0}/{0} {1}/{1} {2}/{2}", tri[i] + vBase, tri[i + 2] + vBase, tri[i + 1] + vBase));
                }
                vBase += v.Length; part++;
            }
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, creature + ".obj"), "mtllib " + creature + ".mtl\n" + obj);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, creature + ".mtl"), mtl.ToString());
        }

        /// <summary>Inventar-Symbol der Vanilla-Trophaee (vom Valheim-Team gerendert, richtiger Blickwinkel) als PNG.</summary>
        private static void DumpIcon(GameObject prefab, string creature, string dir)
        {
            ItemDrop id = prefab.GetComponent<ItemDrop>();
            Sprite sp = id != null && id.m_itemData.m_shared.m_icons.Length > 0 ? id.m_itemData.m_shared.m_icons[0] : null;
            if (sp == null) return;
            Texture2D full = ReadTexture2D(sp.texture, Color.white, true);
            Rect r = sp.textureRect;
            var icon = new Texture2D((int)r.width, (int)r.height, TextureFormat.RGBA32, false);
            icon.SetPixels(full.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height));
            icon.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, creature + "_icon.png"), icon.EncodeToPNG());
            Object.Destroy(icon); Object.Destroy(full);
        }

        /// <summary>Spieltexturen sind nicht lesbar: ueber eine RenderTexture kopieren, Materialfarbe einrechnen.</summary>
        private static byte[] ReadTexture(Texture tex, Color tint)
        {
            Texture2D copy = ReadTexture2D(tex, tint, false);
            byte[] png = copy.EncodeToPNG();
            Object.Destroy(copy);
            return png;
        }

        private static Texture2D ReadTexture2D(Texture tex, Color tint, bool keepAlpha)
        {
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            RenderTexture prev = RenderTexture.active; RenderTexture.active = rt;
            var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0);
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            Color[] px = copy.GetPixels();
            for (int i = 0; i < px.Length; i++) { Color c = px[i] * tint; c.a = keepAlpha ? px[i].a : 1f; px[i] = c; }
            copy.SetPixels(px); copy.Apply();
            return copy;
        }
    }
}
