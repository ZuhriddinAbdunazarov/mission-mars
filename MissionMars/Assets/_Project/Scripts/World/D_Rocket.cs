using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>The launch rocket of the intro film (the team's rocket_stages.glb, or simple shapes): two side boosters,
    /// the core stage, the upper stage, OUR lander on top and the escape tower. Stages separate and tumble away.
    /// The nose points along the rocket's local +Y; the root is at the bottom of the core stage.</summary>
    public class D_Rocket : MonoBehaviour
    {
        public Transform Core, BoosterL, BoosterR, Upper, Tower;
        public D_LanderRig Capsule;
        public ParticleSystem CoreF, CorePlume, BLF, BRF, BLPlume, BRPlume, UpperF, TowerF;
        public Light Glow;

        class Piece { public Transform T; public Vector3 p0, v, a, spin; public Quaternion r0; public float t0; }
        readonly List<Piece> pieces = new List<Piece>();

        public static D_Rocket Build(Transform parent)
        {
            var root = new GameObject("Rocket").transform; root.SetParent(parent, false);
            root.position = Vector3.zero; root.rotation = Quaternion.identity;
            var r = root.gameObject.AddComponent<D_Rocket>();
            Transform capsule = null;
            var prefab = C_Models.Prefab("rocket_stages");
            if (prefab)
            {
                var m = Instantiate(prefab, root); m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = Vector3.one;
                foreach (var c in m.GetComponentsInChildren<Collider>()) Destroy(c);
                foreach (var t in m.GetComponentsInChildren<Transform>(true))
                {
                    string s = t.name.ToLowerInvariant();
                    if (!r.Core && s.Contains("core stage")) r.Core = t;
                    else if (!r.BoosterL && s.Contains("booster - port")) r.BoosterL = t;
                    else if (!r.BoosterR && s.Contains("booster - starboard")) r.BoosterR = t;
                    else if (!r.Upper && s.Contains("upper stage")) r.Upper = t;
                    else if (!capsule && s.Contains("crew capsule")) capsule = t;
                    else if (!r.Tower && s.Contains("escape tower")) r.Tower = t;
                }
                if (!(r.Core && r.BoosterL && r.BoosterR && r.Upper && r.Tower)) { Destroy(m); r.Core = r.BoosterL = r.BoosterR = r.Upper = r.Tower = null; capsule = null; }
            }
            if (!r.Core) r.Shapes();
            float capBottom = 36.45f;
            if (capsule) { capBottom = Bottom(capsule); capsule.gameObject.SetActive(false); }
            // the crew rides in OUR lander, on top of the upper stage (its heat shield sits where the capsule was)
            const float s075 = 0.75f;
            r.Capsule = D_LanderRig.Build(root, new Vector3(0, capBottom - 0.92f * s075, 0), Quaternion.identity, s075);
            r.Capsule.Flight(); r.Capsule.AddParts();

            r.CoreF = r.Flame(r.Core, 1.6f); r.CorePlume = r.Plume(r.Core, 1.4f);
            r.BLF = r.Flame(r.BoosterL, 1.0f); r.BLPlume = r.Plume(r.BoosterL, 0.9f);
            r.BRF = r.Flame(r.BoosterR, 1.0f); r.BRPlume = r.Plume(r.BoosterR, 0.9f);
            r.UpperF = r.Flame(r.Upper, 0.9f); r.UpperF.Stop();
            r.TowerF = r.Flame(r.Tower, 0.35f, 0.6f); r.TowerF.Stop();
            r.Glow = new GameObject("EngineGlow").AddComponent<Light>(); r.Glow.transform.SetParent(root, false);
            r.Glow.transform.localPosition = new Vector3(0, -6, 0); r.Glow.type = LightType.Point; r.Glow.range = 120; r.Glow.intensity = 8; r.Glow.color = new Color(1f, 0.62f, 0.28f);
            foreach (var rr in root.GetComponentsInChildren<Renderer>(true)) if (!(rr is ParticleSystemRenderer)) rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        /// <summary>The lowest point of a stage (the rocket is still upright at the origin when this is asked).</summary>
        static float Bottom(Transform t)
        {
            bool any = false; float y = 0;
            foreach (var rr in t.GetComponentsInChildren<Renderer>()) { if (rr is ParticleSystemRenderer) continue; y = any ? Mathf.Min(y, rr.bounds.min.y) : rr.bounds.min.y; any = true; }
            return any ? y : t.position.y;
        }

        ParticleSystem Flame(Transform stage, float scale, float up = 0)
        {
            var f = FX.Flame(stage, scale);
            f.transform.position = new Vector3(stage.position.x, Bottom(stage) + up, stage.position.z);
            f.transform.rotation = Quaternion.Euler(90, 0, 0); // fire down the rocket (-Y)
            return f;
        }
        ParticleSystem Plume(Transform stage, float scale)
        {
            var p = FX.Exhaust(stage, Vector3.zero, scale);
            p.transform.position = new Vector3(stage.position.x, Bottom(stage) - 1.5f, stage.position.z);
            p.transform.rotation = Quaternion.Euler(90, 0, 0);
            return p;
        }

        void Shapes()
        {
            var white = R.Lit(new Color(0.92f, 0.92f, 0.9f), 0.4f, 0.1f); var orange = R.Lit(new Color(0.85f, 0.45f, 0.15f), 0.35f, 0.1f);
            Core = Stage("Core stage", new Vector3(0, 0, 0), 4.2f, 27.5f, orange);
            BoosterL = Stage("Booster - port", new Vector3(-3.13f, 0.21f, 0), 2.3f, 20f, white);
            BoosterR = Stage("Booster - starboard", new Vector3(3.13f, 0.21f, 0), 2.3f, 20f, white);
            Upper = Stage("Upper stage", new Vector3(0, 26.62f, 0), 3.6f, 9.8f, white);
            Tower = Stage("Escape tower", new Vector3(0, 39.5f, 0), 0.8f, 5.2f, R.HullDark);
        }
        Transform Stage(string n, Vector3 bottom, float d, float h, Material m)
        {
            var t = new GameObject(n).transform; t.SetParent(transform, false); t.localPosition = bottom;
            ProcMesh.Prim(PrimitiveType.Cylinder, "Body", t, new Vector3(0, h / 2, 0), new Vector3(d, h / 2, d), m, null, false);
            ProcMesh.Prim(PrimitiveType.Sphere, "Nose", t, new Vector3(0, h, 0), new Vector3(d, d * 0.9f, d), m, null, false);
            return t;
        }

        /// <summary>A stage lets go: it drifts off and tumbles (moves are in the rocket's own space, so it falls behind).</summary>
        public void Separate(Transform t, Vector3 v, Vector3 a, Vector3 spin)
        {
            if (!t) return;
            var par = t.parent;
            pieces.Add(new Piece { T = t, p0 = t.localPosition, r0 = t.localRotation, v = par ? par.InverseTransformVector(transform.TransformVector(v)) : v, a = par ? par.InverseTransformVector(transform.TransformVector(a)) : a, spin = spin, t0 = Time.time });
        }

        /// <summary>Which side a booster is on (-1 left, +1 right).</summary>
        public float SideOf(Transform t) => Mathf.Sign(transform.InverseTransformPoint(t.position).x);

        public void DropBoosters()
        {
            foreach (var b in new[] { BoosterL, BoosterR })
            {
                float sg = SideOf(b);
                Separate(b, new Vector3(sg * 4f, -3f, 0), new Vector3(sg * 1.2f, -18f, 0), new Vector3(0, 0, -sg * 26f));
                FX.Smoke(b.position + transform.up * 2f, 1.3f, b, 0.6f);
            }
            BLF.Stop(); BRF.Stop(); BLPlume.Stop(); BRPlume.Stop();
        }
        public void DropTower()
        {
            TowerF.Play();
            Separate(Tower, new Vector3(1f, 9f, 0), new Vector3(5f, 34f, 0), new Vector3(0, 0, -24f));
        }
        public void DropCore()
        {
            CoreF.Stop(); CorePlume.Stop();
            Separate(Core, new Vector3(0, -3f, 0.6f), new Vector3(0, -10f, 0), new Vector3(7f, 0, 4f));
            UpperF.Play();
        }
        public void DropUpper()
        {
            UpperF.Stop(); if (Glow) Glow.enabled = false;
            Separate(Upper, new Vector3(0, -1.6f, 0.2f), Vector3.zero, new Vector3(4f, 0, 2.5f));
        }

        void Update()
        {
            foreach (var p in pieces)
            {
                if (!p.T) continue;
                float e = Time.time - p.t0;
                p.T.localPosition = p.p0 + p.v * e + 0.5f * p.a * e * e;
                p.T.localRotation = p.r0 * Quaternion.Euler(p.spin * e);
                if (p.T == Tower && e > 1.6f && TowerF && TowerF.isPlaying) TowerF.Stop();
                if (e > 12f && p.T.gameObject.activeSelf) p.T.gameObject.SetActive(false);
            }
        }
    }
}
