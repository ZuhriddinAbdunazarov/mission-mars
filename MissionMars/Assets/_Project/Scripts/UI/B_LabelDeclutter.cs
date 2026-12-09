using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Signs in the world never pile on top of each other: when two floating names cover the same spot on
    /// the screen, only the NEARER one is shown; the one behind it comes back as soon as there is room.
    /// A sign and its small second line (they share one parent) count as one sign.</summary>
    public class LabelDeclutter : MonoBehaviour
    {
        class Group { public Transform Key; public readonly List<TextMeshPro> Texts = new List<TextMeshPro>(); public Rect R; public float Dist; public bool Vis; }
        readonly List<TextMeshPro> all = new List<TextMeshPro>();
        readonly HashSet<Renderer> hiddenByMe = new HashSet<Renderer>();
        readonly Dictionary<Transform, Group> groups = new Dictionary<Transform, Group>();
        readonly List<Group> live = new List<Group>();
        readonly List<Rect> taken = new List<Rect>();
        float nextScan, nextTick;

        static Transform KeyOf(TextMeshPro t)
        {
            // the sign's root: the closest parent that turns to the camera or hides when far (Billboard / NearOnly)
            for (var x = t.transform; x; x = x.parent)
                if (x.GetComponent<Billboard>() || x.GetComponent<NearOnly>()) return x.GetComponent<NearOnly>() ? x : (x.parent && x.parent.GetComponent<NearOnly>() ? x.parent : x);
            return null; // not a floating sign (a screen or a panel text): never touched
        }

        void LateUpdate()
        {
            var cam = Game.Cam; if (!cam) return;
            if (Time.unscaledTime > nextScan)
            {
                nextScan = Time.unscaledTime + 2f; all.Clear();
                all.AddRange(FindObjectsByType<TextMeshPro>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            }
            if (Time.unscaledTime < nextTick) return;
            nextTick = Time.unscaledTime + 0.15f;

            foreach (var g in groups.Values) { g.Texts.Clear(); g.Vis = false; }
            live.Clear();
            var cp = cam.transform.position;
            foreach (var t in all)
            {
                if (!t || !t.gameObject.activeInHierarchy || string.IsNullOrEmpty(t.text)) continue;
                var r = t.GetComponent<Renderer>(); if (!r) continue;
                if (!r.enabled && !hiddenByMe.Contains(r)) continue; // somebody else hid it: leave it alone
                var k = KeyOf(t); if (!k) continue;
                if (!groups.TryGetValue(k, out var g)) groups[k] = g = new Group { Key = k };
                if (!g.Vis) { g.Vis = true; g.Dist = float.MaxValue; g.R = Rect.zero; live.Add(g); }
                g.Texts.Add(t);
                var lb = t.bounds; // the text's own mesh box (also right while we keep it hidden)
                g.Dist = Mathf.Min(g.Dist, Vector3.Distance(cp, t.transform.TransformPoint(lb.center)));
                if (!ScreenRect(cam, t.transform, lb, out var sr)) continue;
                g.R = g.R == Rect.zero ? sr : Union(g.R, sr);
            }
            live.Sort((a, b) => a.Dist.CompareTo(b.Dist));
            taken.Clear();
            foreach (var g in live)
            {
                bool show = true;
                if (g.R != Rect.zero)
                {
                    foreach (var o in taken)
                    {
                        var ov = Overlap(g.R, o);
                        if (ov > 0.25f * Mathf.Min(g.R.width * g.R.height, o.width * o.height)) { show = false; break; }
                    }
                    if (show) taken.Add(g.R);
                }
                foreach (var t in g.Texts)
                {
                    var r = t.GetComponent<Renderer>();
                    if (show) { if (hiddenByMe.Remove(r)) r.enabled = true; }
                    else if (r.enabled) { r.enabled = false; hiddenByMe.Add(r); }
                }
            }
            hiddenByMe.RemoveWhere(r => !r);
        }

        static bool ScreenRect(Camera cam, Transform tr, Bounds b, out Rect r)
        {
            r = Rect.zero; float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            var c = b.center; var e = b.extents;
            for (int i = 0; i < 8; i++)
            {
                var p = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                var s = cam.WorldToScreenPoint(tr.TransformPoint(p)); if (s.z <= 0.1f) return false;
                x0 = Mathf.Min(x0, s.x); y0 = Mathf.Min(y0, s.y); x1 = Mathf.Max(x1, s.x); y1 = Mathf.Max(y1, s.y);
            }
            if (x1 < 0 || y1 < 0 || x0 > Screen.width || y0 > Screen.height) return false;
            r = Rect.MinMaxRect(x0, y0, x1, y1); return r.width > 1 && r.height > 1;
        }
        static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        static float Overlap(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0 && h > 0 ? w * h : 0;
        }
    }
}
