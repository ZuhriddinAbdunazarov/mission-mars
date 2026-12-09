using System;
using System.Collections.Generic;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Kid-friendly icons drawn in code (white shapes, tinted by the Image colour).</summary>
    public static class Icons
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static bool Circle(Vector2 p, float x, float y, float r) => (p - new Vector2(x, y)).sqrMagnitude <= r * r;
        static bool Box(Vector2 p, float x, float y, float w, float h, float r = 0)
        {
            float dx = Mathf.Abs(p.x - x) - (w - r), dy = Mathf.Abs(p.y - y) - (h - r);
            return new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0) <= r;
        }
        static bool Seg(Vector2 p, Vector2 a, Vector2 b, float r)
        {
            var pa = p - a; var ba = b - a; float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / ba.sqrMagnitude);
            return (pa - ba * h).magnitude <= r;
        }
        static bool Poly(Vector2 p, params float[] xy)
        {
            bool inside = false; int n = xy.Length / 2;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float xi = xy[i * 2], yi = xy[i * 2 + 1], xj = xy[j * 2], yj = xy[j * 2 + 1];
                if ((yi > p.y) != (yj > p.y) && p.x < (xj - xi) * (p.y - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }
        static bool Ring(Vector2 p, float x, float y, float r, float w) { float d = (p - new Vector2(x, y)).magnitude; return d <= r && d >= r - w; }
        /// <summary>An ellipse outline turned by deg degrees (chain links, the globe, the mouse).</summary>
        static bool ERing(Vector2 p, float x, float y, float rx, float ry, float w, float deg = 0)
        {
            float a = -deg * Mathf.Deg2Rad, dx = p.x - x, dy = p.y - y;
            float u = dx * Mathf.Cos(a) - dy * Mathf.Sin(a), v = dx * Mathf.Sin(a) + dy * Mathf.Cos(a);
            float o = (u * u) / (rx * rx) + (v * v) / (ry * ry), i = (u * u) / ((rx - w) * (rx - w)) + (v * v) / ((ry - w) * (ry - w));
            return o <= 1 && i >= 1;
        }
        /// <summary>A chili pepper: a fat curved body that gets thin at the tip, with a green stem.</summary>
        static bool Chili(Vector2 p)
        {
            for (int k = 0; k <= 24; k++)
            {
                float t = k / 24f, u = 1 - t;
                var c = u * u * new Vector2(-0.5f, 0.42f) + 2 * u * t * new Vector2(0.45f, 0.35f) + t * t * new Vector2(0.62f, -0.75f);
                if (Circle(p, c.x, c.y, Mathf.Lerp(0.3f, 0.04f, t))) return true;
            }
            return Seg(p, new Vector2(-0.62f, 0.5f), new Vector2(-0.82f, 0.88f), 0.07f) || Circle(p, -0.6f, 0.5f, 0.17f);
        }
        static bool GithubMark(Vector2 p)
        {
            if (!Circle(p, 0, 0, 0.98f)) return false;
            bool cat = (p.x * p.x) / (0.52f * 0.52f) + ((p.y - 0.1f) * (p.y - 0.1f)) / (0.44f * 0.44f) <= 1
                || Poly(p, -0.5f, 0.22f, -0.44f, 0.7f, -0.16f, 0.48f) || Poly(p, 0.5f, 0.22f, 0.44f, 0.7f, 0.16f, 0.48f)
                || Box(p, 0, -0.62f, 0.2f, 0.42f, 0.06f)
                || Seg(p, new Vector2(-0.2f, -0.52f), new Vector2(-0.5f, -0.42f), 0.08f) || Seg(p, new Vector2(-0.5f, -0.42f), new Vector2(-0.66f, -0.2f), 0.07f);
            return !cat;
        }

        static float[] StarPts(int n, float ro, float ri, float rot = 90)
        {
            var a = new float[n * 4];
            for (int i = 0; i < n * 2; i++)
            {
                float ang = (rot + i * 180f / n) * Mathf.Deg2Rad; float r = i % 2 == 0 ? ro : ri;
                a[i * 2] = Mathf.Cos(ang) * r; a[i * 2 + 1] = Mathf.Sin(ang) * r;
            }
            return a;
        }

        static readonly Dictionary<string, Func<Vector2, bool>> shapes = new Dictionary<string, Func<Vector2, bool>>
        {
            ["power"] = p => Poly(p, 0.2f, 0.95f, -0.55f, -0.08f, -0.05f, -0.08f, -0.22f, -0.95f, 0.58f, 0.12f, 0.06f, 0.12f),
            ["air"] = p => Circle(p, -0.1f, -0.18f, 0.6f) && !Circle(p, -0.3f, 0.05f, 0.14f) || Circle(p, 0.55f, 0.5f, 0.3f) || Circle(p, -0.55f, 0.68f, 0.18f),
            ["food"] = p => { float c = 0.866f, sn = 0.5f; float x = p.x * c + p.y * sn, y = -p.x * sn + p.y * c; bool body = (x * x) / (0.86f * 0.86f) + (y * y) / (0.56f * 0.56f) <= 1 || Circle(p, -0.38f, -0.3f, 0.42f) || Circle(p, 0.42f, 0.28f, 0.4f); bool eye = Circle(p, -0.3f, -0.12f, 0.07f) || Circle(p, 0.18f, 0.12f, 0.07f) || Circle(p, 0.5f, 0.42f, 0.06f) || Circle(p, -0.05f, -0.42f, 0.06f); return body && !eye; }, // a potato (all the food in the game is Mars potatoes)
            ["health"] = p => { float x = p.x * 1.15f, y = p.y * 1.15f + 0.15f; float a = x * x + y * y - 1; return a * a * a - x * x * y * y * y <= 0; },
            ["shield"] = p => Poly(p, -0.75f, 0.85f, 0, 0.98f, 0.75f, 0.85f, 0.72f, 0.05f, 0, -0.95f, -0.72f, 0.05f) && !(Poly(p, -0.5f, 0.68f, 0, 0.78f, 0.5f, 0.68f, 0.48f, 0.08f, 0, -0.62f, -0.48f, 0.08f) && p.x > 0),
            ["science"] = p => Poly(p, StarPts(5, 0.98f, 0.42f)),
            ["battery"] = p => (Box(p, 0, -0.08f, 0.5f, 0.85f, 0.12f) && !Box(p, 0, -0.08f, 0.34f, 0.69f, 0.05f)) || Box(p, 0, 0.86f, 0.2f, 0.1f) || Box(p, 0, -0.38f, 0.26f, 0.32f, 0.04f),
            ["sun"] = p => Circle(p, 0, 0, 0.45f) || RaysHit(p, 8, 0.6f, 0.95f, 0.09f),
            ["flare"] = p => Circle(p, 0, 0, 0.38f) || Poly(p, StarPts(12, 0.98f, 0.5f, 0)),
            ["chute"] = p => (Circle(p, 0, 0.1f, 0.88f) && p.y > 0.12f) || Poly(p, -0.86f, 0.14f, -0.74f, 0.14f, -0.04f, -0.62f, -0.14f, -0.62f) || Poly(p, 0.86f, 0.14f, 0.74f, 0.14f, 0.04f, -0.62f, 0.14f, -0.62f) || Box(p, 0, -0.25f, 0.05f, 0.38f) || Box(p, 0, -0.78f, 0.22f, 0.2f, 0.05f),
            ["rocket"] = p => (Circle(p, 0, 0.1f, 0.38f) && p.y > -0.4f && Mathf.Abs(p.x) < 0.38f - Mathf.Max(0, p.y - 0.1f) * 0.6f) || Poly(p, -0.32f, -0.2f, -0.62f, -0.75f, -0.3f, -0.55f) || Poly(p, 0.32f, -0.2f, 0.62f, -0.75f, 0.3f, -0.55f) || Poly(p, -0.18f, -0.5f, 0.18f, -0.5f, 0, -0.98f),
            ["warn"] = p => Poly(p, 0, 0.95f, 0.98f, -0.8f, -0.98f, -0.8f) && !Box(p, 0, 0.12f, 0.08f, 0.38f, 0.06f) && !Circle(p, 0, -0.52f, 0.1f),
            ["play"] = p => Poly(p, -0.5f, 0.8f, 0.8f, 0, -0.5f, -0.8f),
            ["plus"] = p => Box(p, 0, 0, 0.8f, 0.2f, 0.1f) || Box(p, 0, 0, 0.2f, 0.8f, 0.1f),
            ["minus"] = p => Box(p, 0, 0, 0.8f, 0.2f, 0.1f),
            ["build"] = p => (Seg(p, new Vector2(-0.65f, -0.65f), new Vector2(0.35f, 0.35f), 0.16f)) || (Ring(p, 0.48f, 0.48f, 0.45f, 0.2f) && !Poly(p, 0.48f, 0.48f, 1.2f, 0.8f, 0.8f, 1.2f)),
            ["drill"] = p => Poly(p, -0.35f, 0.9f, 0.35f, 0.9f, 0.1f, -0.2f, -0.1f, -0.2f) || Poly(p, -0.12f, -0.2f, 0.12f, -0.2f, 0, -0.98f) || Box(p, 0, 0.6f, 0.55f, 0.08f),
            ["dust"] = p => Circle(p, -0.35f, 0.1f, 0.38f) || Circle(p, 0.2f, 0.25f, 0.45f) || Circle(p, 0.5f, -0.15f, 0.32f) || Box(p, 0.05f, -0.25f, 0.72f, 0.2f, 0.18f),
            ["robot"] = p => (Box(p, 0, -0.05f, 0.78f, 0.6f, 0.3f) && !Circle(p, -0.32f, 0, 0.17f) && !Circle(p, 0.32f, 0, 0.17f) && !Box(p, 0, -0.35f, 0.3f, 0.06f, 0.05f)) || Seg(p, new Vector2(0, 0.55f), new Vector2(0, 0.85f), 0.07f) || Circle(p, 0, 0.88f, 0.13f),
            ["crew"] = p => Circle(p, 0, 0.42f, 0.38f) && !Box(p, 0, 0.42f, 0.25f, 0.14f, 0.12f) || Box(p, 0, -0.55f, 0.55f, 0.38f, 0.3f),
            ["data"] = p => Ring(p, -0.5f, -0.5f, 0.55f, 0.16f) && p.x > -0.5f && p.y > -0.5f || Ring(p, -0.5f, -0.5f, 1.05f, 0.16f) && p.x > -0.5f && p.y > -0.5f || Circle(p, -0.4f, -0.4f, 0.2f),
            ["water"] = p => Circle(p, 0, -0.3f, 0.55f) || Poly(p, -0.48f, -0.05f, 0.48f, -0.05f, 0, 0.95f),
            ["check"] = p => Seg(p, new Vector2(-0.6f, 0), new Vector2(-0.15f, -0.5f), 0.16f) || Seg(p, new Vector2(-0.15f, -0.5f), new Vector2(0.7f, 0.55f), 0.16f),
            ["close"] = p => Seg(p, new Vector2(-0.6f, -0.6f), new Vector2(0.6f, 0.6f), 0.15f) || Seg(p, new Vector2(-0.6f, 0.6f), new Vector2(0.6f, -0.6f), 0.15f),
            ["clock"] = p => Ring(p, 0, 0, 0.9f, 0.16f) || Seg(p, Vector2.zero, new Vector2(0, 0.55f), 0.1f) || Seg(p, Vector2.zero, new Vector2(0.4f, 0), 0.1f),
            ["dot"] = p => Circle(p, 0, 0, 0.9f),
            // a space-food squeeze pouch: a soft bag with a spout and cap on top, and a label band
            ["moon"] = p => Circle(p, 0, 0, 0.82f) && !Circle(p, 0.38f, 0.28f, 0.68f), // a crescent: night
            // ---- menu buttons ----
            ["github"] = p => GithubMark(p),
            ["book"] = p => (Poly(p, -0.96f, 0.6f, -0.06f, 0.42f, -0.06f, -0.7f, -0.96f, -0.52f) || Poly(p, 0.96f, 0.6f, 0.06f, 0.42f, 0.06f, -0.7f, 0.96f, -0.52f))
                && !Seg(p, new Vector2(-0.78f, 0.28f), new Vector2(-0.24f, 0.18f), 0.04f) && !Seg(p, new Vector2(-0.78f, 0.02f), new Vector2(-0.24f, -0.08f), 0.04f) && !Seg(p, new Vector2(-0.78f, -0.24f), new Vector2(-0.24f, -0.34f), 0.04f)
                && !Seg(p, new Vector2(0.78f, 0.28f), new Vector2(0.24f, 0.18f), 0.04f) && !Seg(p, new Vector2(0.78f, 0.02f), new Vector2(0.24f, -0.08f), 0.04f) && !Seg(p, new Vector2(0.78f, -0.24f), new Vector2(0.24f, -0.34f), 0.04f),
            ["gear"] = p => (Circle(p, 0, 0, 0.62f) || RaysHit(p, 8, 0.5f, 0.92f, 0.17f)) && !Circle(p, 0, 0, 0.26f),
            ["exit"] = p => (Box(p, -0.38f, 0, 0.45f, 0.9f, 0.05f) && !Box(p, -0.38f, 0, 0.3f, 0.75f)) || Seg(p, new Vector2(-0.1f, 0), new Vector2(0.62f, 0), 0.11f) || Poly(p, 0.98f, 0, 0.56f, 0.38f, 0.56f, -0.38f),
            ["question"] = p => (Ring(p, 0, 0.38f, 0.5f, 0.17f) && (p.y > 0.38f || p.x > 0.05f)) || Seg(p, new Vector2(0.28f, 0.0f), new Vector2(0, -0.28f), 0.1f) || Circle(p, 0, -0.7f, 0.13f),
            ["restart"] = p => (Ring(p, 0, 0, 0.78f, 0.19f) && !(p.x > 0 && p.y > p.x * 0.3f)) || Poly(p, 0.95f, 0.29f, 0.37f, 0.11f, 0.54f, 0.62f),
            ["sound"] = p => Box(p, -0.62f, 0, 0.16f, 0.26f) || Poly(p, -0.48f, 0.26f, 0.0f, 0.66f, 0.0f, -0.66f, -0.48f, -0.26f)
                || ((Ring(p, 0.05f, 0, 0.46f, 0.12f) || Ring(p, 0.05f, 0, 0.82f, 0.12f)) && p.x > 0.22f && Mathf.Abs(p.y) < (p.x - 0.05f) * 1.25f),
            ["globe"] = p => Ring(p, 0, 0, 0.92f, 0.12f) || (Circle(p, 0, 0, 0.9f) && (Box(p, 0, 0, 0.9f, 0.055f) || Box(p, 0, 0.45f, 0.9f, 0.05f) || Box(p, 0, -0.45f, 0.9f, 0.05f) || ERing(p, 0, 0, 0.42f, 0.9f, 0.11f))),
            ["mouse"] = p => ERing(p, 0, -0.05f, 0.55f, 0.88f, 0.13f) || Box(p, 0, 0.42f, 0.055f, 0.4f) || Box(p, 0, 0.05f, 0.5f, 0.055f) || Box(p, 0, 0.42f, 0.09f, 0.16f, 0.08f),
            // ---- bag items (each its own picture) ----
            ["chain"] = p => ERing(p, -0.5f, 0.5f, 0.5f, 0.31f, 0.15f, -45) || ERing(p, 0.5f, -0.5f, 0.5f, 0.31f, 0.15f, -45) || Seg(p, new Vector2(-0.32f, 0.32f), new Vector2(0.32f, -0.32f), 0.14f),
            ["cable"] = p => Ring(p, -0.18f, 0.15f, 0.72f, 0.15f) || Ring(p, -0.18f, 0.15f, 0.44f, 0.13f) || Circle(p, -0.18f, 0.15f, 0.12f)
                || Seg(p, new Vector2(0.4f, -0.3f), new Vector2(0.66f, -0.6f), 0.08f) || Box(p, 0.76f, -0.74f, 0.16f, 0.13f, 0.04f) || Seg(p, new Vector2(0.86f, -0.92f), new Vector2(0.95f, -1.0f), 0.04f),
            ["chili"] = p => Chili(p),
            ["ice"] = p => (Poly(p, 0, 0.88f, 0.78f, 0.46f, 0, 0.04f, -0.78f, 0.46f) || Poly(p, -0.78f, 0.46f, 0, 0.04f, 0, -0.92f, -0.78f, -0.5f) || Poly(p, 0.78f, 0.46f, 0, 0.04f, 0, -0.92f, 0.78f, -0.5f))
                && !Seg(p, new Vector2(0, 0.04f), new Vector2(0, -0.92f), 0.035f) && !Seg(p, new Vector2(-0.78f, 0.46f), new Vector2(0, 0.04f), 0.035f) && !Seg(p, new Vector2(0, 0.04f), new Vector2(0.78f, 0.46f), 0.035f),
            ["rock"] = p => Poly(p, -0.88f, -0.55f, -0.62f, 0.18f, -0.18f, 0.56f, 0.42f, 0.48f, 0.86f, -0.08f, 0.66f, -0.6f)
                && !Seg(p, new Vector2(-0.2f, 0.3f), new Vector2(0.05f, -0.1f), 0.04f) && !Seg(p, new Vector2(0.4f, 0.1f), new Vector2(0.2f, -0.3f), 0.035f),
            ["valve"] = p => Ring(p, 0, 0.3f, 0.56f, 0.13f) || Seg(p, new Vector2(-0.45f, 0.3f), new Vector2(0.45f, 0.3f), 0.07f) || Seg(p, new Vector2(0, -0.15f), new Vector2(0, 0.75f), 0.07f)
                || Circle(p, 0, 0.3f, 0.14f) || Box(p, 0, -0.42f, 0.12f, 0.3f) || Box(p, 0, -0.74f, 0.86f, 0.15f, 0.05f),
            ["pump"] = p => Ring(p, -0.12f, -0.05f, 0.4f, 0.13f) || Circle(p, -0.12f, -0.05f, 0.11f) || Box(p, 0.5f, -0.05f, 0.24f, 0.12f, 0.03f) || Box(p, -0.12f, 0.62f, 0.12f, 0.22f, 0.03f) || Box(p, 0, -0.78f, 0.7f, 0.06f, 0.02f),
            ["chip"] = p => (Box(p, 0, 0, 0.56f, 0.56f, 0.08f) && !Box(p, 0, 0, 0.36f, 0.36f, 0.03f)) || Box(p, 0, 0, 0.18f, 0.18f, 0.03f)
                || ((Mathf.Repeat(p.x + 0.11f, 0.26f) < 0.12f && Mathf.Abs(p.x) < 0.45f && Mathf.Abs(p.y) > 0.56f && Mathf.Abs(p.y) < 0.9f)
                || (Mathf.Repeat(p.y + 0.11f, 0.26f) < 0.12f && Mathf.Abs(p.y) < 0.45f && Mathf.Abs(p.x) > 0.56f && Mathf.Abs(p.x) < 0.9f)),
            ["nozzle"] = p => { float t = (0.45f - p.y) / 1.33f; float w = 0.2f + 0.58f * Mathf.Pow(Mathf.Clamp01(t), 1.6f); bool bell = p.y <= 0.45f && p.y >= -0.88f && Mathf.Abs(p.x) <= w && !(p.y < 0.2f && p.y > 0.1f) && !(p.y < -0.25f && p.y > -0.35f); return bell || Box(p, 0, 0.6f, 0.34f, 0.16f, 0.06f) || Box(p, 0, 0.86f, 0.16f, 0.09f); },
            ["bottle"] = p => Box(p, 0, -0.32f, 0.36f, 0.56f, 0.16f) || Box(p, 0, 0.36f, 0.14f, 0.2f, 0.04f) || Box(p, 0, 0.66f, 0.21f, 0.11f, 0.04f),
            ["pouch"] = p => (Box(p, 0, -0.18f, 0.55f, 0.72f, 0.22f) && !Box(p, 0, -0.2f, 0.42f, 0.12f, 0.05f)) || Box(p, 0, 0.66f, 0.16f, 0.14f, 0.04f) || Box(p, 0, 0.86f, 0.24f, 0.08f, 0.04f),
        };

        static bool RaysHit(Vector2 p, int n, float r0, float r1, float w)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (Seg(p, d * r0, d * r1, w)) return true;
            }
            return false;
        }

        /// <summary>The bag icon of an item: a small photo of its own 3D model when there is one, else its own drawing.
        /// photo = true means the sprite has its real colours (show it white, not tinted).</summary>
        public static Sprite ForItem(Item it, out bool photo)
        {
            photo = false; if (it == null) return Get("dot");
            var ph = ItemPhoto.Get(it.Id);
            if (ph) { photo = true; return ph; }
            return Get(ItemIcon(it));
        }
        /// <summary>The drawn icon that fits this item (by its id first, so the chain is a chain, not a lightning bolt).</summary>
        public static string ItemIcon(Item it)
        {
            var id = it.Id ?? "";
            switch (id)
            {
                case "CHAIN": return "chain";
                case "CABLE": return "cable";
                case "CHILI": case "CHILIS": case "CHILI_PEPPER": return "chili";
                case "ICEBLOCK": return "ice";
                case "ENGINE": return "nozzle";
                case "VALVE": return "pump";
                case "COMPUTER": return "chip";
                case "HEATSHIELD": return "shield";
                case "PARACHUTE": return "chute";
                case "POTATO": case "WASHED": return "food";
                case "SAUCE": return "bottle";
            }
            if (id.StartsWith("SAMPLE")) return "rock";
            if (id.Contains("CHILI")) return "chili";
            return string.IsNullOrEmpty(it.Icon) ? "dot" : it.Icon;
        }

        public static Sprite Get(string name)
        {
            if (cache.TryGetValue(name, out var s) && s) return s;
            if (!shapes.TryGetValue(name, out var f)) f = shapes["dot"];
            int N = 96; const int SS = 3;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < SS; sy++)
                        for (int sx = 0; sx < SS; sx++)
                        {
                            var p = new Vector2((x + (sx + 0.5f) / SS) / N * 2.1f - 1.05f, (y + (sy + 0.5f) / SS) / N * 2.1f - 1.05f);
                            if (f(p)) hit++;
                        }
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(hit * 255 / (SS * SS)));
                }
            tex.SetPixels32(px); tex.Apply(true);
            s = Sprite.Create(tex, new Rect(0, 0, N, N), Vector2.one * 0.5f, 100);
            cache[name] = s; return s;
        }
    }
}
