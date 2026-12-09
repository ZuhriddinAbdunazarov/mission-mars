using UnityEngine;

namespace MissionMars
{
    /// <summary>The rover's sound, made in code: like a real ELECTRIC car. A soft, smooth motor hum that rises with speed
    /// (no petrol engine, no robot voice) and the crunch of small stones under the wheels. Both loop without a click.</summary>
    public static class A_EvSound
    {
        const int SR = 22050;
        static AudioClip motor, gravel;

        /// <summary>The motor: a smooth electric whine, like a Tesla.</summary>
        public static AudioClip Motor => motor ? motor : (motor = Make("ev_motor", 2f, MotorWave));
        /// <summary>Tyres on gravel: rumbling low noise with little cracks of stones.</summary>
        public static AudioClip Gravel => gravel ? gravel : (gravel = Make("ev_gravel", 3f, GravelWave));

        static AudioClip Make(string name, float sec, System.Func<int, float[]> wave)
        {
            int n = (int)(sec * SR); var d = wave(n);
            // cross-fade the end into the start, so the loop has no click
            int x = SR / 5;
            for (int i = 0; i < x; i++) { float k = i / (float)x; d[i] = d[i] * k + d[n - x + i] * (1 - k); }
            var data = new float[n - x]; System.Array.Copy(d, data, n - x);
            float peak = 0.0001f; foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] *= 0.5f / peak;
            var c = AudioClip.Create(name, data.Length, 1, SR, false); c.SetData(data, 0); return c;
        }

        static float S(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);

        /// <summary>Like a Tesla: a clean, smooth electric WHINE (no engine rumble). Two tones a hair apart give a soft
        /// shimmer, a weak higher tone gives the "electric" colour, and a very low hum gives body. The rover sets the pitch:
        /// low and quiet when it stands, rising smoothly as it speeds up.</summary>
        static float[] MotorWave(int n)
        {
            var d = new float[n]; float lp = 0; var rnd = new System.Random(7);
            const float f0 = 300f; // the whine (the rover's pitch 0.55..1.9 turns it into about 165..570 Hz)
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                lp += ((float)rnd.NextDouble() * 2 - 1 - lp) * 0.004f;                 // a faint breath of air
                d[i] = S(f0, t) * 0.40f + S(f0 * 1.004f, t) * 0.22f                    // the main tone + its twin = a soft shimmer
                     + S(f0 * 2f, t) * 0.07f + S(f0 * 3.02f, t) * 0.025f               // higher tones: the electric colour
                     + S(f0 * 0.25f, t) * 0.12f                                        // a low, gentle body
                     + lp * 0.12f;
            }
            return d;
        }

        static float[] GravelWave(int n)
        {
            var d = new float[n]; var rnd = new System.Random(11); float brown = 0, lp = 0;
            int crack = 0; float crackAmp = 0;
            for (int i = 0; i < n; i++)
            {
                float w = (float)rnd.NextDouble() * 2 - 1;
                brown = Mathf.Clamp(brown + w * 0.04f, -1, 1) * 0.998f;                  // deep rumble of the wheels
                if (crack <= 0 && rnd.NextDouble() < 60.0 / SR) { crack = (int)(SR * (0.004 + rnd.NextDouble() * 0.01)); crackAmp = 0.3f + (float)rnd.NextDouble() * 0.7f; }
                float c = 0; if (crack > 0) { crack--; c = w * crackAmp * Mathf.Clamp01(crack / (SR * 0.006f)); } // a small stone cracks
                lp += (c - lp) * 0.35f;
                d[i] = brown * 0.9f + lp * 0.8f;
            }
            return d;
        }
    }
}
