using System;
using UnityEngine;

namespace MissionMars
{
    /// <summary>Anything the player can use. Put on an object that has (or whose children have) a collider.</summary>
    public class Interactable : MonoBehaviour
    {
        public string Verb = "Use";
        public string Label = "Object";
        public float HoldTime = 0f;
        public float Range = 3.6f;
        public Action OnUse;
        public bool Highlight = true;
        /// <summary>Optional: may the player use it from where they stand now? (the shelter door: only from the front, not from the roof)</summary>
        public Func<bool> Allowed;
        Renderer[] rends; MaterialPropertyBlock mpb;

        public static Interactable Add(GameObject g, string verb, string label, Action onUse, float hold = 0, bool addCollider = true)
        {
            var i = g.GetComponent<Interactable>();
            if (!i) i = g.AddComponent<Interactable>();
            i.Verb = verb; i.Label = label; i.OnUse = onUse; i.HoldTime = hold;
            if (addCollider && !g.GetComponentInChildren<Collider>())
            {
                var b = Util.Bounds(g);
                var bc = g.AddComponent<BoxCollider>();
                bc.center = g.transform.InverseTransformPoint(b.center);
                var ls = g.transform.lossyScale;
                bc.size = new Vector3(b.size.x / Mathf.Max(0.001f, ls.x), b.size.y / Mathf.Max(0.001f, ls.y), b.size.z / Mathf.Max(0.001f, ls.z));
            }
            return i;
        }

        public void Use() { OnUse?.Invoke(); }
    }

    public class Interactor : MonoBehaviour
    {
        public PlayerController P;
        public Interactable Current { get; private set; }
        float hold;
        public float HoldProgress => Current && Current.HoldTime > 0 ? hold / Current.HoldTime : 0;

        void Update()
        {
            Current = null;
            if (UIState.Modal || UIState.Cinematic || P.Frozen) { hold = 0; return; }
            var cam = P.Cam.transform;
            // look from the eyes (in the back view the camera is behind the astronaut)
            var hits = Physics.SphereCastAll(P.Head.position, 0.3f, cam.forward, 4.2f, ~0, QueryTriggerInteraction.Collide);
            float best = 999;
            foreach (var h in hits)
            {
                var it = h.collider.GetComponentInParent<Interactable>();
                if (!it || !it.enabled || !it.gameObject.activeInHierarchy || (it.Allowed != null && !it.Allowed())) continue;
                // a big zone you are standing INSIDE (like the mine shaft) reports distance 0: give it low priority,
                // so the thing you are really looking at (a socket, a button) wins
                float d = h.distance <= 0f ? 3.0f : h.distance;
                if (d > it.Range || d >= best) continue;
                best = d; Current = it;
            }
            if (!Current) { hold = 0; return; }
            if (Current.HoldTime <= 0)
            {
                if (Input.GetKeyDown(KeyCode.E) && Time.frameCount > Computers.ClosedFrame + 1) { var c = Current; Sfx.Play("click"); c.Use(); Quiz.Used(c); }
            }
            else
            {
                if (Input.GetKey(KeyCode.E) && Time.frameCount > Computers.ClosedFrame + 1)
                {
                    hold += Time.deltaTime;
                    if (hold >= Current.HoldTime) { hold = 0; var c = Current; Sfx.Play("click"); c.Use(); Quiz.Used(c); }
                }
                else hold = Mathf.Max(0, hold - Time.deltaTime * 2);
            }
        }
    }

}
