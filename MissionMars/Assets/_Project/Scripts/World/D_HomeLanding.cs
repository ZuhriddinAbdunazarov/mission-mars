using System.Collections;
using UnityEngine;

namespace MissionMars
{
    /// <summary>The trip HOME ends like the trip to Mars began, in the same ship: one lap around EARTH, the solar wings fold in,
    /// the service stage with the wings drops away (we don't need it any more), the capsule glows red-hot in Earth's air,
    /// then THREE PARACHUTES open (Earth has thick air, Mars has not: there we needed rockets) and it splashes down in the ocean,
    /// like NASA's Orion capsule did after Artemis I.</summary>
    public static class D_HomeLanding
    {
        static readonly Vector3 Sun = new Vector3(1, 0.25f, 0.35f).normalized;
        static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        public static IEnumerator Run(SpaceSet s)
        {
            var tmp = new GameObject("D_HomeSpace").transform; tmp.SetParent(s.transform, true);
            var cam = s.Cam; var ct = cam.transform;
            var clear0 = cam.clearFlags; var bg0 = cam.backgroundColor; float far0 = cam.farClipPlane;
            bool fog0 = RenderSettings.fog; var fogC0 = RenderSettings.fogColor; var fogM0 = RenderSettings.fogMode; float fs0 = RenderSettings.fogStartDistance, fe0 = RenderSettings.fogEndDistance;
            var ship = D_LanderRig.Build(tmp, Vector3.zero, Quaternion.identity, 1f);
            ship.Flight(); ship.SetPanels(1);
            foreach (var r in ship.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Vector3 c = s.transform.position;

            // ---- 1. ONE LAP AROUND EARTH (the chase camera, then far back to see the whole planet)
            const float ER = 1500f;
            Vector3 E = c + new Vector3(0, 0, -40000);
            s.Earth.position = E; s.Earth.localScale = Vector3.one * ER * 2; s.Earth.localRotation = Quaternion.Euler(-15, 200, 23);
            if (s.EarthHalo) s.EarthHalo.gameObject.SetActive(false);
            Vector3 w = (Sun + Vector3.up * 0.3f).normalized; var wSide = Vector3.Cross(Vector3.up, w).normalized;
            Vector3 u0 = (w + Vector3.up * 0.22f + wSide * 0.12f).normalized;
            Vector3 nrm = Vector3.Cross(u0, Vector3.up).normalized; if (Vector3.Dot(nrm, w) < 0) nrm = -nrm;
            Vector3 v0 = Vector3.Cross(nrm, u0).normalized; float R0 = ER + 230;
            Vector3 P(float th) => E + (Mathf.Cos(th) * u0 + Mathf.Sin(th) * v0) * R0;
            var trail = ship.gameObject.AddComponent<TrailRenderer>(); trail.time = 9f; trail.minVertexDistance = 6f; trail.sharedMaterial = FX.Add; trail.widthMultiplier = 5f;
            var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.95f, 0.8f), 0), new GradientColorKey(new Color(1f, 0.8f, 0.6f), 1) }, new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0, 1) });
            trail.colorGradient = gr; trail.emitting = false;
            Cinema.I.Caption("EARTH ORBIT  ·  ONE LAP AROUND OUR HOME PLANET", 4f);
            Sfx.Play("whoosh", 0.6f, 0.7f);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.6f));
            float t = 0, dur = 9f; bool told = false;
            const float th0 = -Mathf.PI * 2 - 0.55f, th1 = -0.3f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float th = Mathf.Lerp(th0, th1, t / dur);
                var p = P(th); var tang = (P(th + 0.001f) - p).normalized; var radial = (p - E).normalized;
                ship.transform.position = p; ship.transform.rotation = Quaternion.LookRotation(tang, radial);
                ship.SetPanels(1f - Smooth(6.0f, 8.4f, t)); // the wings fold in before the hot entry
                if (t > 0.3f) trail.emitting = true;
                if (!told && t > 5.8f) { told = true; Cinema.I.Caption("THE SOLAR WINGS FOLD AWAY  ·  GET READY FOR THE HOT ENTRY", 3.2f); Sfx.Play("whoosh", 0.5f, 0.6f); }
                float pb = Smooth(2.5f, 5.0f, t) * (1f - Smooth(6.0f, 8.0f, t)); // out to see the whole Earth, then back in
                var chase = p - tang * 16f + radial * 9f; var wide = E + w * (ER * 3.1f);
                var cp = Vector3.Lerp(chase, wide, pb); ct.position = cp;
                var look = Vector3.Lerp(p + tang * 20f - radial * 14f, E, pb);
                ct.rotation = Quaternion.LookRotation(look - cp, Vector3.Lerp(radial, Vector3.up, pb));
                yield return null;
            }
            trail.emitting = false;

            // ---- 2. the service stage drops away: the wings and the engines are not needed for the last part of the trip
            var dropped = new GameObject("ServiceStage").transform; dropped.SetParent(tmp, false); dropped.SetPositionAndRotation(ship.transform.position, ship.transform.rotation); // at the ship (the camera looks at it)
            foreach (var pnl in ship.Panels) if (pnl) pnl.SetParent(dropped, true);
            foreach (var tr in ship.GetComponentsInChildren<Transform>()) if (tr.name.StartsWith("Descent engines") || tr.name.StartsWith("Service module")) { tr.SetParent(dropped, true); }
            Cinema.I.Caption("SERVICE STAGE AWAY  ·  ONLY THE CREW CAPSULE GOES DOWN", 3f);
            Sfx.Play("click", 0.9f, 0.6f); Sfx.Play("thud", 0.6f, 1.3f);
            t = 0; dur = 3.2f; var sp = ship.transform.position; var sdir = -ship.transform.forward; var sUp = ship.transform.up;
            while (t < dur)
            {
                t += Time.deltaTime;
                ship.transform.position = sp + ship.transform.forward * (6f * t);
                dropped.position = Vector3.Lerp(dropped.position, dropped.position + (sdir * 2.5f - sUp * 1.2f) * Time.deltaTime * 2f, 1f);
                dropped.Rotate(new Vector3(14, 8, 20) * Time.deltaTime, Space.Self);
                var cp = sp + Vector3.Cross(ship.transform.forward, sUp) * 18f + sUp * 5f - ship.transform.forward * 4f;
                ct.position = cp; ct.rotation = Quaternion.LookRotation(Vector3.Lerp(ship.transform.position, dropped.position, 0.5f) - cp, sUp);
                yield return null;
            }
            yield return Cinema.I.ToBlack(0.4f);
            dropped.gameObject.SetActive(false);

            // ---- 3. ENTRY: the air around the capsule glows red-hot
            var site = (w + Vector3.up * 0.25f).normalized;
            var along = Vector3.Cross(Vector3.Cross(site, Vector3.up).normalized, site).normalized;
            Vector3 A = E + (site - along * 0.22f).normalized * (ER + 170), B = E + (site - along * 0.06f).normalized * (ER + 45);
            var vdir = (B - A).normalized;
            Object.Destroy(trail);
            var plasmaHolder = new GameObject("PlasmaHolder").transform; plasmaHolder.SetParent(ship.transform, false);
            var plasma = FX.Plasma(plasmaHolder, 1.0f); var sheath = FX.Plasma(plasmaHolder, 1.9f);
            var heat = new GameObject("HeatLight").AddComponent<Light>(); heat.transform.SetParent(ship.transform, false);
            heat.type = LightType.Point; heat.range = 40; heat.intensity = 0; heat.color = new Color(1f, 0.5f, 0.2f); heat.transform.localPosition = new Vector3(0, -1.5f, 0);
            Cinema.I.Caption("ENTERING EARTH'S AIR  ·  THE AIR GLOWS RED-HOT: THE HEAT SHIELD FROM THE CANYON KEEPS US SAFE!", 4f);
            Sfx.Play("whoosh", 0.9f, 0.6f);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.4f));
            t = 0; dur = 6f;
            while (t < dur)
            {
                t += Time.deltaTime; float k = t / dur;
                var p = Vector3.Lerp(A, B, k); ship.transform.position = p;
                var radial = (p - E).normalized;
                ship.transform.rotation = Quaternion.LookRotation(radial, -vdir) * Quaternion.Euler(Mathf.Sin(t * 2.3f) * 4f, t * 30f, Mathf.Sin(t * 1.7f) * 4f);
                plasmaHolder.rotation = Quaternion.LookRotation(vdir);
                heat.intensity = 6f * Smooth(0, 2f, t);
                var cp = p + Vector3.Cross(vdir, radial).normalized * 13f - vdir * 4f + radial * 2.5f + Random.insideUnitSphere * (0.2f + k * 0.5f);
                ct.position = cp; ct.rotation = Quaternion.LookRotation(p + vdir * 5f - radial * 1.5f - cp, radial);
                yield return null;
            }
            yield return Cinema.I.WhiteOut(0.35f);
            plasma.Stop(); sheath.Stop(); heat.enabled = false;

            // ---- 4. PARACHUTES and SPLASHDOWN in the ocean (blue sky, blue sea)
            s.Earth.gameObject.SetActive(false); s.Mars.gameObject.SetActive(false);
            var sea = c + new Vector3(90000, 0, 0);
            var sky = new Color(0.55f, 0.75f, 0.95f);
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = sky; cam.farClipPlane = 9000;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = sky; RenderSettings.fogStartDistance = 300; RenderSettings.fogEndDistance = 5000;
            var water = ProcMesh.Prim(PrimitiveType.Plane, "Ocean", tmp, Vector3.zero, new Vector3(2000, 1, 2000), R.Lit(new Color(0.05f, 0.24f, 0.42f), 0.92f, 0.1f), null, false);
            water.transform.position = sea;
            var capsule = ship.transform; capsule.rotation = Quaternion.identity;
            // three big orange-and-white parachutes on long lines
            var chutes = new GameObject("Parachutes").transform; chutes.SetParent(capsule, false);
            var orange = R.Lit(new Color(1f, 0.45f, 0.1f), 0.3f); var whiteM = R.Lit(new Color(0.95f, 0.95f, 0.95f), 0.3f);
            var top = capsule.position + Vector3.up * 4.6f;
            var lineM = R.Lit(new Color(0.85f, 0.85f, 0.85f), 0.3f);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f; var off = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 7f;
                var dome = ProcMesh.MeshObj("Chute", ProcMesh.Dome(24, 8, 0), i == 1 ? whiteM : orange, chutes);
                dome.transform.localPosition = Vector3.up * 26f + off; dome.transform.localScale = new Vector3(8f, 4.5f, 8f);
                dome.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (Vector3.up * 26f + off).normalized);
                for (int j = 0; j < 6; j++)
                {
                    var lr = new GameObject("Line").AddComponent<LineRenderer>(); lr.transform.SetParent(chutes, false); lr.useWorldSpace = false;
                    lr.widthMultiplier = 0.05f; lr.sharedMaterial = lineM; lr.positionCount = 2; lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    float b = j * Mathf.PI / 3f; var rim = dome.transform.localPosition + dome.transform.localRotation * (new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * 3.9f);
                    lr.SetPosition(0, Vector3.up * 4.6f); lr.SetPosition(1, rim);
                }
            }
            chutes.localScale = new Vector3(0.05f, 0.05f, 0.05f);
            float h0 = 420f; capsule.position = sea + Vector3.up * h0;
            Cinema.I.Caption("THE PARACHUTE FROM THE HAPPY FACE OPENS!  ·  EARTH'S THICK AIR SLOWS US DOWN", 5f);
            Cinema.I.StartCoroutine(Cinema.I.WhiteIn(0.6f));
            Sfx.Play("whoosh", 0.8f, 0.5f);
            t = 0; dur = 8f; bool splashed = false, dbg = false;
            while (t < dur)
            {
                t += Time.deltaTime;
                chutes.localScale = Vector3.one * Mathf.Lerp(0.05f, 1f, Smooth(0.2f, 1.6f, t));
                float y = Mathf.Lerp(h0, 0.6f, Smooth(0f, 6.2f, t));
                if (t > 6.2f) y = 0.6f + Mathf.Sin((t - 6.2f) * 2.2f) * 0.25f; // bobbing on the waves
                capsule.position = sea + Vector3.up * y;
                capsule.rotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 4f, t * 6f, Mathf.Sin(t * 0.9f) * 3f);
                if (!splashed && t > 6.2f)
                {
                    splashed = true; Sfx.Play("explosion", 0.4f, 1.6f); Sfx.Play("whoosh", 0.8f, 1.4f);
                    FX.BurstSparks(sea + Vector3.up * 0.5f, new Color(0.9f, 0.97f, 1f), 120); FX.Smoke(sea + Vector3.up * 0.5f, 1.4f, tmp, 0.95f);
                    Cinema.I.Caption("SPLASHDOWN!  ·  WELCOME HOME, COMMANDER!", 5f);
                }
                if (t > 6.6f) chutes.localScale = Vector3.one * Mathf.Lerp(1f, 0.02f, Smooth(6.6f, 7.8f, t)); // the chutes drop onto the sea
                var focus = capsule.position + Vector3.up * Mathf.Lerp(12f, 2f, Smooth(3f, 6.2f, t));
                var cp = sea + new Vector3(-30f, Mathf.Max(6f, capsule.position.y - sea.y - 8f + 14f * (1 - Smooth(0, 6.2f, t))), -38f);
                ct.position = cp; ct.rotation = Quaternion.LookRotation(focus - cp);
                if (!dbg && t > 1f) { dbg = true; int rn = 0, ron = 0; foreach (var rr in capsule.GetComponentsInChildren<Renderer>(true)) { rn++; if (rr.enabled && rr.gameObject.activeInHierarchy) ron++; } Debug.Log($"HOMETEST cam {ct.position:F0} fwd {ct.forward:F2} near {cam.nearClipPlane} far {cam.farClipPlane} mask {cam.cullingMask} active {cam.isActiveAndEnabled} main {(Camera.main ? Camera.main.name : "-")} | capsule {capsule.position:F0} active {capsule.gameObject.activeInHierarchy} renderers {ron}/{rn} | water {water.transform.position:F0} active {water.activeInHierarchy} scale {water.transform.lossyScale:F0} | sea {sea:F0} tmp {tmp.gameObject.activeInHierarchy}"); }
                yield return null;
            }
            yield return Cinema.I.ToBlack(0.8f);
            // put everything back for the end screen
            cam.clearFlags = clear0; cam.backgroundColor = bg0; cam.farClipPlane = far0;
            RenderSettings.fog = fog0; RenderSettings.fogColor = fogC0; RenderSettings.fogMode = fogM0; RenderSettings.fogStartDistance = fs0; RenderSettings.fogEndDistance = fe0;
            s.Earth.gameObject.SetActive(true); s.Mars.gameObject.SetActive(true); if (s.EarthHalo) s.EarthHalo.gameObject.SetActive(true);
            Object.Destroy(tmp.gameObject);
            Cinema.I.StartCoroutine(Cinema.I.FromBlack(0.8f));
        }
    }
}
