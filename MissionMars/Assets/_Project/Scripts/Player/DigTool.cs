using UnityEngine;

namespace MissionMars
{
    /// <summary>The digging animation: while you HOLD E on ice, a hand ice drill (a corer, like the tools
    /// scientists use to take ice cores) appears in your hands. Its bit spins and pushes in, ice chips fly out,
    /// and you feel it shake. In the back view the drill is held in front of the astronaut.</summary>
    public class DigTool : MonoBehaviour
    {
        /// <summary>Test mode: show the drill working until this time.</summary>
        public static float DemoUntil;
        PlayerController p; Interactor inter;
        Transform tool, bit; float chipT, push; bool shown;

        void Start()
        {
            p = GetComponent<PlayerController>(); inter = GetComponent<Interactor>();
            tool = BuildModel(out bit);
            foreach (var r in tool.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tool.gameObject.SetActive(false);
        }

        /// <summary>The hand ice drill (also used for the one hanging on the tool rack in the mine).</summary>
        public static Transform BuildModel(out Transform bit)
        {
            var tool = new GameObject("HandIceDrill").transform;
            var body = R.Lit(new Color(0.86f, 0.87f, 0.88f), 0.55f, 0.3f); var dark = R.HullDark; var steel = R.Lit(new Color(0.62f, 0.64f, 0.66f), 0.8f, 0.9f);
            ProcMesh.Prim(PrimitiveType.Cube, "Body", tool, new Vector3(0, 0, 0), new Vector3(0.11f, 0.13f, 0.3f), body, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Stripe", tool, new Vector3(0, 0.066f, 0.02f), new Vector3(0.112f, 0.012f, 0.2f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cube, "Grip", tool, new Vector3(0, -0.12f, -0.07f), new Vector3(0.07f, 0.17f, 0.08f), dark, new Vector3(-12, 0, 0), false);
            ProcMesh.Prim(PrimitiveType.Cube, "Battery", tool, new Vector3(0, -0.21f, -0.09f), new Vector3(0.1f, 0.06f, 0.12f), R.Orange, null, false);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Chuck", tool, new Vector3(0, 0, 0.19f), new Vector3(0.07f, 0.04f, 0.07f), dark, new Vector3(90, 0, 0), false);
            bit = new GameObject("Bit").transform; bit.SetParent(tool, false); bit.localPosition = new Vector3(0, 0, 0.23f);
            ProcMesh.Prim(PrimitiveType.Cylinder, "Corer", bit, new Vector3(0, 0, 0.13f), new Vector3(0.045f, 0.13f, 0.045f), steel, new Vector3(90, 0, 0), false);
            for (int i = 0; i < 4; i++) // the spiral flutes, so you can SEE it spin
                ProcMesh.Prim(PrimitiveType.Cube, "Flute", bit, new Vector3(Mathf.Cos(i * 1.57f) * 0.026f, Mathf.Sin(i * 1.57f) * 0.026f, 0.13f), new Vector3(0.012f, 0.012f, 0.24f), dark, new Vector3(0, 0, i * 90 + 25), false);
            return tool;
        }

        static bool IsIce(Interactable it) => it && it.HoldTime > 0 && it.Label != null && it.Label.Contains("Mars ice");

        void LateUpdate()
        {
            if (!p || !inter || !tool) return;
            var cur = inter.Current;
            bool digging = IsIce(cur) && Game.Suit && Game.Suit.Has("HANDDRILL") && Input.GetKey(KeyCode.E) && inter.HoldProgress > 0.02f && !UIState.Modal && !p.Frozen;
            if (Time.time < DemoUntil) digging = true; // test pictures

            if (digging != shown) { shown = digging; tool.gameObject.SetActive(digging); if (digging) Sfx.Play("powerup", 0.35f, 1.8f); }
            if (!digging) return;
            float dt = Time.deltaTime;
            // in the hands: in front of the camera (first person) or in front of the astronaut's chest (back view)
            var cam = p.Cam.transform;
            if (PlayerController.ThirdPerson)
            {
                tool.SetParent(transform, false);
                tool.localPosition = new Vector3(0.18f, 1.15f, 0.55f); tool.localRotation = Quaternion.Euler(p.PitchDeg * 0.6f, 0, 0); tool.localScale = Vector3.one;
            }
            else
            {
                tool.SetParent(cam, false);
                tool.localPosition = new Vector3(0.2f, -0.19f, 0.62f); tool.localRotation = Quaternion.Euler(3, -8, 0); tool.localScale = Vector3.one * 0.62f;
            }
            // the bit spins fast and the drill pushes in and out a little
            bit.Rotate(0, 0, 1400f * dt, Space.Self);
            push += dt * 9f;
            tool.localPosition += tool.localRotation * Vector3.forward * (Mathf.Sin(push) * 0.025f) + Random.insideUnitSphere * 0.004f;
            p.Shake(0.015f, 0.08f);
            // ice chips fly out where the drill touches the ice
            chipT -= dt;
            if (chipT <= 0)
            {
                chipT = 0.12f;
                var col = cur ? cur.GetComponentInChildren<Collider>() : null;
                var hit = col ? col.bounds.ClosestPoint(p.Head.position) : p.Head.position + cam.forward * 1.2f;
                FX.BurstSparks(hit + (p.Head.position - hit).normalized * 0.1f, new Color(0.85f, 0.93f, 1f), 6);
                Sfx.Play("click", 0.25f, Random.Range(1.6f, 2.2f));
            }
        }
    }
}
