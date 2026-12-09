using UnityEngine;

namespace MissionMars
{
    /// <summary>A chair you can sit on, like in Minecraft: look at it and press E. Press E (or SPACE) again to stand up.
    /// In the back view (V) the astronaut sits down, sits and stands up again (motions made in code, see AstroRig).
    /// In first person the eyes simply go down to sitting height. You can still look around while seated.
    /// The chair is the team's model (Paid/Models/habitat_chair.glb) when there is one, else a simple chair made in code.
    /// The chair faces its +Z: the sitter looks that way, the back rest is at -Z.</summary>
    public class C_Seat : MonoBehaviour
    {
        public static C_Seat Current;
        public const float SeatH = 0.46f, EyeH = 1.25f; // seat height; eye height when sitting (above 1.2 so the back view keeps the body)
        Interactable use; Collider[] cols; readonly System.Collections.Generic.List<Collider> ignored = new System.Collections.Generic.List<Collider>();
        Vector3 backPos; float backYaw, backHead, backSpeed; int sitFrame; bool standing;

        /// <summary>A chair standing on the floor at 'floorLocal' (in parent space), facing 'yawLocal' degrees.</summary>
        public static C_Seat Make(Transform parent, Vector3 floorLocal, float yawLocal, string label = "chair", bool modelHasChair = false)
        {
            var g = new GameObject("Chair"); g.transform.SetParent(parent, false);
            g.transform.localPosition = floorLocal; g.transform.localRotation = Quaternion.Euler(0, yawLocal, 0);
            // modelHasChair: the desk model already has its own chair here: no second chair, only the seat behaviour
            var model = modelHasChair ? null : C_Models.Spawn("habitat_chair", g.transform, g.transform.position, 1.12f, g.transform.eulerAngles.y); // a roomy chair: a suited astronaut fits
            if (!model && !modelHasChair) Build(g.transform);
            var box = g.AddComponent<BoxCollider>(); box.center = new Vector3(0, 0.5f, -0.02f); box.size = new Vector3(0.62f, 1.0f, 0.6f);
            var s = g.AddComponent<C_Seat>();
            s.seatTop = model ? MeasureSeat(g.transform, model) : SeatH;
            s.use = Interactable.Add(g, "Sit on", label, s.Toggle, 0, false); s.use.Range = 2.6f;
            s.cols = g.GetComponentsInChildren<Collider>();
            return s;
        }

        float seatTop = SeatH;
        /// <summary>Where the cushion of the chair model really is: a ray straight down onto the seat (the body sits ON it,
        /// not floating above it or sunk into it).</summary>
        static float MeasureSeat(Transform chair, GameObject model)
        {
            var tmp = new System.Collections.Generic.List<Collider>();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>()) if (mf.sharedMesh) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; tmp.Add(mc); }
            Physics.SyncTransforms();
            float top = -1f;
            foreach (float z in new[] { 0.06f, 0.0f, 0.12f })
                foreach (var h in Physics.RaycastAll(chair.TransformPoint(new Vector3(0, 0.95f, z)), Vector3.down, 1.0f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!tmp.Contains(h.collider)) continue;
                    float y = chair.InverseTransformPoint(h.point).y; if (y < 0.8f && y > top) top = y;
                }
            foreach (var c in tmp) Object.Destroy(c);
            Debug.Log("SEAT top " + top.ToString("F2"));
            return top > 0.2f ? top : SeatH * 1.12f;
        }

        static Material frameM, padM;
        static void Build(Transform t)
        {
            frameM = frameM ? frameM : R.Lit(new Color(0.72f, 0.74f, 0.77f), 0.55f, 0.6f);
            padM = padM ? padM : R.Lit(new Color(0.12f, 0.2f, 0.36f), 0.25f);
            ProcMesh.Prim(PrimitiveType.Cube, "Seat", t, new Vector3(0, SeatH - 0.04f, 0), new Vector3(0.48f, 0.08f, 0.46f), padM, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "SeatFrame", t, new Vector3(0, SeatH - 0.1f, 0), new Vector3(0.5f, 0.04f, 0.48f), frameM, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Back", t, new Vector3(0, 0.74f, -0.22f), new Vector3(0.46f, 0.42f, 0.06f), padM, null, false);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                ProcMesh.Prim(PrimitiveType.Cube, "BackPost", t, new Vector3(sx * 0.22f, 0.62f, -0.24f), new Vector3(0.035f, 0.6f, 0.035f), frameM, null, false);
                for (int sz = -1; sz <= 1; sz += 2)
                    ProcMesh.Prim(PrimitiveType.Cube, "Leg", t, new Vector3(sx * 0.21f, (SeatH - 0.12f) / 2, sz * 0.2f), new Vector3(0.035f, SeatH - 0.12f, 0.035f), frameM, null, false);
            }
        }

        void Toggle() { if (Current == this) StandUp(); else if (!Current) SitDown(); }

        // smooth moves, no jumps: you SLIDE into the seat while the body turns and sits down; standing up, the body rises first,
        // then steps out beside the chair (before, the body popped into the chair standing, and popped 1 m behind it at the end)
        const float SlideIn = 0.75f, StepOut = 0.5f;
        Vector3 slideFrom, stepTo; float slideT = 1, stepT = -1; Quaternion rigRot; float headFrom;

        void SitDown()
        {
            var pl = Game.Player; if (!pl || pl.Frozen || pl.Resting || UIState.Cinematic) return;
            Current = this; sitFrame = Time.frameCount; standing = false; stepT = -1;
            backPos = pl.transform.position; backYaw = pl.YawDeg; backHead = pl.HeadHeight; backSpeed = pl.SpeedMul;
            foreach (var c in cols) if (c) c.enabled = false; // the body sits IN the chair, so the chair must not push the player away
            var feet = Feet();
            // the legs go UNDER the desk or table: the desk must not push the body up on top of it while sitting
            var cc = pl.GetComponent<CharacterController>(); ignored.Clear();
            if (cc) foreach (var col in Physics.OverlapSphere(feet + Vector3.up * 0.7f, 1.0f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!col || col == cc || col.transform.IsChildOf(pl.transform) || col is TerrainCollider) continue;
                var b = col.bounds; if (b.size.x > 4f || b.size.z > 4f || b.max.y < transform.position.y + 0.2f) continue; // never the room, the walls or the floor
                Physics.IgnoreCollision(cc, col, true); ignored.Add(col);
            }
            pl.SpeedMul = 0; headFrom = pl.HeadHeight;
            slideFrom = pl.transform.position; inPath = InPath(slideFrom); slideT = 0;
            use.Verb = "Stand up from";
            var rig = Rig();
            if (rig) { rigRot = rig.transform.rotation; rig.SetSeated(true); rig.SeatTopY = transform.TransformPoint(0, seatTop, 0).y; }
            Sfx.Play("click", 0.5f, 0.8f);
        }

        Vector3 Feet() => transform.position + transform.forward * 0.12f;

        void StandUp()
        {
            var pl = Game.Player; if (!pl || Current != this || standing) return;
            standing = true; stepT = -1;
            var rig = Rig();
            if (rig && rig.isActiveAndEnabled && rig.Seated) { rig.SetSeated(false); Invoke(nameof(BeginStepOut), 0.75f); } // rise first, then step
            else BeginStepOut();
            Sfx.Play("click", 0.5f, 1f);
        }

        /// <summary>Where you stand up: beside the chair (outside of a table row first), else in front, else where you came from.
        /// Only a FREE spot (never inside the chair, the table or a wall).</summary>
        Vector3 StandSpot(PlayerController pl)
        {
            var fw = transform.forward; var rt = transform.right; var cpos = transform.position;
            var tries = new[] { cpos + rt * 0.8f, cpos - rt * 0.8f, cpos + fw * 0.85f, cpos - fw * 0.75f + rt * 0.5f, cpos - fw * 0.75f - rt * 0.5f, backPos, cpos + fw * 1.3f };
            foreach (var p in tries) if ((p - cpos).sqrMagnitude < 2.5f * 2.5f && Free(p, pl)) return new Vector3(p.x, pl.transform.position.y, p.z);
            return new Vector3(backPos.x, pl.transform.position.y, backPos.z);
        }

        void BeginStepOut()
        {
            var pl = Game.Player; if (!pl || Current != this) { Release(); return; }
            slideFrom = pl.transform.position; stepTo = StandSpot(pl); stepT = 0;
            pl.HeadHeight = backHead > 1.2f ? backHead : 1.62f;
        }

        void Release()
        {
            CancelInvoke(nameof(BeginStepOut));
            var pl = Game.Player; Current = null; standing = false; stepT = -1; slideT = 1;
            use.Verb = "Sit on";
            // the body ALWAYS stands again (also when you stood up in first person, where the body is hidden)
            var rg = Rig(); if (rg && rg.Seated) rg.SetSeated(false, true);
            if (pl)
            {
                pl.SpeedMul = backSpeed > 0 ? backSpeed : 1; pl.HeadHeight = backHead > 1.2f ? backHead : 1.62f;
                pl.BodyYaw = transform.eulerAngles.y; // the body keeps facing the way it stood up (no snap back)
            }
            foreach (var c in cols) if (c) c.enabled = true;
            if (pl && !Free(pl.transform.position, pl)) pl.Teleport(StandSpot(pl), pl.YawDeg, pl.PitchDeg); // (a film or a jump moved you: never stuck)
            var pcc = pl ? pl.GetComponent<CharacterController>() : null;
            if (pcc) foreach (var col in ignored) if (col) Physics.IgnoreCollision(pcc, col, false);
            ignored.Clear();
        }

        /// <summary>Room for a standing astronaut here (only the ground and the player himself may touch it).</summary>
        static bool Free(Vector3 p, PlayerController pl)
        {
            foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.4f, 0.36f, ~0, QueryTriggerInteraction.Ignore))
                if (c && c.enabled && !(c is TerrainCollider) && !c.transform.IsChildOf(pl.transform) && c.bounds.max.y > p.y + 0.3f) return false;
            return true;
        }

        static AstroRig Rig() { var pl = Game.Player; return pl ? pl.GetComponentInChildren<AstroRig>(true) : null; }

        // (Teleport, not a plain move: it also tells the player he stands on the ground, so no jump-landing knee bend follows)
        static void MoveTo(PlayerController pl, Vector3 p) { p.y = pl.transform.position.y; pl.Teleport(p, pl.YawDeg, pl.PitchDeg); Physics.SyncTransforms(); }

        /// <summary>The way into the seat: straight in from the front; from behind or the side it goes AROUND the chair
        /// (never through the back rest).</summary>
        Vector3[] InPath(Vector3 from)
        {
            var c = transform.position; var fw = transform.forward; var rt = transform.right; var feet = Feet();
            var d = from - c; d.y = 0;
            if (Vector3.Dot(d, fw) > 0.25f) return new[] { from, feet };
            float side = Vector3.Dot(d, rt) >= 0 ? 1 : -1;
            var beside = c + rt * side * 0.75f + fw * 0.25f;
            return new[] { from, beside, feet };
        }
        static Vector3 Along(Vector3[] p, float k)
        {
            float total = 0; for (int i = 1; i < p.Length; i++) total += Vector3.Distance(p[i - 1], p[i]);
            float want = k * total;
            for (int i = 1; i < p.Length; i++) { float l = Vector3.Distance(p[i - 1], p[i]); if (want <= l || i == p.Length - 1) return Vector3.Lerp(p[i - 1], p[i], l > 0 ? Mathf.Clamp01(want / l) : 1); want -= l; }
            return p[p.Length - 1];
        }
        Vector3[] inPath;

        void Update()
        {
            if (Current != this) return;
            var pl = Game.Player; if (!pl) { Current = null; return; }
            float dt = Time.deltaTime;
            MoveTo(pl, pl.transform.position); // sitting counts as standing on the ground (no fall, no landing knee bend after)
            if (standing)
            {
                if (stepT >= 0)
                {   // stepping out beside the chair
                    stepT = Mathf.Min(1, stepT + dt / StepOut);
                    MoveTo(pl, Vector3.Lerp(slideFrom, stepTo, Mathf.SmoothStep(0, 1, stepT)));
                    if (stepT >= 1) Release();
                }
                else pl.HeadHeight = Mathf.MoveTowards(pl.HeadHeight, backHead > 1.2f ? backHead : 1.62f, dt * 0.5f); // the eyes rise with the body
                return;
            }
            pl.SpeedMul = 0;
            var rig = Rig();
            if (slideT < 1)
            {   // sliding into the seat while the body turns and sits down
                slideT = Mathf.Min(1, slideT + dt / SlideIn);
                MoveTo(pl, Along(inPath, Mathf.SmoothStep(0, 1, slideT)));
                pl.HeadHeight = Mathf.Lerp(headFrom, EyeH, Mathf.SmoothStep(0, 1, slideT));
            }
            else pl.HeadHeight = EyeH;
            // the back view switched on while sitting: the body appears already seated
            if (rig && rig.isActiveAndEnabled && !rig.Seated) { rig.SetSeated(true, true); rigRot = Quaternion.Euler(0, transform.eulerAngles.y, 0); }
            if (rig) rig.SeatTopY = transform.TransformPoint(0, seatTop, 0).y;
            if (rig && rig.isActiveAndEnabled && slideT >= 1)
            {
                var hips = rig.HipsBone;
                if (hips)
                {
                    var seat = transform.position + transform.forward * 0.13f; var dd = seat - hips.position; dd.y = 0; // a bit forward: the backpack clears the back rest
                    // only small corrections, and never more than 0.6 m from where he sat down (a body that is still loading
                    // can report a wrong hip spot for a moment: it must not push the player away from the chair)
                    var next = pl.transform.position + dd * Mathf.Clamp01(dt * 14f);
                    var off = next - transform.position; off.y = 0;
                    if (dd.sqrMagnitude > 0.0001f && dd.sqrMagnitude < 1.44f && off.sqrMagnitude < 1.44f) MoveTo(pl, next);
                }
            }
            bool key = Time.frameCount > sitFrame + 1 && !UIState.Modal && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E));
            // (the chair's collider is off while you sit, so the look-at system never sees it: only this reads E here)
            if (key) StandUp();
            if (slideT >= 1 && (pl.transform.position - transform.position).sqrMagnitude > 2.5f) Release(); // moved away (a film, a teleport)
        }

        void LateUpdate()
        {
            if (Current != this) return;
            // the body TURNS to face the way the chair faces (smoothly, while it sits down; the player's own body turns only when walking)
            var rig = Rig(); if (!rig || !rig.isActiveAndEnabled) return;
            rigRot = Quaternion.Slerp(rigRot, Quaternion.Euler(0, transform.eulerAngles.y, 0), 1 - Mathf.Exp(-9f * Time.deltaTime));
            rig.transform.rotation = rigRot;
        }

        void OnDisable() { if (Current == this) Release(); }
    }
}
