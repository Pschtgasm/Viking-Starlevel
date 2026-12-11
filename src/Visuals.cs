using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace VikingsStarlevel
{
    /// <summary>
    /// Sichtbare Effekte: Partikel der Elementgegner (aus Valheims eigenen Statuseffekten Brennen,
    /// Frost, Gift, Blitz) und die Todesexplosion, die per RPC bei allen Spielern erscheint.
    /// </summary>
    internal static class Visuals
    {
        internal const string RpcExplosion = "VSL_Explosion";
        private static readonly HashSet<string> LoggedMissing = new HashSet<string>();

        // ---- Element-Partikel ---------------------------------------------------------------
        internal static void AttachElementFx(EliteCreature e)
        {
            if (!Plugin.ElementParticles.Value || ObjectDB.instance == null) return;
            Affix a = e.Affixes;
            if (a.Has(Affix.Fiery)) Attach(e, FindEffect<SE_Burning>("Burning"), "Burning");
            if (a.Has(Affix.Frozen)) Attach(e, FindEffect<SE_Frost>("Frost"), "Frost");
            if (a.Has(Affix.Toxic)) Attach(e, FindEffect<SE_Poison>("Poison"), "Poison");
            if (a.Has(Affix.Shocking)) Attach(e, FindEffect<StatusEffect>("Lightning"), "Lightning");
        }

        private static StatusEffect FindEffect<T>(string name) where T : StatusEffect
        {
            StatusEffect byType = null;
            foreach (StatusEffect se in ObjectDB.instance.m_StatusEffects)
            {
                if (se == null) continue;
                if (se.name == name) return se;
                if (byType == null && typeof(T) != typeof(StatusEffect) && se is T) byType = se;
            }
            return byType;
        }

        private static void Attach(EliteCreature e, StatusEffect se, string label)
        {
            if (se == null || se.m_startEffects == null || !se.m_startEffects.HasEffects())
            {
                if (LoggedMissing.Add(label)) Plugin.Log.LogWarning("Element particles: no vanilla effect found for " + label);
                return;
            }
            Transform t = e.transform;
            float scale = 1f;
            var col = e.GetComponent<CapsuleCollider>();
            if (col != null) scale = Mathf.Clamp(col.height * t.localScale.y / 1.8f, 0.6f, 3f);

            GameObject[] created = se.m_startEffects.Create(t.position, t.rotation, t, scale, -1, ZDOID.None);
            if (created == null) return;
            foreach (GameObject go in created)
            {
                if (go == null) continue;
                go.name = "VSL_ElementFx";
                // dauerhaft und stumm: Selbstzerstoerung und Dauerton entfernen
                foreach (var td in go.GetComponentsInChildren<TimedDestruction>(true)) Object.Destroy(td);
                foreach (var sfx in go.GetComponentsInChildren<ZSFX>(true)) Object.Destroy(sfx);
                foreach (var src in go.GetComponentsInChildren<AudioSource>(true)) Object.Destroy(src);
                if (go.transform.parent != t) go.transform.SetParent(t, true);
            }
        }

        // ---- Explosion fuer alle --------------------------------------------------------------
        [HarmonyPatch(typeof(Game), "Start")]
        private static class RegisterRpc
        {
            private static void Postfix()
            {
                ZRoutedRpc.instance?.Register<Vector3, float, float>(RpcExplosion, OnExplosion);
            }
        }

        /// <summary>Vom Besitzer des toten Gegners aufgerufen; laeuft bei allen Spielern (auch lokal).</summary>
        internal static void BroadcastExplosion(Vector3 pos, float damage, float radius)
        {
            if (ZRoutedRpc.instance != null) ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, RpcExplosion, pos, damage, radius);
            else DeathExplosion.Spawn(pos, damage, radius);
        }

        // ---- Explosion: grosse Bomben-Explosion in der Mitte + kleine Feuerbaelle am Rand (Reichweite) ----
        private static readonly string[] CenterCandidates =
            { "fx_siegebomb_explosion", "fx_dynamite_explosion", "fx_lavabomb_explosion", "fx_fireball_staff_explosion" };
        private static readonly string[] RingCandidates = { "fx_fireball_staff_explosion", "vfx_FireballHit" };
        private static GameObject _centerFx, _ringFx;
        private static bool _explosionSearched;

        private static GameObject FirstPrefab(string[] names)
        {
            foreach (string n in names)
            {
                GameObject p = ZNetScene.instance.GetPrefab(n);
                if (p != null) return p;
            }
            return null;
        }

        private static void FindExplosionFx()
        {
            if (_explosionSearched || ZNetScene.instance == null) return;
            _explosionSearched = true;
            _centerFx = FirstPrefab(CenterCandidates);
            _ringFx = FirstPrefab(RingCandidates);
            Plugin.Log.LogInfo("Explosion fx: centre " + (_centerFx != null ? _centerFx.name : "none") + ", edge " + (_ringFx != null ? _ringFx.name : "none"));
        }

        private static void SpawnFx(GameObject prefab, Vector3 pos, float scale)
        {
            bool old = ZNetView.m_forceDisableInit;
            ZNetView.m_forceDisableInit = true; // nur lokal anzeigen, nichts ins Netz
            GameObject go;
            try { go = Object.Instantiate(prefab, pos, Quaternion.identity); }
            finally { ZNetView.m_forceDisableInit = old; }
            foreach (ZNetView nv in go.GetComponentsInChildren<ZNetView>(true)) Object.DestroyImmediate(nv);
            foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            go.transform.localScale = Vector3.one * scale;
            Object.Destroy(go, 8f);
        }

        internal static void ExplosionFx(Vector3 center, float radius)
        {
            try
            {
                FindExplosionFx();
                if (_centerFx != null) SpawnFx(_centerFx, center, Mathf.Clamp(radius / 5f, 0.8f, 2f)); // Ton + Druckwelle
                FireballBurst(center, radius);
            }
            catch (System.Exception ex) { Plugin.Log.LogWarning("Explosion fx: " + ex.Message); }
        }

        // ---- Eigener Feuerball: weisser Kern, wogende orange-rote Feuerwolke, Funkenstrahlen ----
        private static Material _cloudMat, _sparkMat, _imageMat;
        private static bool _imageTried;

        private static Texture2D MakeTexture(bool cloud)
        {
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float ox = Random.value * 50f, oy = Random.value * 50f;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a;
                    if (cloud)
                    {
                        // Wolken-Klecks: weicher Rand, innen leicht fleckig
                        float noise = Mathf.PerlinNoise(ox + x * 0.12f, oy + y * 0.12f);
                        a = Mathf.Clamp01((1f - d) * 2.2f - 0.15f + (noise - 0.5f) * 0.6f);
                        float shade = Mathf.Lerp(0.75f, 1f, noise);
                        px[y * n + x] = new Color(shade, shade, shade, a);
                    }
                    else
                    {
                        a = Mathf.Clamp01(1f - d); a *= a;
                        px[y * n + x] = new Color(1f, 1f, 1f, a);
                    }
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Material ParticleMat(bool cloud)
        {
            Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
            return new Material(sh) { mainTexture = MakeTexture(cloud) };
        }

        private static ParticleSystem NewSystem(Transform parent, string name, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false; main.playOnAwake = false; main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        private static Gradient Grad(Color[] cols, float[] ct, float[] alphas, float[] at)
        {
            var g = new Gradient();
            var ck = new GradientColorKey[cols.Length];
            for (int i = 0; i < cols.Length; i++) ck[i] = new GradientColorKey(cols[i], ct[i]);
            var ak = new GradientAlphaKey[alphas.Length];
            for (int i = 0; i < alphas.Length; i++) ak[i] = new GradientAlphaKey(alphas[i], at[i]);
            g.SetKeys(ck, ak);
            return g;
        }

        internal static void FireballBurst(Vector3 center, float radius)
        {
            if (_cloudMat == null) _cloudMat = ParticleMat(true);
            if (_sparkMat == null) _sparkMat = ParticleMat(false);
            if (!_imageTried)
            {
                _imageTried = true;
                Sprite sp = HudMarks.LoadSprite("Explosion");
                if (sp != null)
                    _imageMat = new Material(Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default")) { mainTexture = sp.texture };
            }
            float s = Mathf.Clamp(radius / 5f, 0.5f, 3f);
            var root = new GameObject("VSL_Fireball");
            root.transform.position = center;

            // 1) Feuerwolke: viele grosse Kleckse, die nach aussen wogen und von gelb ueber orange zu dunkelrot werden
            ParticleSystem cloud = NewSystem(root.transform, "Cloud", _cloudMat);
            {
                var m = cloud.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.2f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(3f * s, 7f * s);
                m.startSize = new ParticleSystem.MinMaxCurve(1.4f * s, 2.6f * s);
                m.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                m.gravityModifier = -0.15f; // steigt leicht auf
                m.maxParticles = 200;
                var em = cloud.emission; em.SetBursts(new[] { new ParticleSystem.Burst(0f, _imageMat != null ? 35 : 70) });
                var sh = cloud.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.6f * s;
                var lv = cloud.limitVelocityOverLifetime; lv.enabled = true; lv.limit = 0.5f; lv.dampen = 0.12f;
                var rot = cloud.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1f, 1f);
                var col = cloud.colorOverLifetime; col.enabled = true;
                col.color = Grad(
                    new[] { new Color(1f, 1f, 0.85f), new Color(1f, 0.8f, 0.2f), new Color(1f, 0.42f, 0.06f), new Color(0.75f, 0.15f, 0.04f), new Color(0.3f, 0.07f, 0.03f) },
                    new[] { 0f, 0.12f, 0.35f, 0.65f, 1f },
                    new[] { 1f, 1f, 0.9f, 0f }, new[] { 0f, 0.4f, 0.7f, 1f });
                var sz = cloud.sizeOverLifetime; sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.3f, 1f), new Keyframe(1f, 1.4f)));
            }

            // 2) Heller Kern: kurzer weiss-gelber Blitz in der Mitte
            ParticleSystem core = NewSystem(root.transform, "Core", _sparkMat);
            {
                var m = core.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
                m.startSpeed = 0f;
                m.startSize = new ParticleSystem.MinMaxCurve(4f * s, 6f * s);
                m.maxParticles = 10;
                var em = core.emission; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 4) });
                var col = core.colorOverLifetime; col.enabled = true;
                col.color = Grad(new[] { new Color(1f, 1f, 0.95f), new Color(1f, 0.85f, 0.3f) }, new[] { 0f, 1f },
                                 new[] { 1f, 0f }, new[] { 0f, 1f });
                var sz = core.sizeOverLifetime; sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.3f)));
            }

            // 3) Funkenstrahlen: schnelle, gestreckte gelb-orange Streifen in alle Richtungen
            ParticleSystem sparks = NewSystem(root.transform, "Sparks", _sparkMat);
            {
                var m = sparks.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(12f * s, 24f * s);
                m.startSize = new ParticleSystem.MinMaxCurve(0.08f * s, 0.2f * s);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.5f), new Color(1f, 0.5f, 0.1f));
                m.gravityModifier = 0.6f;
                m.maxParticles = 300;
                var em = sparks.emission; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 120) });
                var sh = sparks.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f * s;
                var lv = sparks.limitVelocityOverLifetime; lv.enabled = true; lv.limit = 2f; lv.dampen = 0.05f;
                var col = sparks.colorOverLifetime; col.enabled = true;
                col.color = Grad(new[] { Color.white, new Color(1f, 0.4f, 0.1f) }, new[] { 0f, 1f }, new[] { 1f, 1f, 0f }, new[] { 0f, 0.6f, 1f });
                var r = sparks.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.06f; r.lengthScale = 3f;
            }

            // 4) Glutspritzer: kleine runde Tropfen, die herausfliegen und fallen (wie im Bild am Rand)
            ParticleSystem embers = NewSystem(root.transform, "Embers", _sparkMat);
            {
                var m = embers.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(5f * s, 11f * s);
                m.startSize = new ParticleSystem.MinMaxCurve(0.12f * s, 0.3f * s);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.7f, 0.2f), new Color(0.9f, 0.25f, 0.05f));
                m.gravityModifier = 1.2f;
                m.maxParticles = 150;
                var em = embers.emission; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
                var sh = embers.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.5f * s;
                var col = embers.colorOverLifetime; col.enabled = true;
                col.color = Grad(new[] { Color.white, new Color(0.6f, 0.1f, 0.02f) }, new[] { 0f, 1f }, new[] { 1f, 1f, 0f }, new[] { 0f, 0.7f, 1f });
            }

            // 5) Das gemalte Explosionsbild (Icons/Explosion.png): springt gross auf, waechst weiter und verblasst.
            //    Drei Lagen leicht verdreht, damit es nicht wie eine flache Scheibe wirkt.
            ParticleSystem image = null;
            if (_imageMat != null)
            {
                image = NewSystem(root.transform, "Image", _imageMat);
                var m = image.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.75f, 0.95f);
                m.startSpeed = 0f;
                m.startSize = new ParticleSystem.MinMaxCurve(7f * s, 9.5f * s);
                m.startRotation = new ParticleSystem.MinMaxCurve(-0.35f, 0.35f);
                m.gravityModifier = -0.05f;
                m.maxParticles = 5;
                var em = image.emission;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, 2), new ParticleSystem.Burst(0.08f, 1) });
                var rot = image.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
                var col = image.colorOverLifetime; col.enabled = true;
                col.color = Grad(new[] { Color.white, Color.white, new Color(0.85f, 0.6f, 0.5f) }, new[] { 0f, 0.5f, 1f },
                                 new[] { 1f, 1f, 0f }, new[] { 0f, 0.45f, 1f });
                var sz = image.sizeOverLifetime; sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.3f), new Keyframe(0.15f, 0.9f), new Keyframe(1f, 1.15f)));
            }

            // Reihenfolge: Wolke hinten, Bild davor, Kern und Funken vorne
            cloud.GetComponent<ParticleSystemRenderer>().sortingFudge = 10f;
            if (image != null) { image.GetComponent<ParticleSystemRenderer>().sortingFudge = 0f; image.Play(); }
            core.GetComponent<ParticleSystemRenderer>().sortingFudge = -5f;
            sparks.GetComponent<ParticleSystemRenderer>().sortingFudge = -10f;
            core.Play(); cloud.Play(); sparks.Play(); embers.Play();
            Object.Destroy(root, 4f);
        }

        // Gluehende Kugel fuer die Zuendzeit: waechst, pulsiert immer schneller und wird heller
        private static Material _orbMat;
        internal static Transform CreateFuseOrb(Transform parent)
        {
            try
            {
                GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(orb.GetComponent<Collider>());
                orb.name = "VSL_FuseOrb";
                orb.transform.SetParent(parent, false);
                orb.transform.localScale = Vector3.one * 0.3f;
                if (_orbMat == null)
                {
                    Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
                    _orbMat = new Material(sh);
                }
                MeshRenderer mr = orb.GetComponent<MeshRenderer>();
                mr.sharedMaterial = _orbMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.material.color = new Color(1f, 0.45f, 0.1f, 0.85f);
                return orb.transform;
            }
            catch (System.Exception ex) { Plugin.Log.LogWarning("Fuse orb: " + ex.Message); return null; }
        }

        private static void OnExplosion(long sender, Vector3 pos, float damage, float radius)
        {
            DeathExplosion.Spawn(pos, damage, radius);
        }
    }
}
