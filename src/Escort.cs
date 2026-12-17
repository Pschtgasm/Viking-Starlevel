using System.Collections.Generic;
using UnityEngine;

namespace VikingsStarlevel
{
    /// <summary>
    /// Gefolge eines Champions: Leibwaechter mit der Kennung des Champions in der ZDO. Solange einer in der Naehe lebt,
    /// nimmt der Champion weniger Schaden (IncomingDamage). Grosse Gegner bekommen kleinere Begleiter derselben Fraktion.
    /// </summary>
    internal static class Escort
    {
        internal const string Key = "vsl_escort";
        internal const float Radius = 50f;
        private const float BigHealth = 400f;

        private static readonly Dictionary<string, string> Smaller = new Dictionary<string, string>
        {
            { "Troll", "Greydwarf_Elite" }, { "Abomination", "Draugr" }, { "StoneGolem", "Hatchling" }, { "GoblinBrute", "Goblin" },
            { "BlobTar", "Goblin" }, { "SeekerBrute", "Seeker" }, { "Gjall", "Seeker" }, { "Morgen", "Charred_Melee" },
            { "FallenValkyrie", "Charred_Melee" }, { "Bjorn", "Greydwarf" },
        };

        private static Character Get(string prefab)
        {
            GameObject go = ZNetScene.instance != null ? ZNetScene.instance.GetPrefab(prefab) : null;
            return go != null ? go.GetComponent<Character>() : null;
        }

        /// <summary>Beim Besitzer, sobald der Champion feststeht.</summary>
        internal static void Spawn(Character champ, string id)
        {
            int min = Plugin.EscortMin.Value, max = Plugin.EscortMax.Value;
            string own = global::Utils.GetPrefabName(champ.gameObject);
            if (max <= 0 || ZNetScene.instance == null || own == "Serpent" || own == "BonemawSerpent") return;
            int count = Random.Range(Mathf.Min(min, max), max + 1);

            Character guard = null;
            if (Smaller.TryGetValue(own, out string small)) guard = Get(small);
            if (guard != null && guard.m_faction != champ.m_faction) guard = null;   // sonst bekaempfen sie sich
            if (guard == null)
            {
                guard = Get(own);
                if (guard == null) return;
                if (guard.m_health >= BigHealth) count = Mathf.Min(count, 1);
            }

            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.value * 0.5f) / count * Mathf.PI * 2f;
                bool inside = Character.InInterior(champ.transform.position);   // enge Gaenge: dicht am Champion bleiben
                Vector3 pos = champ.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (inside ? 1f : Random.Range(3f, 5f));
                if (!inside && ZoneSystem.instance != null && ZoneSystem.instance.GetSolidHeight(pos, out float y)
                    && Mathf.Abs(y - pos.y) < 8f) pos.y = y;
                pos.y += 0.5f;
                GameObject go = Object.Instantiate(guard.gameObject, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                Character c = go.GetComponent<Character>();
                ZNetView nv = go.GetComponent<ZNetView>();
                if (c == null || nv == null || nv.GetZDO() == null) continue;
                nv.GetZDO().Set(Key, id);
                nv.GetZDO().Set(EliteCreature.KeyInit, true);   // nicht selbst wuerfeln
                c.SetLevel(Mathf.Clamp(Plugin.EscortStars.Value, 0, Difficulty.MaxStars) + 1);
            }
        }

        /// <summary>Lebende Leibwaechter in der Naehe.</summary>
        internal static int Count(string id, Vector3 pos, Character except = null)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            int n = 0;
            foreach (Character c in Character.GetAllCharacters())
            {
                EliteCreature e = EliteCreature.Of(c);
                if (e != null && c != except && e.EscortOf == id && !c.IsDead() && Vector3.Distance(c.transform.position, pos) <= Radius) n++;
            }
            return n;
        }

        internal static EliteCreature FindChampion(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (Character c in Character.GetAllCharacters())
            {
                EliteCreature e = EliteCreature.Of(c);
                if (e != null && e.IsChampion && e.ChampionId == id && !c.IsDead()) return e;
            }
            return null;
        }

        /// <summary>Tod eines Leibwaechters (Besitzer): War es der letzte, ist der Champion schutzlos.</summary>
        internal static void OnDeath(Character c)
        {
            EliteCreature e = EliteCreature.Of(c);
            ZNetView nv = EliteCreature.NView(c);
            if (e == null || string.IsNullOrEmpty(e.EscortOf) || nv == null || !nv.IsValid() || !nv.IsOwner()) return;
            EliteCreature champ = FindChampion(e.EscortOf);
            if (champ == null || Count(e.EscortOf, champ.transform.position, c) > 0) return;
            ZDO z = EliteCreature.NView(champ.Character).GetZDO();
            Champions.Broadcast(Champions.MsgGuardsDown, champ.transform.position, z.GetString(Champions.KeyName),
                global::Utils.GetPrefabName(champ.gameObject), "", e.EscortOf, "");
        }

        /// <summary>Champion verschwindet: sein Gefolge geht mit.</summary>
        internal static void Dismiss(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            foreach (Character c in new List<Character>(Character.GetAllCharacters()))
            {
                EliteCreature e = EliteCreature.Of(c);
                ZNetView nv = e != null && e.EscortOf == id ? EliteCreature.NView(c) : null;
                if (nv == null || !nv.IsValid()) continue;
                nv.ClaimOwnership();
                nv.Destroy();
            }
        }
    }
}
