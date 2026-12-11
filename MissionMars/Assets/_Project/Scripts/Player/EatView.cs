using System.Collections;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Eating in first person, like in block-building games: the food comes up in front of your eyes, you take three
    /// quick bites (crunch!), crumbs fly, and the food gets smaller with every bite until it is gone.
    /// Potato puree and Earth food come in a squeeze POUCH (real astronaut food), chili is a red pepper, chili sauce a bottle.</summary>
    public static class EatView
    {
        static Material foil, label, red, green, cap, puree;

        /// <summary>Plays the bites (about 1.5 s). In the back view only the sounds play (the body animation shows the eating).</summary>
        public static IEnumerator Play(string id)
        {
            var cam = Game.Cam; bool fp = cam && !PlayerController.ThirdPerson;
            Transform root = null, food = null;
            Color crumb = new Color(0.95f, 0.82f, 0.5f);
            if (fp)
            {
                root = new GameObject("EatView").transform; root.SetParent(cam.transform, false);
                food = new GameObject("Food").transform; food.SetParent(root, false);
                crumb = Build(id, food);
                foreach (var r in root.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            }
            // the back view: the food is IN THE ASTRONAUT'S HAND (the body animation brings it to the helmet), and it gets smaller with each bite
            Transform held = null; var rig = fp ? null : AstroRig.OnPlayer(); var hand = rig ? rig.HandBone(1) : null;
            if (hand)
            {
                held = new GameObject("HeldFood").transform; held.SetParent(hand, false);
                // in the palm, standing up and facing the helmet (set in world space: the hand bone's own axes are unknown)
                var bf = rig.transform.forward; held.position = hand.position + bf * 0.05f + Vector3.up * 0.04f; held.rotation = Quaternion.LookRotation(-bf, Vector3.up);
                var hf = new GameObject("Food").transform; hf.SetParent(held, false); crumb = Build(id, hf);
                held.localScale = Vector3.one * (1.8f / Mathf.Max(0.01f, hand.lossyScale.x)); // big enough to see from behind the astronaut
            }
            Vector3 rest = new Vector3(0.02f, -0.3f, 0.46f), mouth = new Vector3(0, -0.13f, 0.27f);
            // up into view
            for (float t = 0; t < 1 && fp; t += Time.deltaTime / 0.25f)
            {
                if (!root) yield break;
                root.localPosition = Vector3.Lerp(rest + Vector3.down * 0.25f, rest, Tween.EaseOut(t));
                root.localRotation = Quaternion.Euler(-8f, 14f, -10f);
                yield return null;
            }
            bool crunchy = id == "CHILI";
            // UP to the mouth, STAY there and eat (about 1.6 s, three bites), then down again
            for (float t = 0; t < 1 && fp; t += Time.deltaTime / 0.3f)
            {
                if (!root) yield break;
                float k = Tween.EaseOut(t);
                root.localPosition = Vector3.Lerp(rest, mouth, k);
                root.localRotation = Quaternion.Euler(-8f - 22f * k, 14f * (1 - k), -10f * (1 - k));
                yield return null;
            }
            for (int bite = 0; bite < 3; bite++)
            {
                for (float t = 0; t < 1; t += Time.deltaTime / 0.55f)
                {   // held at the mouth: small chewing shakes
                    if (fp && root)
                    {
                        root.localPosition = mouth + new Vector3(0, Mathf.Sin(t * 30f) * 0.005f, -Mathf.Sin(t * Mathf.PI) * 0.015f);
                        root.localRotation = Quaternion.Euler(-30f, 0, 0);
                    }
                    yield return null;
                }
                Sfx.Play(crunchy || id == "POUCH" ? "crunch" : "whoosh", crunchy ? 0.7f : 0.35f, crunchy ? Random.Range(0.9f, 1.15f) : 2.2f);
                if (Game.Player) Game.Player.Shake(0.008f, 0.08f);
                if (fp && cam) Crumbs(cam.transform, crumb, 9);
                if (fp && food) food.localScale = Vector3.one * (bite == 2 ? 0 : 1f - 0.32f * (bite + 1));
                if (held) { held.localScale *= bite == 2 ? 0 : (1f - 0.32f * (bite + 1)) / (1f - 0.32f * bite); if (Game.Player && !fp) Crumbs(held, crumb, 6); }
            }
            // the empty hand goes down again
            for (float t = 0; t < 1 && fp; t += Time.deltaTime / 0.35f)
            {
                if (!root) yield break;
                root.localPosition = Vector3.Lerp(mouth, rest + Vector3.down * 0.3f, Tween.EaseIn(t));
                yield return null;
            }
            if (root) Object.Destroy(root.gameObject);
            if (held) Object.Destroy(held.gameObject);
        }

        /// <summary>The food model (about 15 cm). Returns the colour of its crumbs.</summary>
        static Color Build(string id, Transform t)
        {
            foil = foil ? foil : R.Lit(new Color(0.78f, 0.8f, 0.83f), 0.75f, 0.85f);
            label = label ? label : R.Lit(new Color(0.15f, 0.35f, 0.75f), 0.4f);
            red = red ? red : R.Lit(Greenhouse.ChiliColor, 0.75f);
            green = green ? green : R.Lit(new Color(0.22f, 0.5f, 0.12f), 0.5f);
            cap = cap ? cap : R.Lit(new Color(0.95f, 0.95f, 0.95f), 0.6f);
            puree = puree ? puree : R.Lit(new Color(1f, 0.86f, 0.52f), 0.3f);
            switch (id)
            {
                case "CHILI": // a long red pepper with a green stem
                    ProcMesh.Prim(PrimitiveType.Capsule, "Pepper", t, Vector3.zero, new Vector3(0.045f, 0.075f, 0.045f), red, new Vector3(0, 0, 70), false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Stem", t, new Vector3(-0.075f, 0.03f, 0), new Vector3(0.012f, 0.02f, 0.012f), green, new Vector3(0, 0, 50), false);
                    return new Color(0.85f, 0.15f, 0.08f);
                case "SAUCE": // a small squeeze bottle of hot sauce
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Bottle", t, Vector3.zero, new Vector3(0.06f, 0.06f, 0.06f), red, null, false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Label", t, new Vector3(0, -0.005f, 0), new Vector3(0.062f, 0.025f, 0.062f), cap, null, false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Neck", t, new Vector3(0, 0.075f, 0), new Vector3(0.022f, 0.02f, 0.022f), cap, null, false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Tip", t, new Vector3(0, 0.1f, 0), new Vector3(0.01f, 0.012f, 0.01f), red, null, false);
                    return new Color(0.9f, 0.2f, 0.08f);
                default: // PUREE and POUCH: a foil squeeze pouch with a label and a spout, like on the Space Station
                    ProcMesh.Prim(PrimitiveType.Cube, "Pouch", t, Vector3.zero, new Vector3(0.11f, 0.15f, 0.025f), foil, null, false);
                    ProcMesh.Prim(PrimitiveType.Cube, "Label", t, new Vector3(0, -0.01f, -0.0135f), new Vector3(0.085f, 0.07f, 0.002f), id == "PUREE" ? puree : label, null, false);
                    ProcMesh.Prim(PrimitiveType.Cylinder, "Spout", t, new Vector3(0, 0.088f, 0), new Vector3(0.022f, 0.014f, 0.022f), cap, null, false);
                    return id == "PUREE" ? new Color(1f, 0.86f, 0.52f) : new Color(0.85f, 0.7f, 0.45f);
            }
        }

        /// <summary>Small crumbs that fall out of the bite, in front of the eyes.</summary>
        static void Crumbs(Transform cam, Color c, int n)
        {
            var host = Game.Hud ? (MonoBehaviour)Game.Hud : null; if (!host) return;
            var m = R.Lit(c, 0.3f);
            for (int i = 0; i < n; i++)
            {
                var p = cam.position + cam.forward * 0.26f - cam.up * 0.1f + cam.right * Random.Range(-0.03f, 0.03f);
                var g = ProcMesh.Prim(PrimitiveType.Cube, "Crumb", null, p, Vector3.one * Random.Range(0.006f, 0.012f), m, new Vector3(Random.value * 90, Random.value * 90, 0), false);
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var v = cam.forward * Random.Range(0.1f, 0.4f) + cam.right * Random.Range(-0.5f, 0.5f) + cam.up * Random.Range(0.2f, 0.7f);
                host.StartCoroutine(Fall(g.transform, v));
            }
        }
        static IEnumerator Fall(Transform t, Vector3 v)
        {
            for (float a = 0; a < 0.6f && t; a += Time.deltaTime)
            {
                v += Vector3.down * 3.71f * Time.deltaTime; // Mars gravity: the crumbs fall slowly
                t.position += v * Time.deltaTime; t.Rotate(400f * Time.deltaTime, 300f * Time.deltaTime, 0);
                yield return null;
            }
            if (t) Object.Destroy(t.gameObject);
        }
    }
}
