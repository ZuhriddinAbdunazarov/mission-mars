using System.Collections;
using UnityEngine;

namespace MissionMars
{
    public enum SkyMode { Surface, Interior, Space }

    /// <summary>Drives sun, skybox, ambient light and fog. TimeOfDay: 0.25 sunrise, 0.5 noon, 0.75 sunset.</summary>
    public class SkyController : MonoBehaviour
    {
        public Light Sun, NightFill;
        public Material SkyMat;
        public float TimeOfDay = 0.42f;
        public SkyMode Mode = SkyMode.Surface;
        public float Day { get; private set; }
        /// <summary>Less haze for a moment (the camera flying high above a crater).</summary>
        public static float FogScale = 1f;
        public Vector3 SunDir { get; private set; }
        public Vector3 EarthDir { get; private set; }
        public float OutsideTempC { get; private set; }
        public float SpaceSunIntensity = 1.8f; // the title screen and the flights: a calmer, darker Mars (was 2.2)
        public float DustStorm; // 0..1 dust storm strength (thick brown haze, dim sun)
        public float InteriorBright = 1f; // bunker ambient light: low while the power is off
        public Vector3 SpaceSunDir = new Vector3(1, 0.25f, 0.35f);

        Texture pano, stars;
        static readonly Color FogDay = new Color(0.62f, 0.45f, 0.34f); // dusty, dry brown haze (was a bright orange 0.80/0.58/0.42 that washed the whole screen out)
        static readonly Color FogNight = new Color(0.05f, 0.055f, 0.09f);

        public void Init()
        {
            var sg = new GameObject("Sun");
            sg.transform.SetParent(transform);
            Sun = sg.AddComponent<Light>();
            Sun.type = LightType.Directional; Sun.shadows = LightShadows.Soft; Sun.shadowStrength = 0.88f;
            Sun.shadowBias = 0.04f; Sun.shadowNormalBias = 0.5f;
            RenderSettings.sun = Sun;

            var ng = new GameObject("NightFill");
            ng.transform.SetParent(transform);
            NightFill = ng.AddComponent<Light>();
            NightFill.type = LightType.Directional; NightFill.shadows = LightShadows.None;
            NightFill.color = new Color(0.45f, 0.55f, 0.85f);
            ng.transform.rotation = Quaternion.Euler(70, 30, 0);

            SkyMat = new Material(R.Template("Sky"));
            RenderSettings.skybox = SkyMat;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            Apply();
        }

        public static Vector3 SunPath(float tod)
        {
            float th = (tod - 0.25f) * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(th), Mathf.Sin(th) * 0.9f, -Mathf.Sin(th) * 0.42f - 0.12f).normalized;
        }

        void Update() => Apply();

        public void Apply()
        {
            if (!Sun) return;
            if (Mode == SkyMode.Space) { ApplySpace(); return; }
            if (Sun.shadows == LightShadows.None) Sun.shadows = LightShadows.Soft; // back on the ground (see ApplySpace)

            SunDir = SunPath(TimeOfDay);
            EarthDir = SunPath(TimeOfDay - 0.095f) ; // Earth trails the Sun: visible as an "evening star" after sunset
            EarthDir = (EarthDir + Vector3.up * 0.04f).normalized;
            float y = SunDir.y;
            Day = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.05f, 0.12f, y)); // a short twilight: day and night are the same length

            Sun.transform.rotation = Quaternion.LookRotation(-SunDir);
            float low = Mathf.Clamp01(1 - y * 3f);
            Sun.color = Color.Lerp(new Color(1f, 0.94f, 0.84f), new Color(1f, 0.70f, 0.48f), low);
            Sun.intensity = 1.55f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.03f, 0.12f, y));
            Sun.enabled = Sun.intensity > 0.01f;
            NightFill.intensity = Mathf.Lerp(0.48f, 0f, Day); // starlight + the glow of Phobos: dark, but kids can still see the ground
            NightFill.enabled = NightFill.intensity > 0.005f;
            // inside the underground shelter no sunlight or sky light gets in: only its own lamps (and the orange emergency light) light it
            bool sealedRoom = Mode == SkyMode.Interior && MarsWorld.Interior && MarsWorld.Interior.activeInHierarchy;
            if (sealedRoom) { Sun.enabled = false; NightFill.enabled = false; }

            bool inside = Mode == SkyMode.Interior;
            Color skyA = Color.Lerp(new Color(0.13f, 0.15f, 0.24f), new Color(0.50f, 0.38f, 0.31f), Day);
            Color eqA = Color.Lerp(new Color(0.1f, 0.1f, 0.15f), new Color(0.45f, 0.32f, 0.25f), Day);
            Color gA = Color.Lerp(new Color(0.05f, 0.045f, 0.05f), new Color(0.22f, 0.15f, 0.11f), Day);
            if (inside) { skyA = new Color(0.2f, 0.2f, 0.22f) * InteriorBright; eqA = new Color(0.15f, 0.15f, 0.16f) * InteriorBright; gA = new Color(0.06f, 0.06f, 0.07f) * InteriorBright; }
            if (sealedRoom) { skyA *= 0.55f; eqA *= 0.55f; gA *= 0.55f; } // darker: the light comes from the lamps, with real shadows and dark corners
            RenderSettings.ambientSkyColor = skyA; RenderSettings.ambientEquatorColor = eqA; RenderSettings.ambientGroundColor = gA;

            RenderSettings.fog = true;
            RenderSettings.fogColor = inside ? new Color(0.02f, 0.02f, 0.025f) : Color.Lerp(FogNight, FogDay, Day) * (1 - low * 0.25f);
            RenderSettings.fogDensity = inside ? 0.0005f : Mathf.Lerp(0.0055f, 0.0042f, Day);
            if (!inside && DustStorm > 0)
            {
                RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, 0.05f, DustStorm);
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, Color.Lerp(new Color(0.09f, 0.07f, 0.07f), new Color(0.52f, 0.31f, 0.19f), Day), DustStorm); // dark dust at night, orange in the day
                Sun.intensity *= 1 - 0.7f * DustStorm;
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, Color.Lerp(new Color(0.12f, 0.1f, 0.12f), new Color(0.55f, 0.33f, 0.2f), Day), DustStorm);
            }
            RenderSettings.fogDensity *= FogScale;
            Grade(inside ? 0f : Day);

            if (stars && SkyMat.GetTexture("_StarTex") != stars) { SkyMat.SetTexture("_StarTex", stars); SkyMat.SetFloat("_StarIntensity", 1.6f); }
            SkyMat.SetVector("_SunDir", SunDir);
            SkyMat.SetVector("_EarthDir", EarthDir);
            SkyMat.SetFloat("_Day", Day);
            SkyMat.SetFloat("_Space", 0);
            SkyMat.SetFloat("_Exposure", 1);

            OutsideTempC = (NasaApi.I ? NasaApi.I.TempC(Day) : Mathf.Lerp(-81f, -12f, Day)) + Mathf.Sin(Time.time * 0.1f) * 1.5f; // real NASA InSight readings
        }

        void ApplySpace()
        {
            if (!pano) { pano = R.Tex("Space_Pano"); stars = SkyMat.GetTexture("_StarTex"); }
            if (pano) { SkyMat.SetTexture("_StarTex", pano); SkyMat.SetFloat("_StarIntensity", 2.4f); }
            SunDir = SpaceSunDir.normalized;
            Sun.transform.rotation = Quaternion.LookRotation(-SunDir);
            Sun.color = new Color(1f, 0.97f, 0.92f); Sun.intensity = SpaceSunIntensity; Sun.enabled = true;
            // the web player's shadow maps are not precise enough 12-40 km from the world's centre: the lander shadowed
            // itself in black-and-white blotches ("camouflage"). In space the web version has no sun shadows (PC keeps them).
            if (Application.platform == RuntimePlatform.WebGLPlayer) Sun.shadows = LightShadows.None;
            NightFill.enabled = false;
            Grade(-1);
            RenderSettings.ambientSkyColor = new Color(0.03f, 0.035f, 0.05f);
            RenderSettings.ambientEquatorColor = new Color(0.02f, 0.02f, 0.03f);
            RenderSettings.ambientGroundColor = new Color(0.01f, 0.01f, 0.015f);
            RenderSettings.fog = false;
            SkyMat.SetVector("_SunDir", SunDir);
            SkyMat.SetVector("_EarthDir", new Vector3(-0.6f, 0.15f, 0.8f));
            SkyMat.SetFloat("_Day", 0);
            SkyMat.SetFloat("_Space", 1);
        }

        /// <summary>The colour of the picture. Mars by day: a little darker, drier and less colourful (like real rover photos, not a postcard).
        /// Night keeps the old exposure so kids can still see the ground. -1 = space (title screen, flights).</summary>
        static void Grade(float day)
        {
            var c = PostFX.Color; if (!c) return;
            if (day < 0) { c.postExposure.Override(-0.05f); c.saturation.Override(-6f); c.contrast.Override(12f); if (PostFX.Vig) PostFX.Vig.intensity.Override(0.22f); return; } // space: deep and calm
            c.postExposure.Override(Mathf.Lerp(0.1f, -0.25f, day));
            c.saturation.Override(Mathf.Lerp(0f, -14f, day));
            c.contrast.Override(Mathf.Lerp(10f, 16f, day));
            if (PostFX.Vig) PostFX.Vig.intensity.Override(Mathf.Lerp(0.18f, 0.26f, day));
        }

        public IEnumerator Timelapse(float to, float dur)
        {
            float from = TimeOfDay, t = 0;
            while (t < dur)
            {
                t += Time.deltaTime; float k = Mathf.SmoothStep(0, 1, t / dur);
                TimeOfDay = Mathf.Lerp(from, to, k);
                yield return null;
            }
            TimeOfDay = to;
        }
    }
}
