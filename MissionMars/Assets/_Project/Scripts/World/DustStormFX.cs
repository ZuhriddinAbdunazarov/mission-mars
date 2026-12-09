using UnityEngine;
using UnityEngine.UI;

namespace MissionMars
{
    /// <summary>Everything you SEE in a Mars dust storm:
    /// a tall orange dust WALL that rolls in from the horizon, sand streaks racing past, sand drifting along the ground,
    /// spinning DUST DEVILS (real: NASA rovers filmed many) and dust settling on the helmet visor.
    /// Story.DustStorm drives it with Approach (0..1: the wall comes closer) and Level (0..1: how thick the storm is).</summary>
    public class DustStormFX : MonoBehaviour
    {
        public static DustStormFX I;
        /// <summary>The wind blows TOWARD this direction (the storm comes from the other side).</summary>
        public static readonly Vector3 WindDir = new Vector3(1f, 0, 0.35f).normalized;
        public float Approach, Level;
        public bool Show = true;

        Transform wall; ParticleSystem wallPs, wallLow, streaks, drift;
        readonly Transform[] devils = new Transform[3]; readonly Vector3[] devilVel = new Vector3[3];
        Canvas visorCanvas; RawImage visor;
        float visorDust;

        public static DustStormFX Create()
        {
            if (I) Destroy(I.gameObject);
            I = new GameObject("DustStormFX").AddComponent<DustStormFX>(); I.Build(); return I;
        }

        static Color Dust(float a) // orange in the day, dark brown at night
        {
            float day = Game.Sky ? Game.Sky.Day : 1f;
            var c = Color.Lerp(new Color(0.2f, 0.14f, 0.12f), new Color(0.86f, 0.52f, 0.3f), day); c.a = a; return c;
        }

        static Color WallCol(float a) { float day = Game.Sky ? Game.Sky.Day : 1f; var c = Color.Lerp(new Color(0.16f, 0.1f, 0.08f), new Color(0.6f, 0.32f, 0.18f), day); c.a = a; return c; }

        void Build()
        {
            // ---- the wall: a long band of huge billowing puffs, kilometres wide, rolling toward you
            wall = new GameObject("StormWall").transform; wall.SetParent(transform, false);
            wallPs = FX.Make("WallPuffs", Vector3.zero, wall, FX.Alpha, ps =>
            {
                var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(7f, 10f); m.startSpeed = 0;
                m.startSize = new ParticleSystem.MinMaxCurve(38f, 70f); m.maxParticles = 700; m.simulationSpace = ParticleSystemSimulationSpace.Local;
                m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.startColor = WallCol(0.92f);
                var e = ps.emission; e.rateOverTime = 110;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(520, 50, 26); s.position = new Vector3(0, 30, 0);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.x = new ParticleSystem.MinMaxCurve(-2, 2); v.y = new ParticleSystem.MinMaxCurve(1.5f, 5f); v.z = new ParticleSystem.MinMaxCurve(2f, 6f);
                var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
                var col = ps.colorOverLifetime; col.enabled = true; col.color = FX.Grad((new Color(1, 1, 1, 0), 0), (new Color(1, 1, 1, 1), 0.2f), (new Color(1, 1, 1, 1), 0.7f), (new Color(1, 1, 1, 0), 1));
                var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.7f, 1, 1.3f));
            });
            // the dark rolling foot of the wall, close to the ground
            wallLow = FX.Make("WallFoot", Vector3.zero, wall, FX.Alpha, ps =>
            {
                var m = ps.main; m.loop = true; m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f); m.startSpeed = 0;
                m.startSize = new ParticleSystem.MinMaxCurve(18f, 34f); m.maxParticles = 500; m.simulationSpace = ParticleSystemSimulationSpace.Local;
                m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f); m.startColor = WallCol(0.95f) * new Color(0.72f, 0.68f, 0.66f, 1);
                var e = ps.emission; e.rateOverTime = 90;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(520, 6, 14); s.position = new Vector3(0, 6, 8);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local; v.y = new ParticleSystem.MinMaxCurve(0.5f, 2.5f); v.z = new ParticleSystem.MinMaxCurve(4f, 9f); v.x = new ParticleSystem.MinMaxCurve(-1, 1);
                var col = ps.colorOverLifetime; col.enabled = true; col.color = FX.Grad((new Color(1, 1, 1, 0), 0), (new Color(1, 1, 1, 1), 0.25f), (new Color(1, 1, 1, 0), 1));
            });

            // ---- sand streaks racing past (WORLD space: they keep flying when you walk)
            streaks = FX.Make("StormStreaks", Vector3.zero, transform, FX.Add, ps =>
            {
                var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f); m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f); m.maxParticles = 1500;
                m.simulationSpace = ParticleSystemSimulationSpace.World; m.startColor = new Color(1f, 0.72f, 0.48f, 0.4f);
                var e = ps.emission; e.rateOverTime = 0;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(34, 7, 34); s.position = new Vector3(0, 2.5f, 0);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(WindDir.x * 30, WindDir.x * 46); v.y = new ParticleSystem.MinMaxCurve(-1.5f, 0.5f); v.z = new ParticleSystem.MinMaxCurve(WindDir.z * 30, WindDir.z * 46);
                var r = ps.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.07f; r.lengthScale = 2f;
            });
            // ---- the thick haze puffs that drift by (soft, big)
            drift = FX.Make("StormDrift", Vector3.zero, transform, FX.Alpha, ps =>
            {
                var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f); m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(2.5f, 7f); m.maxParticles = 700;
                m.simulationSpace = ParticleSystemSimulationSpace.World; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
                var e = ps.emission; e.rateOverTime = 0;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(44, 5, 44); s.position = new Vector3(0, 1.6f, 0);
                var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
                v.x = new ParticleSystem.MinMaxCurve(WindDir.x * 9, WindDir.x * 16); v.y = new ParticleSystem.MinMaxCurve(-0.3f, 0.6f); v.z = new ParticleSystem.MinMaxCurve(WindDir.z * 9, WindDir.z * 16);
                var col = ps.colorOverLifetime; col.enabled = true; col.color = FX.Grad((new Color(1, 1, 1, 0), 0), (new Color(1, 1, 1, 1), 0.3f), (new Color(1, 1, 1, 0), 1));
            });

            // ---- dust devils: tall spinning columns of dust
            for (int i = 0; i < devils.Length; i++)
            {
                var d = new GameObject("DustDevil" + i).transform; d.SetParent(transform, false); devils[i] = d;
                FX.Make("Column", Vector3.zero, d, FX.Alpha, ps =>
                {
                    var m = ps.main; m.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 5f); m.startSpeed = 0; m.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f); m.maxParticles = 500;
                    m.simulationSpace = ParticleSystemSimulationSpace.Local; m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
                    m.startColor = new Color(0.55f, 0.3f, 0.17f, 0.85f);
                    var e = ps.emission; e.rateOverTime = 140;
                    var s = ps.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 1.1f; s.rotation = new Vector3(90, 0, 0);
                    var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
                    v.x = new ParticleSystem.MinMaxCurve(0f, 0f); v.z = new ParticleSystem.MinMaxCurve(0f, 0f); // all three in the same mode, or Unity ignores them
                    v.y = new ParticleSystem.MinMaxCurve(5f, 8f); v.orbitalY = new ParticleSystem.MinMaxCurve(3.2f); v.radial = new ParticleSystem.MinMaxCurve(0.45f);
                    var col = ps.colorOverLifetime; col.enabled = true; col.color = FX.Grad((new Color(1, 1, 1, 0), 0), (new Color(1, 1, 1, 1), 0.15f), (new Color(1, 1, 1, 0.7f), 0.6f), (new Color(1, 1, 1, 0), 1));
                    var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 0.6f, 1, 2.6f));
                });
                d.gameObject.SetActive(false);
            }

            // ---- dust on the helmet visor (a screen overlay: grains at the edges, the middle stays clear)
            visorCanvas = new GameObject("VisorDust").AddComponent<Canvas>(); visorCanvas.transform.SetParent(transform, false);
            visorCanvas.renderMode = RenderMode.ScreenSpaceOverlay; visorCanvas.sortingOrder = -5;
            visor = new GameObject("Dust").AddComponent<RawImage>(); visor.transform.SetParent(visorCanvas.transform, false);
            visor.rectTransform.anchorMin = Vector2.zero; visor.rectTransform.anchorMax = Vector2.one; visor.rectTransform.offsetMin = visor.rectTransform.offsetMax = Vector2.zero;
            visor.texture = VisorTex(); visor.raycastTarget = false; visor.color = new Color(1, 1, 1, 0);
            foreach (var ps in GetComponentsInChildren<ParticleSystem>(true)) ps.transform.localPosition = Vector3.zero; // FX.Make places them in WORLD space
        }

        static Texture2D VisorTex()
        {
            int w = 1024, h = 576; var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[w * h]; var rng = new System.Random(7);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float u = x / (float)w - 0.5f, v = (y / (float)h - 0.5f) * 0.6f;
                float edge = Mathf.SmoothStep(0.22f, 0.62f, Mathf.Sqrt(u * u + v * v) * 1.25f);
                float haze = edge * 0.5f * (0.75f + 0.25f * Mathf.PerlinNoise(x * 0.01f, y * 0.01f));
                px[y * w + x] = new Color32(196, 120, 72, (byte)(255 * haze));
            }
            for (int i = 0; i < 1400; i++)
            {   // little grains stuck on the glass, more near the edges
                int x = rng.Next(w), y = rng.Next(h);
                float u = x / (float)w - 0.5f, v = (y / (float)h - 0.5f) * 0.6f; float edge = Mathf.Sqrt(u * u + v * v) * 1.25f;
                if (rng.NextDouble() > Mathf.SmoothStep(0.45f, 0.75f, edge) * 0.9f) continue;
                int r = rng.NextDouble() < 0.8 ? 1 : 2; byte a = (byte)(70 + rng.Next(90));
                for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
                {
                    int xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= w || yy >= h || dx * dx + dy * dy > r * r) continue;
                    px[yy * w + xx] = new Color32((byte)(120 + rng.Next(40)), (byte)(72 + rng.Next(25)), (byte)(44 + rng.Next(20)), a);
                }
            }
            t.SetPixels32(px); t.Apply(); return t;
        }

        /// <summary>Where the dust devils are (NOVA points at the nearest one).</summary>
        public Vector3? NearestDevil(Vector3 from)
        {
            Vector3? best = null; float bd = 1e9f;
            foreach (var d in devils) if (d && d.gameObject.activeSelf) { float dd = (d.position - from).sqrMagnitude; if (dd < bd) { bd = dd; best = d.position; } }
            return best;
        }

        void Update()
        {
            var p = Game.Player; if (!p) return;
            var me = p.transform.position; float dt = Time.deltaTime;
            bool show = Show;
            // the wall rolls in from far away; once it has passed over you it is gone (you are INSIDE the storm)
            bool wallOn = show && Approach > 0.01f && Approach < 1f;
            if (wall.gameObject.activeSelf != wallOn) wall.gameObject.SetActive(wallOn);
            if (wallOn)
            {
                float dist = Mathf.Lerp(230f, 6f, Approach);
                var at = me - WindDir * dist; at.y = Mathf.Min(MarsTerrain.H(at.x, at.z), me.y) - 4f;
                wall.SetPositionAndRotation(at, Quaternion.LookRotation(WindDir));
                var m1 = wallPs.main; m1.startColor = WallCol(0.92f); var m2 = wallLow.main; m2.startColor = WallCol(0.95f) * new Color(0.72f, 0.68f, 0.66f, 1);
            }
            // streaks and haze: only when the storm is on you
            float lv = show ? Level : 0;
            streaks.transform.position = me; drift.transform.position = me;
            var e1 = streaks.emission; e1.rateOverTime = 1000 * lv;
            var e2 = drift.emission; e2.rateOverTime = 140 * lv;
            var sm = streaks.main; sm.startColor = new Color(1f, 0.72f, 0.48f, 0.4f * (Game.Sky ? Mathf.Lerp(0.15f, 1f, Game.Sky.Day) : 1f));
            var dm = drift.main; dm.startColor = Dust(0.32f);
            // dust devils wander with the wind, never too near (you watch them, they do not hit you)
            for (int i = 0; i < devils.Length; i++)
            {
                var d = devils[i];
                bool on = show && lv > 0.5f;
                if (d.gameObject.activeSelf != on)
                {
                    d.gameObject.SetActive(on);
                    if (on) { var side = Vector3.Cross(Vector3.up, WindDir); d.position = me - WindDir * (16 + i * 6) + side * ((i - 1) * 14 + Random.Range(-3f, 3f)); devilVel[i] = WindDir * Random.Range(3f, 5f); }
                }
                if (!on) continue;
                var pos = d.position + (devilVel[i] + Vector3.Cross(Vector3.up, WindDir) * Mathf.Sin(Time.time * 0.4f + i * 2f) * 2f) * dt;
                var off = pos - me; off.y = 0;
                if (off.magnitude > 34f) pos = me - WindDir * 22f + Vector3.Cross(Vector3.up, WindDir) * ((i - 1) * 13f); // gone past: a new one comes
                else if (off.magnitude < 9f) pos = me + off.normalized * 9f;
                pos.y = MarsTerrain.H(pos.x, pos.z);
                d.position = pos;
            }
            // the visor gets dusty in the storm and clears slowly after it
            visorDust = Mathf.MoveTowards(visorDust, show ? Level : 0, dt * (show && Level > visorDust ? 0.12f : 0.25f));
            bool inside = Game.Suit && (Game.Suit.Inside || Game.Suit.Underground);
            visor.color = new Color(1, 1, 1, inside || PlayerController.ThirdPerson ? 0 : visorDust * 0.7f);
            visorCanvas.enabled = visor.color.a > 0.005f;
        }

        public void End(float after = 4.5f)
        {
            if (streaks) streaks.Stop(); if (drift) drift.Stop();
            Destroy(gameObject, after);
            if (I == this) I = null;
        }
    }
}
