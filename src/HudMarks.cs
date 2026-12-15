using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace VikingsStarlevel
{
    // Eigene Sterne (eingefaerbt nach Staerke) und Eigenschafts-Symbole am Gegner-Lebensbalken.
    internal static class HudMarks
    {
        internal static bool InHudUpdate; // waehrend EnemyHud.UpdateHuds: Name ohne Sterntext/Klammern

        internal static Sprite _star;
        internal static readonly Dictionary<Affix, Sprite> _icons = new Dictionary<Affix, Sprite>();
        private static bool _loaded;

        internal static bool StarsOn => Plugin.CustomStars.Value;
        internal static bool IconsOn => Plugin.AffixIcons.Value;

        internal static Color StarColor(int stars)
        {
            if (stars >= 9) return new Color(0.71f, 0.31f, 1f);
            if (stars >= 6) return new Color(0.94f, 0.16f, 0.12f);
            if (stars >= 3) return new Color(1f, 0.55f, 0.1f);
            return new Color(1f, 0.78f, 0.2f);
        }

        internal static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            _star = LoadSprite("Star");
            foreach (Affix a in Affixes.All)
            {
                Sprite s = LoadSprite("Affix_" + a);
                if (s != null) _icons[a] = s;
            }
        }

        internal static Sprite LoadSprite(string name, string folder = null)
        {
            Assembly asm = typeof(HudMarks).Assembly;
            string res = null;
            string end = (folder != null ? "." + folder : "") + "." + name + ".png";
            foreach (string n in asm.GetManifestResourceNames())
                if (n.EndsWith(end) && (folder != null || !n.Contains(".Trophies."))) { res = n; break; }
            if (res == null) { Plugin.Log.LogWarning("Icon missing: " + name); return null; }
            using (Stream st = asm.GetManifestResourceStream(res))
            using (MemoryStream ms = new MemoryStream())
            {
                st.CopyTo(ms);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                if (!tex.LoadImage(ms.ToArray())) return null;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Trilinear;
                return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        // ---- Zugriff auf EnemyHud (HudData ist privat) ----
        private static readonly FieldInfo HudsField = AccessTools.Field(typeof(EnemyHud), "m_huds");
        private static FieldInfo _fChar, _fGui, _fLevel2, _fLevel3, _fHealth;

        [HarmonyPatch(typeof(EnemyHud), "UpdateHuds")]
        private static class UpdateHudsPatch
        {
            private static void Prefix() { InHudUpdate = true; }

            // Nach allen anderen Mods (z. B. All-in-One QoL haengt eigene Sterne an level_3 an),
            // damit unsere Sterne die einzigen sichtbaren sind.
            [HarmonyPriority(Priority.Last)]
            [HarmonyAfter("pscht.allinoneqol", "pscht.qol")]
            private static void Postfix(EnemyHud __instance)
            {
                InHudUpdate = false;
                if (!Plugin.Enabled.Value || (!StarsOn && !IconsOn)) return;
                if (!(HudsField?.GetValue(__instance) is IDictionary huds)) return;
                Load();
                foreach (object data in huds.Values)
                {
                    if (data == null) continue;
                    if (_fChar == null)
                    {
                        System.Type t = data.GetType();
                        _fChar = AccessTools.Field(t, "m_character");
                        _fGui = AccessTools.Field(t, "m_gui");
                        _fLevel2 = AccessTools.Field(t, "m_level2");
                        _fLevel3 = AccessTools.Field(t, "m_level3");
                        _fHealth = AccessTools.Field(t, "m_healthSlow");
                    }
                    Character c = _fChar.GetValue(data) as Character;
                    GameObject gui = _fGui.GetValue(data) as GameObject;
                    RectTransform l2 = _fLevel2.GetValue(data) as RectTransform;
                    RectTransform l3 = _fLevel3.GetValue(data) as RectTransform;
                    if (c == null || gui == null || l2 == null || c.IsPlayer()) continue;

                    EliteHudRow row = gui.GetComponent<EliteHudRow>();
                    if (row == null) row = gui.AddComponent<EliteHudRow>().Init(l2, (_fHealth?.GetValue(data) as Component)?.transform as RectTransform);

                    int stars = Mathf.Max(0, c.GetLevel() - 1);
                    EliteCreature e = EliteCreature.Of(c);
                    Affix aff = e != null ? e.Affixes : Affix.None;
                    if (StarsOn && stars > 0)
                    {
                        l2.gameObject.SetActive(false);
                        if (l3 != null) l3.gameObject.SetActive(false);
                    }
                    row.Show(StarsOn ? stars : 0, IconsOn ? aff : Affix.None);
                }
            }
        }

        internal sealed class EliteHudRow : MonoBehaviour
        {
            private RectTransform _root;
            private readonly List<Image> _stars = new List<Image>();
            private readonly List<Image> _icons = new List<Image>();
            private int _lastStars = -1;
            private Affix _lastAff = (Affix)(-1);

            internal EliteHudRow Init(RectTransform level2, RectTransform bar)
            {
                GameObject go = new GameObject("VSL_Marks", typeof(RectTransform));
                _root = (RectTransform)go.transform;
                _root.SetParent(level2.parent, false);
                _root.anchorMin = level2.anchorMin;
                _root.anchorMax = level2.anchorMax;
                _root.pivot = new Vector2(0.5f, 0.5f);
                _root.anchoredPosition = level2.anchoredPosition + new Vector2(Plugin.HudOffsetX.Value, Plugin.HudOffsetY.Value);
                if (bar != null) // waagerecht unter die Mitte des Lebensbalkens (Vanilla-Sterne sitzen links)
                {
                    Vector3[] c = new Vector3[4];
                    bar.GetWorldCorners(c);
                    Vector3 mid = level2.parent.InverseTransformPoint((c[0] + c[2]) * 0.5f);
                    Vector3 lp = _root.localPosition;
                    _root.localPosition = new Vector3(mid.x + Plugin.HudOffsetX.Value, lp.y, lp.z);
                }
                _root.sizeDelta = new Vector2(10f, 10f);
                return this;
            }

            private Image NewImage(string name)
            {
                GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(_root, false);
                Image img = go.GetComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                return img;
            }

            internal void Show(int stars, Affix aff)
            {
                if (stars == _lastStars && aff == _lastAff) return;
                _lastStars = stars; _lastAff = aff;

                float ss = Plugin.HudStarSize.Value, isz = Plugin.HudIconSize.Value, gap = 1f;
                if (stars > 6) ss *= 0.85f; // lange Reihen etwas kleiner
                List<Affix> list = new List<Affix>();
                foreach (Affix a in Affixes.All) if ((aff & a) != 0 && HudMarks._icons.ContainsKey(a)) list.Add(a);

                while (_stars.Count < stars) _stars.Add(NewImage("Star"));
                while (_icons.Count < list.Count) _icons.Add(NewImage("Affix"));

                float width = stars * ss + Mathf.Max(0, stars - 1) * gap;
                if (list.Count > 0) width += (stars > 0 ? 6f : 0f) + list.Count * isz + (list.Count - 1) * 2f;
                float x = -width / 2f;
                Color col = StarColor(stars);

                for (int i = 0; i < _stars.Count; i++)
                {
                    Image img = _stars[i];
                    bool on = i < stars && _star != null;
                    img.gameObject.SetActive(on);
                    if (!on) continue;
                    img.sprite = _star; img.color = col;
                    img.rectTransform.sizeDelta = new Vector2(ss, ss);
                    img.rectTransform.anchoredPosition = new Vector2(x + ss / 2f, 0f);
                    x += ss + gap;
                }
                if (stars > 0 && list.Count > 0) x += 6f - gap;
                for (int i = 0; i < _icons.Count; i++)
                {
                    Image img = _icons[i];
                    bool on = i < list.Count;
                    img.gameObject.SetActive(on);
                    if (!on) continue;
                    img.sprite = HudMarks._icons[list[i]]; img.color = Color.white;
                    img.rectTransform.sizeDelta = new Vector2(isz, isz);
                    img.rectTransform.anchoredPosition = new Vector2(x + isz / 2f, 0f);
                    x += isz + 2f;
                }
            }
        }
    }
}
