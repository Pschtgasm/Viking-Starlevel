using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace VikingsStarlevel
{
    /// <summary>
    /// Champion-Trophaeen: ein Item pro erlaubtem Gegner ("VSL_ChampionTrophy_Troll"), geklont aus der Vanilla-Trophaee.
    /// Aussehen: eigenes Tripo-Modell (Models/Trophies/Gegner, tools/convert_trophies.py), sonst Champion-Plakette
    /// (tools/make_plaque.py) mit dem echten Kopf der Vanilla-Trophaee davor, sonst golden eingefaerbte Vanilla-Trophaee. Symbol aus Icons/Trophies.
    /// </summary>
    internal static class TrophyItems
    {
        internal const string Prefix = "VSL_ChampionTrophy_";
        private const float ModelHeight = 0.8f;    // Hoehe der Plakette im Spiel (m)
        internal const string TrophyRoot = "VSL_Trophy";
        private static readonly Dictionary<string, GameObject> Items = new Dictionary<string, GameObject>();

        internal static void Init()
        {
            // Uebersetzungen frueh anmelden: spaeter hinzugefuegte Texte uebernimmt Valheim erst nach Sprachwechsel
            var loc = LocalizationManager.Instance.GetLocalization();
            loc.AddTranslation("English", new Dictionary<string, string>
            {
                { "vsl_champtrophy", "Champion's Trophy:" },
                { "vsl_champtrophy_desc", "Trophy of a defeated champion. Hang it on an item stand to show it off." }
            });
            loc.AddTranslation("German", new Dictionary<string, string>
            {
                { "vsl_champtrophy", "Champion-Trophäe:" },
                { "vsl_champtrophy_desc", "Trophäe eines besiegten Champions. Am Gegenstandsständer aufhängen und bewundern lassen." }
            });
            PrefabManager.OnVanillaPrefabsAvailable += Create;
        }

        internal static GameObject Prefab(string creature)
        {
            if (Items.TryGetValue(creature, out GameObject go)) return go;
            return ObjectDB.instance != null ? ObjectDB.instance.GetItemPrefab(Prefix + creature) : null;
        }

        private static void Create()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            int models = 0, plaques = 0;
            foreach (string creature in Champions.AllowedList())
            {
                try
                {
                    string baseTrophy = VanillaTrophy(creature) ?? "TrophyDeer";
                    var item = new CustomItem(Prefix + creature, baseTrophy, new ItemConfig());
                    ItemDrop.ItemData.SharedData sh = item.ItemDrop.m_itemData.m_shared;
                    sh.m_name = "$vsl_champtrophy " + CreatureToken(creature);
                    sh.m_description = "$vsl_champtrophy_desc";
                    sh.m_maxStackSize = 1;
                    sh.m_weight = 2f;
                    sh.m_value = 0;
                    sh.m_teleportable = true;
                    // Vanilla-Versatz fuer Staender nicht erben (Troll: 0,8 m vor der Wand und gedreht), Lage kommt aus PlaceOnStand
                    sh.m_itemStandOffsets = new List<ItemStand.OrientationSettings>();
                    Sprite icon = HudMarks.LoadSprite(creature, "Trophies");
                    if (icon != null) sh.m_icons = new[] { icon };

                    if (ApplyModel(item.ItemPrefab, creature)) models++;
                    else if (ApplyPlaque(item.ItemPrefab, creature)) plaques++;
                    else TintGold(item.ItemPrefab);
                    FitCollider(item.ItemPrefab);

                    ItemManager.Instance.AddItem(item);
                    Items[creature] = item.ItemPrefab;
                }
                catch (System.Exception ex) { Plugin.Log.LogWarning("Champion trophy " + creature + ": " + ex.Message); }
            }
            Plugin.Log.LogDebug("Champion trophies: " + Items.Count + " items, " + models + " with own 3D model, " + plaques + " on champion plaque");
        }

        /// <summary>Lokalisierter Gegnername (Vanilla-Token wie "$enemy_troll"), damit er in jeder Sprache passt.</summary>
        private static string CreatureToken(string creature)
        {
            GameObject go = PrefabManager.Cache.GetPrefab<GameObject>(creature);
            Character ch = go != null ? go.GetComponent<Character>() : null;
            return ch != null ? ch.m_name : creature;
        }

        internal static string VanillaTrophy(string creature)
        {
            GameObject go = PrefabManager.Cache.GetPrefab<GameObject>(creature);
            CharacterDrop drop = go != null ? go.GetComponent<CharacterDrop>() : null;
            if (drop == null) return null;
            foreach (CharacterDrop.Drop d in drop.m_drops)
            {
                ItemDrop id = d.m_prefab != null ? d.m_prefab.GetComponent<ItemDrop>() : null;
                if (id != null && id.m_itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy) return d.m_prefab.name;
            }
            return null;
        }

        /// <summary>Meshes der Vanilla-Trophaee unter attach und ihre Grenzen in attach-Koordinaten (min.z = Wandseite).</summary>
        private static List<KeyValuePair<Renderer, Mesh>> VanillaParts(Transform attach, out Bounds b)
        {
            var parts = new List<KeyValuePair<Renderer, Mesh>>();
            foreach (Renderer r in attach.GetComponentsInChildren<Renderer>(true))
            {
                Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh;
                if (m != null) parts.Add(new KeyValuePair<Renderer, Mesh>(r, m));
            }
            bool any = false; b = new Bounds();
            foreach (var p in parts)
            {
                Bounds mb = p.Value.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 w = attach.InverseTransformPoint(p.Key.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                }
            }
            return parts;
        }

        /// <summary>Abstand Haltepunkt -> Vorderflaeche des Haltebretts am Wandstaender (im Spiel gemessen).</summary>
        internal const float StandDepth = 0.10f;

        /// <summary>
        /// Der Staender uebernimmt die lokale Lage von "attach". Manche Vanilla-Trophaeen (Troll) sitzen dort weit vor der
        /// Wand; unsere flache Plakette gehoert mittig auf den Haltepunkt mit der Rueckseite am Haltebrett.
        /// </summary>
        private static void PlaceOnStand(GameObject prefab)
        {
            Transform attach = prefab.transform.Find("attach");
            if (attach == null) return;
            attach.localRotation = Quaternion.Euler(270f, 180f, 0f);   // Vorderseite von der Wand weg, Oberkante oben
            attach.localPosition = attach.localRotation * Vector3.back * StandDepth;
            // "attachobj" bekommt am Staender die Lage von "attach": eigene Lage/Groesse neutral, sonst stimmt die Hoehe nicht
            Transform obj = attach.Find("attachobj");
            if (obj == null) return;
            obj.localPosition = Vector3.zero;
            obj.localRotation = Quaternion.identity;
            obj.localScale = Vector3.one;
        }

        /// <summary>
        /// Trefferflaechen der Vanilla-Trophaee entfernen: sie haengen unter "attach", kommen also mit an den Staender und
        /// verdecken dort Nachbarstaender (Seeschlange). Ersatz ist ein Kasten in Modellgroesse am Item selbst: nur fuer das
        /// am Boden liegende Item, am Staender zaehlt allein der Staender.
        /// </summary>
        private static void FitCollider(GameObject prefab)
        {
            Transform trophy = ItemStandFix.FindDeep(prefab.transform, TrophyRoot);
            if (trophy == null) return;
            PhysicsMaterial pm = null;
            foreach (Collider c in prefab.GetComponentsInChildren<Collider>(true))
            {
                if (pm == null) pm = c.sharedMaterial;
                Object.DestroyImmediate(c);
            }
            bool any = false; var b = new Bounds();
            foreach (MeshFilter mf in trophy.GetComponentsInChildren<MeshFilter>(true))
            {
                Bounds mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = prefab.transform.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            var box = prefab.AddComponent<BoxCollider>();
            box.center = b.center; box.size = b.size; box.sharedMaterial = pm;
        }

        // ---- Eigenes 3D-Modell (Tripo, tools/convert_trophies.py) -----------------------------------
        /// <summary>Eigenes Modell des Gegners (Kopf mit Krone auf Plakette) unter attach/attachobj, Hoehe ModelHeight.</summary>
        private static bool ApplyModel(GameObject prefab, string creature)
        {
            Mesh mesh = LoadMesh(creature);
            if (mesh == null) return false;
            Texture2D color = LoadTexture(creature + "_c", false), normal = LoadTexture(creature + "_n", true);
            PlaceOnStand(prefab);
            Transform attach = prefab.transform.Find("attach") ?? prefab.transform;
            attach = attach.Find("attachobj") ?? attach;

            Material baseMat = null;
            foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if (baseMat == null && r is MeshRenderer) baseMat = r.sharedMaterial;
                r.enabled = false;
            }
            var trophy = new GameObject(TrophyRoot).transform;
            trophy.SetParent(attach, false);
            float s = ModelHeight / Mathf.Max(0.01f, attach.lossyScale.y);
            var go = NewPart("VSL_Model", trophy, mesh, MakeMat(baseMat, "VSL_Trophy_" + creature, color, normal));
            go.transform.localScale = Vector3.one * s;
            go.transform.localPosition = new Vector3(0f, -0.5f * s, 0f);   // Mitte auf dem Haltepunkt, Rueckseite bei z=0
            return true;
        }

        // ---- Farbe der Plakette je Biom des Gegners ----------------------------------------------
        private static readonly Dictionary<string, Color> BiomeColor = new Dictionary<string, Color>
        {
            { "Meadows",     new Color(0.80f, 0.95f, 0.55f) },   // Wiesen: frisches Gruen
            { "BlackForest", new Color(0.45f, 0.75f, 0.60f) },   // Schwarzwald: Tannengruen
            { "Swamp",       new Color(0.70f, 0.72f, 0.40f) },   // Sumpf: Moorbraun-Oliv
            { "Mountain",    new Color(0.70f, 0.88f, 1.10f) },   // Berge: Eisblau
            { "Plains",      new Color(1.10f, 0.95f, 0.50f) },   // Ebenen: Korngold
            { "Mistlands",   new Color(0.80f, 0.60f, 1.05f) },   // Nebellande: Violett
            { "AshLands",    new Color(1.15f, 0.55f, 0.40f) },   // Aschelande: Glutrot
            { "Ocean",       new Color(0.50f, 0.75f, 1.10f) },   // Meer: Tiefblau
        };
        private static readonly Dictionary<string, string> CreatureBiome = new Dictionary<string, string>
        {
            { "Boar", "Meadows" }, { "Neck", "Meadows" },
            { "Greydwarf", "BlackForest" }, { "Greydwarf_Elite", "BlackForest" }, { "Greydwarf_Shaman", "BlackForest" },
            { "Troll", "BlackForest" }, { "Skeleton", "BlackForest" }, { "Bjorn", "BlackForest" },
            { "Draugr", "Swamp" }, { "Draugr_Elite", "Swamp" }, { "Abomination", "Swamp" }, { "Wraith", "Swamp" }, { "BlobElite", "Swamp" },
            { "Wolf", "Mountain" }, { "Fenring", "Mountain" }, { "Fenring_Cultist", "Mountain" }, { "StoneGolem", "Mountain" },
            { "Ulv", "Mountain" }, { "Hatchling", "Mountain" },
            { "Goblin", "Plains" }, { "GoblinBrute", "Plains" }, { "GoblinShaman", "Plains" }, { "Lox", "Plains" },
            { "BlobTar", "Plains" }, { "Unbjorn", "Plains" },
            { "Seeker", "Mistlands" }, { "SeekerBrute", "Mistlands" }, { "Gjall", "Mistlands" },
            { "Charred_Melee", "AshLands" }, { "Charred_Archer", "AshLands" }, { "Charred_Mage", "AshLands" },
            { "Morgen", "AshLands" }, { "FallenValkyrie", "AshLands" }, { "Asksvin", "AshLands" },
            { "Serpent", "Ocean" }, { "BonemawSerpent", "Ocean" },
        };
        private static readonly Color HeadGold = new Color(1.0f, 0.92f, 0.70f);   // leichter Goldschimmer auf dem Kopf

        private static Color PlateColor(string creature)
        {
            return CreatureBiome.TryGetValue(creature, out string b) && BiomeColor.TryGetValue(b, out Color c) ? c : Color.white;
        }

        // ---- Plakette mit echtem Vanilla-Kopf -------------------------------------------------------
        private static Mesh plaqueMesh, fillMesh;
        private static Texture2D plaqueColor, plaqueNormal, fillColor;
        private static bool plaqueLoaded;

        private static bool LoadPlaque()
        {
            if (plaqueLoaded) return plaqueMesh != null && fillMesh != null;
            plaqueLoaded = true;
            plaqueMesh = LoadMesh("Plaque");
            fillMesh = LoadMesh("PlaqueFill");
            plaqueColor = LoadTexture("Plaque_c", false);
            plaqueNormal = LoadTexture("Plaque_n", true);
            fillColor = LoadTexture("PlaqueFill_c", false);
            return plaqueMesh != null && fillMesh != null;
        }

        /// <summary>
        /// Setzt die Champion-Plakette (Rand, Krone, Rune, Holzscheibe) unter "attach" und den Kopf der Vanilla-Trophaee,
        /// passend verkleinert, mittig davor. Nur "attach" wird am Gegenstandsstaender gezeigt.
        /// </summary>
        private static bool ApplyPlaque(GameObject prefab, string creature)
        {
            if (!LoadPlaque()) return false;
            PlaceOnStand(prefab);
            Transform attach = prefab.transform.Find("attach") ?? prefab.transform;
            // Der Staender zeigt "attach/attachobj", falls vorhanden (z. B. Troll), sonst "attach"
            attach = attach.Find("attachobj") ?? attach;

            var parts = VanillaParts(attach, out Bounds b);
            if (parts.Count == 0) return false;
            Material baseMat = parts[0].Key.sharedMaterial;
            foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true)) r.enabled = false;

            // Plakette: Hoehe ModelHeight, Mitte etwas ueber dem Haltepunkt des Staenders
            float s = ModelHeight / Mathf.Max(0.01f, attach.lossyScale.y);
            Color plate = PlateColor(creature);
            Material pm = MakeMat(baseMat, "VSL_Plaque", plaqueColor, plaqueNormal);
            pm.color = Color.Lerp(Color.white, plate, 0.35f);
            // Plakette und Kopf in einem Behaelter, damit ItemStandFix sie auf liegenden Staendern aufrichten kann
            var trophy = new GameObject(TrophyRoot).transform;
            trophy.SetParent(attach, false);
            var plaque = NewPart("VSL_Plaque", trophy, plaqueMesh, pm);
            plaque.transform.localScale = Vector3.one * s;
            plaque.transform.localPosition = new Vector3(0f, -0.5f * s, 0f);
            Material fm = MakeMat(baseMat, "VSL_PlaqueFill", fillColor, null);
            fm.color = plate * 1.25f;
            NewPart("VSL_PlaqueFill", plaque.transform, fillMesh, fm);

            // Kopf: auf 80 % des Scheibendurchmessers, mittig auf der Holzscheibe, hinten leicht eingelassen
            Bounds fb = fillMesh.bounds;
            Vector3 disc = plaque.transform.localPosition + fb.center * s;
            float faceZ = plaque.transform.localPosition.z + fb.max.z * s;
            float k = 0.8f * fb.size.x * s / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.y));
            var head = new GameObject("VSL_Head");
            head.transform.SetParent(trophy, false);
            head.transform.localRotation = Quaternion.identity;
            head.transform.localScale = Vector3.one * k;
            head.transform.localPosition = new Vector3(disc.x - k * b.center.x, disc.y - k * b.center.y, faceZ - k * b.min.z - 0.08f * k * b.size.z);
            Quaternion inv = Quaternion.Inverse(attach.rotation);
            foreach (var p in parts)
            {
                Transform src = p.Key.transform;
                var go = NewPart("VSL_HeadPart", head.transform, p.Value, null);
                Material[] mats = p.Key.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    mats[i] = new Material(mats[i]) { name = "VSL_Head_" + creature };
                    if (mats[i].HasProperty("_Color")) mats[i].color = mats[i].color * HeadGold;
                }
                go.GetComponent<MeshRenderer>().sharedMaterials = mats;
                go.transform.localPosition = attach.InverseTransformPoint(src.position);
                go.transform.localRotation = inv * src.rotation;
                Vector3 ls = src.lossyScale, als = attach.lossyScale;
                go.transform.localScale = new Vector3(ls.x / als.x, ls.y / als.y, ls.z / als.z);
            }
            return true;
        }

        private static GameObject NewPart(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static Material MakeMat(Material template, string name, Texture2D color, Texture2D normal)
        {
            Material mat = template != null ? new Material(template) : new Material(Shader.Find("Standard"));
            mat.name = name;
            mat.color = Color.white;
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", color);
            if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", normal);
            if (normal != null) mat.EnableKeyword("_NORMALMAP"); else mat.DisableKeyword("_NORMALMAP");
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.35f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            return mat;
        }

        private static void TintGold(GameObject prefab)
        {
            foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var m = new Material(mats[i]);
                    if (m.HasProperty("_Color")) m.color = new Color(1f, 0.82f, 0.38f);
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
        }

        private static Stream Resource(string file)
        {
            Assembly asm = typeof(TrophyItems).Assembly;
            foreach (string n in asm.GetManifestResourceNames())
                if (n.EndsWith(".Trophies." + file)) return asm.GetManifestResourceStream(n);
            return null;
        }

        /// <summary>Format von tools/convert_trophies.py: int n, int m, n x (pos3, normal3, uv2), m x int.</summary>
        private static Mesh LoadMesh(string creature)
        {
            using (Stream st = Resource(creature + ".bin"))
            {
                if (st == null) return null;
                using (var br = new BinaryReader(st))
                {
                    int n = br.ReadInt32(), m = br.ReadInt32();
                    var pos = new Vector3[n]; var nor = new Vector3[n]; var uv = new Vector2[n];
                    for (int i = 0; i < n; i++)
                    {
                        pos[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        nor[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
                        uv[i] = new Vector2(br.ReadSingle(), br.ReadSingle());
                    }
                    var idx = new int[m];
                    for (int i = 0; i < m; i++) idx[i] = br.ReadInt32();
                    var mesh = new Mesh { name = "VSL_Trophy_" + creature };
                    if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.vertices = pos; mesh.normals = nor; mesh.uv = uv; mesh.triangles = idx;
                    mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    return mesh;
                }
            }
        }

        private static Texture2D LoadTexture(string file, bool linear)
        {
            using (Stream st = Resource(file + ".jpg"))
            {
                if (st == null) return null;
                using (var ms = new MemoryStream())
                {
                    st.CopyTo(ms);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true, linear);
                    if (!tex.LoadImage(ms.ToArray())) return null;
                    tex.name = "VSL_" + file;
                    tex.Apply(true, true);
                    return tex;
                }
            }
        }
    }

    /// <summary>
    /// Wandstaender: die Lage kommt fertig aus dem Prefab (PlaceOnStand). Liegende Staender (Regalbrett) drehen das
    /// Haltestueck so, dass die Plakette flach laege: dann aufrichten, Vorderseite vom Brett weg, Unterkante aufs Brett.
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(ItemStand), "SetVisualItem")]
    internal static class ItemStandFix
    {
        private static readonly HarmonyLib.AccessTools.FieldRef<ItemStand, GameObject> Visual = HarmonyLib.AccessTools.FieldRefAccess<ItemStand, GameObject>("m_visualItem");

        /// <summary>Merker: dieses Haltestueck ist schon behandelt (SetVisualItem laeuft alle paar Sekunden erneut).</summary>
        private class Done : MonoBehaviour { }

        private static void Postfix(ItemStand __instance)
        {
            GameObject vis = Visual(__instance);
            if (vis == null) return;
            Transform t = FindDeep(vis.transform, TrophyItems.TrophyRoot);
            if (t == null || t.GetComponent<Done>() != null) return;
            t.gameObject.AddComponent<Done>();

            if (Vector3.Dot(t.forward, Vector3.up) < 0.7f) return;
            Vector3 front = -Vector3.ProjectOnPlane(t.up, Vector3.up);
            if (front.sqrMagnitude < 0.01f) return;
            Transform body = t.Find("VSL_Plaque") ?? t.Find("VSL_Model");
            float h = body != null ? body.lossyScale.y : 0.8f;
            t.position += t.forward * TrophyItems.StandDepth;   // Wandabstand gilt hier nicht
            t.rotation = Quaternion.LookRotation(front.normalized, Vector3.up);
            t.position += Vector3.up * 0.5f * h;
        }

        internal static Transform FindDeep(Transform p, string name)
        {
            foreach (Transform c in p)
            {
                if (c.name == name) return c;
                Transform r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
