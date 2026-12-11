using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore;

namespace VikingsStarlevel
{
    // Legende der Sterne und Eigenschafts-Symbole als eigener Eintrag im Kompendium
    // (Inventar -> Kompendium, direkt unter "Protokoll"/Nachrichtenlog). Wird nicht im Profil gespeichert.
    internal static class Legend
    {
        private const int Cell = 128;
        private static TMP_SpriteAsset _asset;
        private static bool _tried;
        private static readonly Dictionary<Affix, int> _index = new Dictionary<Affix, int>();
        private static int _starIndex = -1;

        private static string DescDe(Affix a)
        {
            switch (a)
            {
                case Affix.Fiery: return "Treffer machen zusätzlich Feuerschaden, kaum Schaden durch Feuer.";
                case Affix.Frozen: return "Treffer machen Frostschaden und verlangsamen dich, kaum Schaden durch Frost.";
                case Affix.Toxic: return "Treffer machen zusätzlich Giftschaden, kaum Schaden durch Gift.";
                case Affix.Shocking: return "Treffer machen zusätzlich Blitzschaden, kaum Schaden durch Blitz.";
                case Affix.Regenerating: return "Heilt sich jede Sekunde.";
                case Affix.Shielded: return "Nimmt weniger Schaden.";
                case Affix.Reflecting: return "Wirft einen Teil des Schadens auf den Angreifer zurück.";
                case Affix.Unstoppable: return "Lässt sich nicht taumeln oder zurückstoßen.";
                case Affix.Swift: return "Bewegt sich schneller.";
                case Affix.Berserker: return "Je verletzter, desto mehr Schaden.";
                case Affix.Vampiric: return "Heilt sich mit einem Teil des verursachten Schadens.";
                case Affix.Explosive: return "Explodiert kurz nach dem Tod – Abstand halten!";
                case Affix.Summoner: return "Ruft schwer verletzt einmal Helfer seiner Art.";
                case Affix.Blinking: return "Springt ab und zu direkt neben sein Ziel.";
                case Affix.Draining: return "Jeder Treffer kostet Ausdauer, auch beim Blocken.";
                case Affix.Crushing: return "Angriffe lassen sich nicht blocken oder parieren und werfen dich stark zurück.";
            }
            return "";
        }

        private static void Build()
        {
            if (_tried) return;
            _tried = true;
            try
            {
                HudMarks.Load();
                var sprites = new List<Sprite>();
                foreach (Affix a in Affixes.All)
                    if (HudMarks._icons.TryGetValue(a, out Sprite s)) { _index[a] = sprites.Count; sprites.Add(s); }
                if (HudMarks._star != null) { _starIndex = sprites.Count; sprites.Add(HudMarks._star); }
                if (sprites.Count == 0) return;

                const int cols = 5;
                int rows = (sprites.Count + cols - 1) / cols;
                var atlas = new Texture2D(cols * Cell, rows * Cell, TextureFormat.RGBA32, false);
                atlas.SetPixels32(new Color32[atlas.width * atlas.height]);

                _asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                _asset.name = "VSL_Icons";
                // Frisches Asset: Listen anlegen und als aktuelle Version markieren, sonst versucht TMP
                // ein "Upgrade" alter Daten und stolpert ueber leere Felder (NullReference).
                _asset.spriteInfoList = new List<TMP_Sprite>();
                Traverse tr = Traverse.Create(_asset);
                tr.Field("m_Version").SetValue("1.1.0");
                if (tr.Field("m_GlyphTable").GetValue() == null) tr.Field("m_GlyphTable").SetValue(new List<TMP_SpriteGlyph>());
                if (tr.Field("m_SpriteCharacterTable").GetValue() == null) tr.Field("m_SpriteCharacterTable").SetValue(new List<TMP_SpriteCharacter>());
                if (_asset.fallbackSpriteAssets == null) _asset.fallbackSpriteAssets = new List<TMP_SpriteAsset>();
                for (int i = 0; i < sprites.Count; i++)
                {
                    Texture2D src = sprites[i].texture;
                    int x = (i % cols) * Cell, y = (rows - 1 - i / cols) * Cell;
                    Color[] px = Scale(src, Cell);
                    atlas.SetPixels(x, y, Cell, Cell, px);
                    var glyph = new TMP_SpriteGlyph((uint)i, new GlyphMetrics(Cell, Cell, 0f, Cell * 0.85f, Cell * 1.1f), new GlyphRect(x, y, Cell, Cell), 1f, 0);
                    _asset.spriteGlyphTable.Add(glyph);
                    var ch = new TMP_SpriteCharacter(0xE000u + (uint)i, glyph) { name = "vsl" + i };
                    _asset.spriteCharacterTable.Add(ch);
                }
                atlas.Apply(false, false);
                _asset.spriteSheet = atlas;
                Shader sh = Shader.Find("TextMeshPro/Sprite") ?? Shader.Find("UI/Default");
                _asset.material = new Material(sh) { mainTexture = atlas };
                _asset.UpdateLookupTables();
            }
            catch (System.Exception ex)
            {
                _asset = null;
                Plugin.Log.LogWarning("Legend icons unavailable: " + ex);
            }
        }

        // Einfaches Herunterskalieren (Bilinear), falls ein Icon nicht genau Cell gross ist
        private static Color[] Scale(Texture2D src, int size)
        {
            if (src.width == size && src.height == size) return src.GetPixels();
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = src.GetPixelBilinear((x + 0.5f) / size, (y + 0.5f) / size);
            return px;
        }

        private static string Icon(int index, string color = null)
        {
            if (_asset == null || index < 0) return "";
            return color == null ? "<sprite index=" + index + "> " : "<sprite index=" + index + " color=" + color + "> ";
        }

        // Gleiche Farben wie die Ringe der Symbole (tools/make_affix_icons.ps1)
        private static Color IconColor(Affix a)
        {
            switch (a)
            {
                case Affix.Fiery: return new Color32(255, 120, 30, 255);
                case Affix.Frozen: return new Color32(120, 200, 255, 255);
                case Affix.Toxic: return new Color32(110, 230, 70, 255);
                case Affix.Shocking: return new Color32(190, 120, 255, 255);
                case Affix.Regenerating: return new Color32(80, 220, 120, 255);
                case Affix.Shielded: return new Color32(200, 205, 215, 255);
                case Affix.Reflecting: return new Color32(240, 240, 250, 255);
                case Affix.Unstoppable: return new Color32(190, 140, 95, 255);
                case Affix.Swift: return new Color32(255, 220, 60, 255);
                case Affix.Berserker: return new Color32(235, 50, 40, 255);
                case Affix.Vampiric: return new Color32(210, 40, 60, 255);
                case Affix.Draining: return new Color32(185, 230, 50, 255);
                case Affix.Crushing: return new Color32(210, 120, 50, 255);
                case Affix.Explosive: return new Color32(255, 200, 50, 255);
                case Affix.Summoner: return new Color32(235, 225, 205, 255);
                case Affix.Blinking: return new Color32(170, 110, 255, 255);
            }
            return Color.white;
        }

        private static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        internal static string Topic => Affixes.German ? "Viking's Starlevel – Symbole" : "Viking's Starlevel – Icons";

        internal static string Text()
        {
            bool de = Affixes.German;
            var sb = new StringBuilder();
            sb.Append(de ? "<b>Sterne am Lebensbalken</b>\n" : "<b>Stars at the health bar</b>\n");
            int[][] tiers = { new[] { 1, 2 }, new[] { 3, 5 }, new[] { 6, 8 }, new[] { 9, 10 } };
            string[] tierDe = { "wie Vanilla", "stark", "sehr stark", "tödlich" };
            string[] tierEn = { "like vanilla", "strong", "very strong", "deadly" };
            for (int i = 0; i < tiers.Length; i++)
            {
                string col = Hex(HudMarks.StarColor(tiers[i][0]));
                sb.Append(Icon(_starIndex, col)).Append("<color=").Append(col).Append(">")
                  .Append(tiers[i][0]).Append("–").Append(tiers[i][1]).Append(de ? " Sterne" : " stars").Append("</color>  ")
                  .Append(de ? tierDe[i] : tierEn[i]).Append('\n');
            }
            sb.Append(de ? "\nAb 3 Sternen eine Eigenschaft, ab 6 zwei, ab 9 drei.\n\n" : "\nOne affix from 3 stars, two from 6, three from 9.\n\n");

            string[] groups = de ? new[] { "Elementar", "Defensiv", "Offensiv", "Spezial" } : new[] { "Elemental", "Defensive", "Offensive", "Special" };
            Affix[][] members =
            {
                new[] { Affix.Fiery, Affix.Frozen, Affix.Toxic, Affix.Shocking },
                new[] { Affix.Regenerating, Affix.Shielded, Affix.Reflecting, Affix.Unstoppable },
                new[] { Affix.Swift, Affix.Berserker, Affix.Vampiric, Affix.Draining, Affix.Crushing },
                new[] { Affix.Explosive, Affix.Summoner, Affix.Blinking },
            };
            for (int g = 0; g < groups.Length; g++)
            {
                sb.Append("<b>").Append(groups[g]).Append("</b>\n");
                foreach (Affix a in members[g])
                {
                    _index.TryGetValue(a, out int idx);
                    sb.Append(Icon(_index.ContainsKey(a) ? idx : -1))
                      .Append("<color=").Append(Hex(IconColor(a))).Append("><b>").Append(Affixes.Name(a, de)).Append("</b></color>  ")
                      .Append(de ? DescDe(a) : Affixes.Description(a)).Append('\n');
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }

        [HarmonyPatch(typeof(TextsDialog), "AddLog")]
        private static class AddLegend
        {
            private static readonly AccessTools.FieldRef<TextsDialog, List<TextsDialog.TextInfo>> Texts =
                AccessTools.FieldRefAccess<TextsDialog, List<TextsDialog.TextInfo>>("m_texts");

            private static void Postfix(TextsDialog __instance)
            {
                if (!Plugin.ShowLegend.Value) return;
                try
                {
                    Build();
                    if (_asset != null && __instance.m_textArea != null) __instance.m_textArea.spriteAsset = _asset;
                    List<TextsDialog.TextInfo> list = Texts(__instance);
                    list.Insert(Mathf.Min(1, list.Count), new TextsDialog.TextInfo(Topic, Text()));
                }
                catch (System.Exception ex) { Plugin.Log.LogWarning("Legend: " + ex.Message); }
            }
        }
    }
}
