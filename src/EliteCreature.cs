using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace VikingsStarlevel
{
    /// <summary>
    /// Haengt an jedem Gegner. Der Besitzer (Owner) wuerfelt einmalig Sterne und Eigenschaften
    /// und schreibt sie in die ZDO; alle Clients lesen sie von dort und setzen Leuchten/Tempo.
    /// </summary>
    public class EliteCreature : MonoBehaviour
    {
        internal const string KeyInit = "vsl_init", KeyAffix = "vsl_aff", KeyMinion = "vsl_minion", KeySummoned = "vsl_summoned";
        internal static readonly AccessTools.FieldRef<Character, ZNetView> NView = AccessTools.FieldRefAccess<Character, ZNetView>("m_nview");
        internal static readonly AccessTools.FieldRef<Character, int> Level = AccessTools.FieldRefAccess<Character, int>("m_level");
        internal static readonly AccessTools.FieldRef<Character, Rigidbody> Body = AccessTools.FieldRefAccess<Character, Rigidbody>("m_body");
        internal static readonly AccessTools.FieldRef<Character, BaseAI> AI = AccessTools.FieldRefAccess<Character, BaseAI>("m_baseAI");

        private static readonly string[] BossKeys =
            { "defeated_eikthyr", "defeated_gdking", "defeated_bonemass", "defeated_dragon", "defeated_goblinking", "defeated_queen", "defeated_fader" };

        internal Character Character;
        internal Affix Affixes;
        internal bool IsMinion, IsChampion;
        internal string EscortOf = "";   // Kennung des Champions, dessen Leibwaechter er ist
        internal string ChampionId => nview != null && nview.IsValid() ? nview.GetZDO().GetString(Champions.KeyId) : "";
        private object pin;
        private bool scaled;
        private float nextLink;
        private float nextVanishCheck, nextPinMove;
        private bool vanishChecked;
        private ZNetView nview;
        private bool applied;
        private float nextCheck, nextRegen, nextBlink;
        private Light glow;
        private float baseWalk, baseRun, baseSwim, baseSpeed;
        private static readonly AccessTools.FieldRef<Character, float> Speed = AccessTools.FieldRefAccess<Character, float>("m_speed");

        private void Awake()
        {
            Character = GetComponent<Character>();
            nview = NView(Character);
            if (nview != null && nview.IsValid()) nview.Register<string, long>(Revenge.Rpc, OnRevenge);
        }

        /// <summary>Beim Besitzer: das Opfer meldet, dass dieser Gegner es getoetet hat.</summary>
        private void OnRevenge(long sender, string victim, long victimId)
        {
            if (!nview.IsOwner() || !Plugin.ChampEnabled.Value || !Plugin.RevengeEnabled.Value) return;
            if (!IsChampion && !Revenge.CanRise(this)) return;
            Champions.Rise(this, victim, victimId);
        }

        private void Start()
        {
            if (nview == null || !nview.IsValid()) { enabled = false; return; }
            if (nview.IsOwner()) Roll();
            TryApply();
            nextBlink = Time.time + Random.Range(4f, Plugin.BlinkCooldown.Value);
        }

        private bool Eligible()
        {
            if (!Plugin.Enabled.Value || Character.IsPlayer() || Character.IsBoss() || Character.IsTamed()) return false;
            BaseAI ai = AI(Character);
            if (ai == null) return false;
            if (!(ai is MonsterAI) && !Plugin.AffectPassive.Value) return false;
            return !Plugin.IsExcluded(global::Utils.GetPrefabName(gameObject));
        }

        /// <summary>Nur beim Besitzer: Sterne und Eigenschaften einmalig festlegen.</summary>
        private void Roll()
        {
            ZDO zdo = nview.GetZDO();
            if (zdo.GetBool(KeyInit)) return;
            if (zdo.GetBool(KeyMinion) || !Eligible()) { zdo.Set(KeyInit, true); return; }

            Vector3 pos = transform.position;
            int tier = BiomeTier(Heightmap.FindBiome(pos));
            float km = new Vector2(pos.x, pos.z).magnitude / 1000f;
            int bosses = DefeatedBosses();
            int days = EnvMan.instance != null ? EnvMan.instance.GetDay() : 0;

            if (Champions.TryRoll(this, zdo, pos, bosses)) return;

            float chance = Plugin.BaseChance.Value + tier * Plugin.ChancePerBiome.Value + km * Plugin.ChancePerKm.Value
                         + bosses * Plugin.ChancePerBoss.Value + days / 10f * Plugin.ChancePer10Days.Value;
            chance = Mathf.Clamp(chance * Difficulty.ChanceFactor, 0f, Difficulty.MaxChance);

            // Zusatzsterne kommen auf die Vanilla-Sterne obendrauf (2-Sterne-Gegner + 1 Wurf = 3 Sterne)
            int vanillaStars = Mathf.Max(0, Character.GetLevel() - 1);
            int stars = vanillaStars;
            while (stars < Difficulty.MaxStars && Random.value < chance) stars++;
            stars = Mathf.Max(stars, Mathf.Min(vanillaStars, Difficulty.MaxStars));
            // Ueberjagtes Gebiet: feste Zusatzsterne je Stufe
            stars = Mathf.Max(stars, Mathf.Min(stars + HuntedAreas.Level(pos) * Plugin.HuntStarsPerLevel.Value, Difficulty.MaxStars));
            if (stars + 1 != Character.GetLevel()) Character.SetLevel(stars + 1);

            int count = 0;
            if (stars >= Difficulty.ThirdAffixStars) count = 3;
            else if (stars >= Difficulty.SecondAffixStars) count = 2;
            else if (stars >= Difficulty.FirstAffixStars) count = 1;
            else if (Random.value < Difficulty.LowStarAffixChance) count = 1;
            Affix aff = count > 0 ? VikingsStarlevel.Affixes.Roll(count, new System.Random(Random.Range(int.MinValue, int.MaxValue))) : Affix.None;

            zdo.Set(KeyAffix, (int)aff);
            zdo.Set(KeyInit, true);
        }

        internal static int DefeatedBosses()
        {
            int n = 0;
            if (ZoneSystem.instance != null)
                foreach (string k in BossKeys) if (ZoneSystem.instance.GetGlobalKey(k)) n++;
            return n;
        }

        internal static int BiomeTier(Heightmap.Biome b)
        {
            switch (b)
            {
                case Heightmap.Biome.BlackForest: return 1;
                case Heightmap.Biome.Swamp: case Heightmap.Biome.Ocean: return 2;
                case Heightmap.Biome.Mountain: return 3;
                case Heightmap.Biome.Plains: return 4;
                case Heightmap.Biome.Mistlands: return 5;
                case Heightmap.Biome.AshLands: return 6;
                case Heightmap.Biome.DeepNorth: return 7;
                default: return 0;
            }
        }

        /// <summary>Alle Clients: Werte aus der ZDO uebernehmen, sobald der Besitzer gewuerfelt hat.</summary>
        private void TryApply()
        {
            ZDO zdo = nview.GetZDO();
            if (zdo == null || !zdo.GetBool(KeyInit)) return;
            applied = true;
            IsMinion = zdo.GetBool(KeyMinion);
            IsChampion = zdo.GetBool(Champions.KeyChamp);
            EscortOf = zdo.GetString(Escort.Key);
            if (IsChampion)
            {
                if (!scaled) { scaled = true; transform.localScale *= Plugin.ChampScale.Value; }
                if (pin == null) pin = Champions.AddPin(transform.position, Champions.DisplayName(zdo.GetString(Champions.KeyName)));
            }
            Affixes = (Affix)zdo.GetInt(KeyAffix);

            // Stufe kann sich nach dem eigenen Awake geaendert haben (Besitzer hat neu gewuerfelt)
            int zLevel = zdo.GetInt(ZDOVars.s_level, 1);
            if (!nview.IsOwner() && zLevel != Character.GetLevel())
            {
                Level(Character) = zLevel;
                Character.m_onLevelSet?.Invoke(zLevel);
            }

            if (IsMinion)
            {
                CharacterDrop drop = GetComponent<CharacterDrop>();
                if (drop != null) drop.SetDropsEnabled(false);
            }

            if (Affixes.Has(Affix.Swift))
            {
                float m = Plugin.SwiftMultiplier.Value;
                baseWalk = Character.m_walkSpeed; baseRun = Character.m_runSpeed; baseSwim = Character.m_swimSpeed; baseSpeed = Speed(Character);
                Character.m_walkSpeed = baseWalk * m; Character.m_runSpeed = baseRun * m; Character.m_swimSpeed = baseSwim * m; Speed(Character) = baseSpeed * m;
            }

            if (Affixes != Affix.None && Plugin.Glow.Value) AddGlow();
            if ((Affixes & VikingsStarlevel.Affixes.Elemental) != 0) Visuals.AttachElementFx(this);
        }

        /// <summary>Gegner ist nachtraeglich zum Champion geworden: alte Eigenschaften zuruecknehmen und neu uebernehmen.</summary>
        private void Reapply()
        {
            if (Affixes.Has(Affix.Swift))
            {
                Character.m_walkSpeed = baseWalk; Character.m_runSpeed = baseRun; Character.m_swimSpeed = baseSwim; Speed(Character) = baseSpeed;
            }
            if (glow != null) { Destroy(glow.gameObject); glow = null; }
            for (int i = transform.childCount - 1; i >= 0; i--)
                if (transform.GetChild(i).name == "VSL_ElementFx") Destroy(transform.GetChild(i).gameObject);
            TryApply();
        }

        /// <summary>Jede Sekunde: Aufstieg zum Champion bemerken (alle), Leibwaechter an den Champion binden (Besitzer).</summary>
        private void UpdateLink()
        {
            if (!IsChampion && nview.GetZDO().GetBool(Champions.KeyChamp)) Reapply();
            if (EscortOf.Length == 0 || !nview.IsOwner() || Character.IsDead() || !(AI(Character) is MonsterAI ai) || ai.GetFollowTarget() != null) return;
            EliteCreature champ = Escort.FindChampion(EscortOf);
            if (champ != null) ai.SetFollowTarget(champ.gameObject);
        }

        private void AddGlow()
        {
            var go = new GameObject("VSL_Glow");
            go.transform.SetParent(transform, false);
            float h = 1f;
            var col = GetComponent<CapsuleCollider>();
            if (col != null) h = col.height * 0.5f * transform.localScale.y;
            go.transform.localPosition = new Vector3(0f, h / Mathf.Max(0.01f, transform.localScale.y), 0f);
            glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = IsChampion ? Champions.Gold : VikingsStarlevel.Affixes.GlowColor(Affixes);
            glow.range = Mathf.Clamp(h * 4f, 3f, 10f) * (IsChampion ? 1.5f : 1f);
            glow.intensity = 1.6f;
            glow.shadows = LightShadows.None;
        }

        private void Update()
        {
            if (nview == null || !nview.IsValid()) return;
            if (!applied)
            {
                if (Time.time >= nextCheck) { nextCheck = Time.time + 0.5f; if (nview.IsOwner()) Roll(); TryApply(); }
                return;
            }
            if (Time.time >= nextLink) { nextLink = Time.time + 1f; UpdateLink(); }
            if (glow != null) glow.intensity = 1.3f + Mathf.Sin(Time.time * 3f) * 0.35f;
            if (pin != null && Time.time >= nextPinMove) { nextPinMove = Time.time + 2f; Champions.MovePin(pin, transform.position); }
            if (IsChampion && nview.IsOwner() && !Character.IsDead() && Time.time >= nextVanishCheck)
            {
                nextVanishCheck = Time.time + 10f;
                Champions.CheckVanish(this, !vanishChecked);
                vanishChecked = true;
                if (nview == null || !nview.IsValid()) return;
            }
            if (!nview.IsOwner() || Character.IsDead() || Affixes == Affix.None) return;

            if (Affixes.Has(Affix.Regenerating) && Time.time >= nextRegen)
            {
                nextRegen = Time.time + 1f;
                if (Character.GetHealth() < Character.GetMaxHealth())
                    Character.Heal(Character.GetMaxHealth() * Plugin.RegenPercent.Value, false);
            }

            if (Affixes.Has(Affix.Summoner) && !nview.GetZDO().GetBool(KeySummoned)
                && Character.GetHealth() < Character.GetMaxHealth() * 0.5f)
            {
                nview.GetZDO().Set(KeySummoned, true);
                Summon();
            }

            if (Affixes.Has(Affix.Blinking) && Time.time >= nextBlink)
            {
                nextBlink = Time.time + Plugin.BlinkCooldown.Value;
                Blink();
            }
        }

        private void Summon()
        {
            if (ZNetScene.instance == null) return;
            GameObject prefab = ZNetScene.instance.GetPrefab(global::Utils.GetPrefabName(gameObject));
            if (prefab == null) return;
            for (int i = 0; i < Plugin.SummonCount.Value; i++)
            {
                Vector2 off = Random.insideUnitCircle.normalized * Random.Range(2f, 4f);
                Vector3 pos = transform.position + new Vector3(off.x, 0.5f, off.y);
                if (ZoneSystem.instance != null && ZoneSystem.instance.GetSolidHeight(pos, out float y)) pos.y = Mathf.Max(pos.y, y + 0.2f);
                GameObject go = Instantiate(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                ZNetView zn = go.GetComponent<ZNetView>();
                if (zn != null && zn.GetZDO() != null) zn.GetZDO().Set(KeyMinion, true);
                CharacterDrop drop = go.GetComponent<CharacterDrop>();
                if (drop != null) drop.SetDropsEnabled(false);
            }
        }

        private void Blink()
        {
            BaseAI ai = AI(Character);
            Character target = ai != null ? ai.GetTargetCreature() : null;
            if (target == null || target.IsDead()) return;
            float dist = Vector3.Distance(transform.position, target.transform.position);
            if (dist < 7f || dist > 35f || Character.InWater() || target.InWater()) return;
            Vector3 dest = target.transform.position - target.transform.forward * 2.5f + Vector3.up * 0.3f;
            transform.position = dest;
            Rigidbody body = Body(Character);
            if (body != null) { body.position = dest; body.linearVelocity = Vector3.zero; }
            Vector3 look = target.transform.position - dest; look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
        }

        private void OnDestroy()
        {
            if (pin != null) { Champions.RemovePin(pin); pin = null; }
        }

        internal int Stars => Character.GetLevel() - 1;

        internal static EliteCreature Of(Character c) => c != null ? c.GetComponent<EliteCreature>() : null;
    }

    /// <summary>Verzoegerte Explosion nach dem Tod eines explosiven Gegners.</summary>
    internal class DeathExplosion : MonoBehaviour
    {
        internal float Damage, Radius;
        private Light light;

        internal static void Spawn(Vector3 pos, float damage, float radius)
        {
            var go = new GameObject("VSL_Explosion");
            go.transform.position = pos + Vector3.up;
            var ex = go.AddComponent<DeathExplosion>();
            ex.Damage = damage; ex.Radius = radius;
        }

        private IEnumerator Start()
        {
            light = gameObject.AddComponent<Light>();
            light.type = LightType.Point; light.color = new Color(1f, 0.6f, 0.15f); light.range = Radius; light.shadows = LightShadows.None;
            Transform orb = Visuals.CreateFuseOrb(transform);
            Renderer orbR = orb != null ? orb.GetComponent<Renderer>() : null;
            const float fuse = 1.5f;
            for (float t = 0f; t < fuse; t += Time.deltaTime)
            {
                float k = t / fuse;                                   // 0 -> 1
                float pulse = Mathf.Sin(t * Mathf.Lerp(8f, 40f, k)) * 0.5f + 0.5f; // pulsiert immer schneller
                light.intensity = 1f + pulse * 3f + k * 3f;
                if (orb != null)
                {
                    float size = Mathf.Lerp(0.3f, 1.6f, k * k) * (1f + pulse * 0.15f);
                    orb.localScale = Vector3.one * size;
                    if (orbR != null) orbR.material.color = Color.Lerp(new Color(1f, 0.35f, 0.05f, 0.8f), new Color(1f, 0.95f, 0.7f, 0.95f), k * pulse);
                }
                yield return null;
            }
            if (orb != null) Destroy(orb.gameObject);
            Explode();
            light.intensity = 8f; light.range = Radius * 2f;
            for (float t = 0f; t < 0.4f; t += Time.deltaTime) { light.intensity = Mathf.Lerp(8f, 0f, t / 0.4f); yield return null; }
            Destroy(gameObject);
        }

        private void Explode()
        {
            Vector3 c = transform.position;
            Visuals.ExplosionFx(c, Radius);
            foreach (Character ch in Character.GetAllCharacters())
            {
                if (ch == null || ch.IsDead() || !(ch.IsPlayer() || ch.IsTamed())) continue;
                // Explosion laeuft bei allen Spielern: jeder trifft nur, was ihm gehoert -> genau ein Treffer
                ZNetView nv = EliteCreature.NView(ch);
                if (nv == null || !nv.IsValid() || !nv.IsOwner()) continue;
                Vector3 d = ch.GetCenterPoint() - c;
                if (d.magnitude > Radius) continue;
                var hit = new HitData();
                hit.m_damage.m_fire = Damage * 0.5f;
                hit.m_damage.m_blunt = Damage * 0.5f;
                hit.m_point = ch.GetCenterPoint();
                hit.m_dir = d.normalized;
                hit.m_pushForce = 60f;
                hit.m_blockable = true;
                hit.m_dodgeable = true;
                ch.Damage(hit);
            }
        }
    }
}
