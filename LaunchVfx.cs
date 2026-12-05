using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SbgShields
{
    /// <summary>
    /// Our own puffy smoke trail, fully skin-coloured, attached to any player who is
    /// knocked out and moving fast. One emitter per player, built once and reused.
    /// Works for remote players too: knockout state is a SyncVar and velocity replicates.
    /// </summary>
    internal static class LaunchVfx
    {
        private class Trail
        {
            public GameObject Go;
            public ParticleSystem Ps;
            public ParticleSystemRenderer Renderer;
            public Material Material;
            public bool Emitting;
            public double StartedAt;
        }

        private static readonly Dictionary<PlayerInfo, Trail> _trails = new Dictionary<PlayerInfo, Trail>();
        private static readonly List<PlayerInfo> _scratch = new List<PlayerInfo>();
        private static readonly List<PlayerInfo> _dead = new List<PlayerInfo>();
        private static Texture2D _puffTex;

        // ---- Shared helpers (also used by KillZone) ----------------------------

        private static Shader _shader;
        private static bool _shaderSearched;

        internal static Shader FindShader()
        {
            if (!_shaderSearched)
            {
                _shaderSearched = true;
                _shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                       ?? Shader.Find("Universal Render Pipeline/Unlit")
                       ?? Shader.Find("Sprites/Default");
                if (_shader != null) Plugin.Log.LogInfo("Trail shader: " + _shader.name);
                else Plugin.Log.LogWarning("No shader for the launch trail / kill flash.");
            }
            return _shader;
        }

        /// <summary>
        /// Transparent unlit particle material around a texture. additive = glow blend.
        /// intensity > 1 pushes the base colour past white-point (HDR) so bloom, where the
        /// game has it, turns the particles into a glow; without bloom they are just brighter.
        /// </summary>
        internal static Material MakeUnlitMaterial(Texture2D tex, bool additive, float intensity = 1f)
        {
            var sh = FindShader();
            if (sh == null) return null;
            var mat = new Material(sh);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend"))   mat.SetFloat("_Blend", additive ? 2f : 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)(additive ? BlendMode.One : BlendMode.SrcAlpha));
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty("_ZWrite"))  mat.SetInt("_ZWrite", 0);
            if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", additive ? 1f : 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)RenderQueue.Transparent;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            else mat.mainTexture = tex;
            var baseColor = new Color(intensity, intensity, intensity, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            else mat.color = baseColor;
            if (mat.HasProperty("_Cull")) mat.SetInt("_Cull", (int)CullMode.Off);   // billboards drawn from either side
            return mat;
        }

        /// <summary>
        /// When the local player's current launch last qualified as a big one: tumbling,
        /// at or above LaunchTrailMinPercent (or dead), moving at LaunchTrailStartSpeed
        /// or more. This is the smoke trail's own rule, and teching hangs off it too
        /// (TechNeedsBigLaunch): a hit worth teching is a hit that smokes. Tracked even
        /// with the trail visual off, so turning off the smoke does not turn off teching.
        /// </summary>
        internal static double LocalBigLaunchAt = double.MinValue;

        /// <summary>
        /// The percent half of the smoke (and tech) rule for the local player. Where there
        /// is no percent -- the layer switched off, or outside a hole -- speed alone
        /// decides, so a fast tumble in the range smokes and can be teched for practice.
        /// A percent left over from the last match no longer counts there.
        /// </summary>
        internal static bool PercentGateOpen(float percent) =>
            !Plugin.PercentEnabled.Value || !ShieldState.InPlayableHole || percent >= Plugin.LaunchTrailMinPercent.Value || KillZone.IsArmed;

        private static void TrackLocalBigLaunch()
        {
            try
            {
                var local = GameManager.LocalPlayerInfo;
                var mv = local != null ? local.Movement : null;
                if (mv == null || !mv.IsKnockedOutOrRecovering || mv.IsGrounded) return;
                if (LocalBigLaunchAt >= mv.IsKnockedOutTimestamp) return;   // already counted for this knockout
                bool percentOk = PercentGateOpen(ShieldState.Percent);
                if (percentOk && mv.Velocity.magnitude >= Plugin.LaunchTrailStartSpeed.Value) LocalBigLaunchAt = Time.timeAsDouble;
            }
            catch { }
        }

        internal static void Tick()
        {
            RageTick();
            TrackLocalBigLaunch();

            if (!Plugin.LaunchTrail.Value)
            {
                if (_trails.Count > 0) StopAll();
                return;
            }

            _scratch.Clear();
            var local = GameManager.LocalPlayerInfo;
            if (local != null) _scratch.Add(local);
            try { var r = GameManager.RemotePlayers; if (r != null) _scratch.AddRange(r); } catch { }

            _dead.Clear();
            foreach (var kv in _trails)
                if (kv.Key == null || !_scratch.Contains(kv.Key)) _dead.Add(kv.Key);
            foreach (var k in _dead) { Destroy(_trails[k]); _trails.Remove(k); }

            double now = Time.timeAsDouble;
            foreach (var p in _scratch)
            {
                if (p == null) continue;

                bool tumbling = false;
                float speed = 0f;
                try
                {
                    var mv = p.Movement;
                    tumbling = mv != null && mv.IsKnockedOutOrRecovering && !mv.IsGrounded;
                    // A remote player's rigidbody is driven by interpolation and reports no
                    // velocity of its own. Since the game's networking update the velocity
                    // comes from the entity's network rigidbody (the old synced one is gone).
                    speed = mv == null ? 0f : (ReferenceEquals(p, local) ? mv.Velocity : p.AsEntity.GetNetworkedVelocity()).magnitude;
                }
                catch { }

                // Percent gate. Ours we know; theirs we know once SbgNet has told us,
                // and until then the speed rule alone decides.
                float theirPct;
                bool percentOk = ReferenceEquals(p, local)
                                     ? PercentGateOpen(ShieldState.Percent)
                                     : !Plugin.PercentEnabled.Value || !SbgNet.TryGetPercent(p, out theirPct) || theirPct >= Plugin.LaunchTrailMinPercent.Value;

                _trails.TryGetValue(p, out var t);

                if (t == null || !t.Emitting)
                {
                    if (tumbling && percentOk && speed >= Plugin.LaunchTrailStartSpeed.Value)
                    {
                        if (t == null) { t = Create(p); if (t == null) continue; _trails[p] = t; }
                        Start(t, p);
                        t.StartedAt = now;
                    }
                    continue;
                }

                // Follow the chest so the puffs spawn from the body, not the feet.
                var anchor = p.ChestBone != null ? p.ChestBone : p.transform;
                t.Go.transform.position = anchor.position;

                // Everyone's trail now runs on the same rule: tumbling, and still fast
                // enough. It stops when you stop being knocked out; with
                // StayDownUntilLanding on that is the landing, so the smoke runs the
                // whole arc and reads as "still stunned".
                bool keep = tumbling && speed >= Plugin.LaunchTrailStopSpeed.Value;
                if (!keep && now - t.StartedAt > 0.15) Stop(t);
            }
        }

        private static Trail Create(PlayerInfo p)
        {
            try
            {
                if (_puffTex == null) _puffTex = MakePuffTexture(64);
                if (FindShader() == null) return null;

                var go = new GameObject("SbgLaunchTrail");
                go.transform.SetParent(null, false);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ps.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.loop = true;
                main.playOnAwake = false;
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.gravityModifier = -0.03f;
                main.maxParticles = 800;

                var emission = ps.emission;
                emission.enabled = true;

                var shape = ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.45f;

                // Clouds keep swelling as they thin out; they never shrink back to a dot.
                var sol = ps.sizeOverLifetime;
                sol.enabled = true;
                var grow = new AnimationCurve(new Keyframe(0f, 0.45f), new Keyframe(0.25f, 0.9f), new Keyframe(1f, 1.25f));
                sol.size = new ParticleSystem.MinMaxCurve(1f, grow);

                var col = ps.colorOverLifetime;
                col.enabled = true;

                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);

                var r = go.GetComponent<ParticleSystemRenderer>();
                var mat = MakeUnlitMaterial(_puffTex, additive: false);
                if (mat == null) { UnityEngine.Object.Destroy(go); return null; }

                r.sharedMaterial = mat;
                r.renderMode = ParticleSystemRenderMode.Billboard;
                r.sortMode = ParticleSystemSortMode.Distance;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;

                return new Trail { Go = go, Ps = ps, Renderer = r, Material = mat };
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Launch trail create failed: " + e.Message);
                return null;
            }
        }

        private static void Start(Trail t, PlayerInfo p)
        {
            Color c = Skin.Of(p);
            Color lighter = Color.Lerp(c, Color.white, 0.5f);
            float a = Mathf.Clamp01(Plugin.LaunchTrailAlpha.Value);

            var main = t.Ps.main;
            float life = Plugin.LaunchTrailLifetime.Value;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.75f, life);
            main.startSize = new ParticleSystem.MinMaxCurve(Plugin.LaunchTrailSize.Value * 0.7f, Plugin.LaunchTrailSize.Value);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(lighter.r, lighter.g, lighter.b, a), new Color(c.r, c.g, c.b, a));

            var emission = t.Ps.emission;
            emission.rateOverTime = Plugin.LaunchTrailRate.Value;
            emission.rateOverDistance = Plugin.LaunchTrailRatePerMetre.Value;

            // Stay dense for most of the life, then fade out over the last third.
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(lighter, 0f), new GradientColorKey(c, 0.45f), new GradientColorKey(c * 0.85f, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.55f), new GradientAlphaKey(0.35f, 0.85f), new GradientAlphaKey(0f, 1f) });
            var col = t.Ps.colorOverLifetime;
            col.color = new ParticleSystem.MinMaxGradient(g);

            var anchor = p.ChestBone != null ? p.ChestBone : p.transform;
            t.Go.transform.position = anchor.position;
            t.Go.SetActive(true);
            t.Ps.Play(true);
            t.Emitting = true;
        }

        private static void Stop(Trail t)
        {
            if (t == null || !t.Emitting) return;
            t.Emitting = false;
            try { t.Ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); } catch { }
        }

        private static void Destroy(Trail t)
        {
            if (t == null) return;
            if (t.Material != null) UnityEngine.Object.Destroy(t.Material);
            if (t.Go != null) UnityEngine.Object.Destroy(t.Go);
        }

        internal static void StopAll()
        {
            foreach (var kv in _trails) Destroy(kv.Value);
            _trails.Clear();
        }

        /// <summary>Plugin unload: drop the generated texture too, not just the emitters.</summary>
        internal static void DestroyAll()
        {
            StopAll();
            DestroyRage();
            if (_puffTex != null) { UnityEngine.Object.Destroy(_puffTex); _puffTex = null; }
            _shader = null;
            _shaderSearched = false;
        }

        // ---- Rage embers -------------------------------------------------------
        // Smash's rage is the attacker hitting harder at high percent; here the
        // victim's own percent already does that job. What was missing was the LOOK:
        // a player at 150% should read as one. Embers rise off the chest from
        // RageVisualMinPercent, thicker and redder toward the kill line. One emitter
        // per player; other players' percent arrives over SbgNet.

        private class Rage
        {
            public GameObject Go;
            public ParticleSystem Ps;
            public bool On;
        }

        private static readonly Dictionary<PlayerInfo, Rage> _rages = new Dictionary<PlayerInfo, Rage>();
        private static readonly List<PlayerInfo> _rageDead = new List<PlayerInfo>();
        private static Material _rageMat;
        private static Texture2D _emberTex;

        private static void RageTick()
        {
            _scratch.Clear();
            var local = GameManager.LocalPlayerInfo;
            if (local != null) _scratch.Add(local);
            try { var r = GameManager.RemotePlayers; if (r != null) _scratch.AddRange(r); } catch { }

            _rageDead.Clear();
            foreach (var kv in _rages)
                if (kv.Key == null || !_scratch.Contains(kv.Key)) _rageDead.Add(kv.Key);
            foreach (var k in _rageDead) { DestroyRage(_rages[k]); _rages.Remove(k); }

            bool layerOn = Plugin.RageVisual.Value && Plugin.PercentEnabled.Value;
            float min = Plugin.RageVisualMinPercent.Value;

            foreach (var p in _scratch)
            {
                if (p == null) continue;
                bool isLocal = ReferenceEquals(p, local);
                float pct;
                if (isLocal) pct = ShieldState.EffectivePercent;
                else if (!SbgNet.TryGetPercent(p, out pct)) pct = 0f;

                bool want = layerOn && pct >= min && !(isLocal && KillZone.IsLingering);
                try { if (want && p.Movement != null && (p.Movement.IsRespawningOrDrowning || !p.Movement.IsVisible)) want = false; } catch { }

                _rages.TryGetValue(p, out var rage);
                if (!want)
                {
                    if (rage != null && rage.On)
                    {
                        rage.On = false;
                        try { rage.Ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); } catch { }
                    }
                    continue;
                }

                if (rage == null) { rage = CreateRage(); if (rage == null) continue; _rages[p] = rage; }

                float t = Mathf.InverseLerp(min, Mathf.Max(min + 1f, Plugin.KillPercent.Value), pct);
                var em = rage.Ps.emission;
                em.rateOverTime = Mathf.Lerp(10f, 45f, t);
                var main = rage.Ps.main;
                Color hot  = Color.Lerp(new Color(1f, 0.62f, 0.18f), new Color(1f, 0.15f, 0.06f), t);
                Color core = new Color(1f, 0.88f, 0.4f);
                main.startColor = new ParticleSystem.MinMaxGradient(hot, core);

                var anchor = p.ChestBone != null ? p.ChestBone : p.transform;
                rage.Go.transform.position = anchor.position;
                if (!rage.On) { rage.On = true; rage.Ps.Play(true); }
            }
        }

        private static Rage CreateRage()
        {
            try
            {
                if (_emberTex == null) _emberTex = MakeEmberTexture(32);
                if (_rageMat == null) _rageMat = MakeUnlitMaterial(_emberTex, additive: true, intensity: Plugin.BitsGlow.Value);
                if (_rageMat == null) return null;

                var rageGo = new GameObject("SbgRageEmbers");
                var ragePs = rageGo.AddComponent<ParticleSystem>();
                ragePs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

                var main = ragePs.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.loop = true; main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.9f);
                main.startSpeed    = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
                main.startSize     = new ParticleSystem.MinMaxCurve(0.1f, 0.26f);
                main.gravityModifier = -0.15f;             // embers drift up
                main.maxParticles = 200;

                var shape = ragePs.shape;
                shape.enabled = true; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.45f;

                // Unity insists all three axes share a curve mode, or it logs
                // "Particle Velocity curves must all be in the same mode" every frame
                // from every worker thread. Two-constants on all three.
                var vel = ragePs.velocityOverLifetime;
                vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
                vel.y = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);

                var sol = ragePs.sizeOverLifetime; sol.enabled = true;
                sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));

                var col = ragePs.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
                col.color = new ParticleSystem.MinMaxGradient(g);

                var r = rageGo.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = _rageMat;
                r.renderMode = ParticleSystemRenderMode.Billboard;
                r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
                return new Rage { Go = rageGo, Ps = ragePs };
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Rage embers create failed: " + e.Message);
                return null;
            }
        }

        private static void DestroyRage(Rage rage)
        {
            if (rage == null) return;
            rage.On = false;
            if (rage.Go != null) UnityEngine.Object.Destroy(rage.Go);
        }

        private static void DestroyRage()
        {
            foreach (var kv in _rages) DestroyRage(kv.Value);
            _rages.Clear();
            if (_rageMat != null) UnityEngine.Object.Destroy(_rageMat);
            if (_emberTex != null) UnityEngine.Object.Destroy(_emberTex);
            _rageMat = null; _emberTex = null;
        }

        private static Texture2D MakeEmberTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01(1f - d * d);
                px[y * size + x] = new Color(a, a, a, a);   // premultiplied for additive, see KillZone
            }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        private static Texture2D MakePuffTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - r) / r, dy = (y + 0.5f - r) / r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                // Lumpy-edged blob with a solid core: overlapping puffs build up into a
                // cloud instead of a haze of soft dots.
                float ang = Mathf.Atan2(dy, dx);
                float wobble = 0.10f * Mathf.Sin(ang * 5f) + 0.07f * Mathf.Sin(ang * 3f + 1.3f) + 0.04f * Mathf.Sin(ang * 8f + 0.4f);
                float edge = 0.90f + wobble;
                float a = Mathf.Clamp01((edge - d) / (edge * 0.55f)); // flat centre, falls off over the outer 55%
                a = a * a * (3f - 2f * a);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }
    }
}
